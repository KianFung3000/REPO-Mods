using System;
using System.Collections.Generic;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace PrankLoot;

internal static class PrankManager
{
    private enum PrankPhase
    {
        Armed,
        DelayedFuse,
        Lunging,
        LeadBrickActive,
        RunawayActive,
        BeybladeActive,
        VortexActive,
        GunAiming,
        GunRecoil,
        Returning,
        Done
    }

    private class PrankEntry
    {
        public PhysGrabObject Obj = null!;
        public PrankType Type;
        public Vector3 OriginPos;
        public Quaternion OriginRot;
        public float SavedOriginalMass;
        public PrankPhase Phase = PrankPhase.Armed;
        public PlayerAvatar? Victim;
        public float PhaseTimer;
        public float SubTimer;
        public float FuseDuration;
        public bool LaunchFired;
        public Vector3 ReturnStartPos;
        public Quaternion ReturnStartRot;
        public float ProtectUntil;
    }

    private class ActiveMimic
    {
        public EnemyParent Parent = null!;
        public PlayerAvatar? Target;
        public float TimeRemaining;
        public float PingTimer;
    }

    private const float LungeHitDelay = 0.08f;
    private const float LungeTotalDuration = 0.28f;
    private const float LungeSpeed = 14.0f;
    private const float GunAimDuration = 0.38f;
    private const float GunRecoilDuration = 0.32f;
    private const float BreakProtectionSeconds = 3.5f;

    private static readonly Dictionary<int, PrankEntry> EntriesById = new();
    private static readonly List<int> RemoveQueue = new(4);
    private static readonly List<ActiveMimic> ActiveMimics = new(4);

    internal static List<(PrankType Type, string Status)> GetPrankStatusSnapshot()
    {
        var list = new List<(PrankType, string)>(EntriesById.Count);
        foreach (var kv in EntriesById)
        {
            var e = kv.Value;
            string status = e.Phase == PrankPhase.Armed ? "Armed"
                : e.Phase == PrankPhase.Done ? "Done"
                : "Active";
            list.Add((e.Type, status));
        }
        return list;
    }

    internal static List<float> GetActiveMimicTimers()
    {
        var list = new List<float>(ActiveMimics.Count);
        for (int i = 0; i < ActiveMimics.Count; i++)
        {
            if (ActiveMimics[i].TimeRemaining > 0f)
                list.Add(ActiveMimics[i].TimeRemaining);
        }
        return list;
    }

    private static bool _wasInLevel;
    private static bool _armedThisLevel;
    private static float _armDelay;

    private static readonly AccessTools.FieldRef<PhysGrabObject, PlayerAvatar> PhysGrabLastPlayerField =
        AccessTools.FieldRefAccess<PhysGrabObject, PlayerAvatar>("lastPlayerGrabbing");
    private static readonly AccessTools.FieldRef<PlayerAvatar, PlayerTumble> PlayerTumbleField =
        AccessTools.FieldRefAccess<PlayerAvatar, PlayerTumble>("tumble");
    private static readonly AccessTools.FieldRef<PhysGrabObjectImpactDetector, PhysGrabObject> DetectorPhysGrabField =
        AccessTools.FieldRefAccess<PhysGrabObjectImpactDetector, PhysGrabObject>("physGrabObject");
    private static readonly AccessTools.FieldRef<ValuableObject, float> ValuableDollarCurrentField =
        AccessTools.FieldRefAccess<ValuableObject, float>("dollarValueCurrent");
    private static readonly AccessTools.FieldRef<EnemyParent, bool> EnemyParentSetupDoneField =
        AccessTools.FieldRefAccess<EnemyParent, bool>("SetupDone");
    private static readonly AccessTools.FieldRef<EnemyParent, bool> EnemyParentSpawnedField =
        AccessTools.FieldRefAccess<EnemyParent, bool>("Spawned");
    private static readonly System.Reflection.MethodInfo? EnemyParentSpawnMethod =
        AccessTools.Method(typeof(EnemyParent), "Spawn");

    public static void Reset()
    {
        foreach (var kv in EntriesById)
        {
            RestoreMassIfNeeded(kv.Value);
        }
        EntriesById.Clear();
        RemoveQueue.Clear();
        ActiveMimics.Clear();
        _wasInLevel = false;
        _armedThisLevel = false;
        _armDelay = 0f;
    }

    public static bool IsProtected(PhysGrabObjectImpactDetector detector)
    {
        if (EntriesById.Count == 0 || detector == null) return false;

        try
        {
            var pgo = DetectorPhysGrabField(detector) ?? detector.GetComponent<PhysGrabObject>();
            if (pgo == null) return false;

            if (EntriesById.TryGetValue(pgo.GetInstanceID(), out var entry))
            {
                return entry.Phase is PrankPhase.Lunging
                    or PrankPhase.LeadBrickActive
                    or PrankPhase.RunawayActive
                    or PrankPhase.BeybladeActive
                    or PrankPhase.VortexActive
                    or PrankPhase.GunAiming
                    or PrankPhase.GunRecoil
                    or PrankPhase.Returning
                    || Time.unscaledTime <= entry.ProtectUntil;
            }
        }
        catch { }

        return false;
    }

    public static void Tick(float dt)
    {
        if (dt <= 0f || dt > 0.5f) return;

        bool isHost = false;
        try { isHost = SemiFunc.IsMasterClientOrSingleplayer(); }
        catch { }

        if (!isHost || !Plugin.Enabled.Value)
        {
            if (EntriesById.Count > 0 || _wasInLevel)
            {
                Reset();
            }
            return;
        }

        bool inPlayableLevel = false;
        try
        {
            inPlayableLevel = SemiFunc.RunIsLevel()
                && !SemiFunc.RunIsShop()
                && !SemiFunc.RunIsLobby()
                && GameDirector.instance != null
                && GameDirector.instance.currentState == GameDirector.gameState.Main;
        }
        catch { }

        if (!inPlayableLevel)
        {
            if (_wasInLevel)
            {
                Reset();
            }
            return;
        }

        if (!_wasInLevel)
        {
            _wasInLevel = true;
            _armedThisLevel = false;
            _armDelay = 2.5f;
            EntriesById.Clear();
        }

        if (!_armedThisLevel)
        {
            _armDelay -= dt;
            if (_armDelay <= 0f)
            {
                _armedThisLevel = true;
                ArmRandomValuablesForLevel();
            }
            return;
        }

        if (ActiveMimics.Count > 0)
        {
            TickActiveMimics(dt);
        }

        if (EntriesById.Count == 0) return;

        float now = Time.unscaledTime;
        RemoveQueue.Clear();

        foreach (var kv in EntriesById)
        {
            var entry = kv.Value;
            if (entry.Obj == null || entry.Obj.gameObject == null)
            {
                RemoveQueue.Add(kv.Key);
                continue;
            }

            switch (entry.Phase)
            {
                case PrankPhase.Armed:
                    TickArmed(entry, now);
                    break;
                case PrankPhase.DelayedFuse:
                    TickDelayedFuse(entry, dt, now);
                    break;
                case PrankPhase.Lunging:
                    TickLunging(entry, dt);
                    break;
                case PrankPhase.LeadBrickActive:
                    TickLeadBrick(entry, dt, now);
                    break;
                case PrankPhase.RunawayActive:
                    TickRunaway(entry, dt, now);
                    break;
                case PrankPhase.BeybladeActive:
                    TickBeyblade(entry, dt, now);
                    break;
                case PrankPhase.VortexActive:
                    TickVortex(entry, dt, now);
                    break;
                case PrankPhase.GunAiming:
                    TickGunAiming(entry, dt, now);
                    break;
                case PrankPhase.GunRecoil:
                    TickGunRecoil(entry, dt);
                    break;
                case PrankPhase.Returning:
                    TickReturning(entry, dt);
                    break;
                case PrankPhase.Done:
                    if (now > entry.ProtectUntil)
                    {
                        RemoveQueue.Add(kv.Key);
                    }
                    break;
            }
        }

        for (int i = 0; i < RemoveQueue.Count; i++)
        {
            EntriesById.Remove(RemoveQueue[i]);
        }
    }

    private static List<PrankType> BuildEnabledPrankPool()
    {
        return BuildEnabledPrankPool(
            Plugin.EnableAmbushBonk.Value,
            Plugin.EnableLeadBrick.Value,
            Plugin.EnableRunawayHopper.Value,
            Plugin.EnableBeybladeSpin.Value,
            Plugin.EnableDelayedAmbush.Value,
            Plugin.EnableArmedValuable.Value,
            Plugin.EnableMimicMonster.Value,
            Plugin.EnableLootVortex.Value);
    }

    internal static List<PrankType> BuildEnabledPrankPool(
        bool ambushBonk,
        bool leadBrick,
        bool runawayHopper,
        bool beybladeSpin,
        bool delayedAmbush,
        bool armedValuable,
        bool mimicMonster,
        bool lootVortex)
    {
        var pool = new List<PrankType>(8);
        if (ambushBonk) pool.Add(PrankType.AmbushBonk);
        if (leadBrick) pool.Add(PrankType.LeadBrick);
        if (runawayHopper) pool.Add(PrankType.RunawayHopper);
        if (beybladeSpin) pool.Add(PrankType.BeybladeSpin);
        if (delayedAmbush) pool.Add(PrankType.DelayedAmbush);
        if (armedValuable) pool.Add(PrankType.ArmedValuable);
        if (mimicMonster) pool.Add(PrankType.MimicMonster);
        if (lootVortex) pool.Add(PrankType.LootVortex);
        return pool;
    }

    internal static bool IsScaryMimicSetupName(string? name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        // 5-monster Mimic pool: Robe, Headman (not HeadGrabber), Reaper (Runner), Huntsman (Hunter), Laser Clown (Beamer/Clown)
        if (name.IndexOf("HeadGrabber", StringComparison.OrdinalIgnoreCase) >= 0) return false;
        return name.IndexOf("Robe", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("Head", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("Runner", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("Reaper", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("Hunter", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("Huntsman", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("Beamer", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("Clown", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void ArmRandomValuablesForLevel()
    {
        try
        {
            var prankPool = BuildEnabledPrankPool();
            if (prankPool.Count == 0) return;

            var valuables = UnityEngine.Object.FindObjectsByType<ValuableObject>(FindObjectsSortMode.None);
            if (valuables == null || valuables.Length == 0) return;

            var candidates = new List<PhysGrabObject>(valuables.Length);
            for (int i = 0; i < valuables.Length; i++)
            {
                var v = valuables[i];
                if (v == null || v.gameObject == null) continue;
                var pgo = v.GetComponent<PhysGrabObject>();
                if (pgo == null || pgo.rb == null || pgo.rb.isKinematic) continue;
                if (pgo.grabbed) continue;
                candidates.Add(pgo);
            }

            int count = ChoosePrankCount(
                candidates.Count,
                Plugin.MinPranksPerLevel.Value,
                Plugin.MaxPranksPerLevel.Value,
                UnityEngine.Random.value);

            if (count <= 0) return;

            for (int i = 0; i < count; i++)
            {
                var prankType = prankPool[UnityEngine.Random.Range(0, prankPool.Count)];

                int pickIdx;
                if (prankType == PrankType.MimicMonster)
                {
                    // Prefer a cheaper valuable so the true Mimic doesn't consume a giant $10K trophy
                    pickIdx = FindPreferredCheapCandidateIndex(candidates, i, Plugin.MimicMaxValuableValue.Value);
                }
                else
                {
                    pickIdx = UnityEngine.Random.Range(i, candidates.Count);
                }

                (candidates[i], candidates[pickIdx]) = (candidates[pickIdx], candidates[i]);

                var chosen = candidates[i];
                float origMass = chosen.massOriginal > 0.01f ? chosen.massOriginal : chosen.rb.mass;

                EntriesById[chosen.GetInstanceID()] = new PrankEntry
                {
                    Obj = chosen,
                    Type = prankType,
                    OriginPos = chosen.transform.position,
                    OriginRot = chosen.transform.rotation,
                    SavedOriginalMass = origMass,
                    Phase = PrankPhase.Armed
                };
            }

            Plugin.Log.LogInfo($"Armed {count} secret prank valuable(s) out of {candidates.Count} in this level.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Failed to arm prank valuables: {ex.Message}");
        }
    }

    private static void TickArmed(PrankEntry entry, float now)
    {
        if (!entry.Obj.grabbed) return;

        var victim = PhysGrabLastPlayerField(entry.Obj);
        if (victim == null) return;

        entry.Victim = victim;
        entry.PhaseTimer = 0f;
        entry.LaunchFired = false;

        switch (entry.Type)
        {
            case PrankType.AmbushBonk:
                entry.Phase = PrankPhase.Lunging;
                entry.ProtectUntil = now + BreakProtectionSeconds;
                ApplyLungeVelocity(entry);
                Plugin.Log.LogInfo($"[AmbushBonk] '{entry.Obj.name}' lunged on first grab!");
                break;

            case PrankType.LeadBrick:
                entry.Phase = PrankPhase.LeadBrickActive;
                entry.ProtectUntil = now + Plugin.LeadBrickDurationSeconds.Value + 1.5f;
                ApplyLeadBrickMass(entry);
                Plugin.Log.LogInfo($"[LeadBrick] '{entry.Obj.name}' turned {Plugin.LeadBrickMultiplier.Value:0.#}x heavier!");
                break;

            case PrankType.RunawayHopper:
                entry.Phase = PrankPhase.RunawayActive;
                entry.SubTimer = 0f;
                entry.ProtectUntil = now + Plugin.RunawayDurationSeconds.Value + 2.0f;
                ApplyRunawayHop(entry, firstHop: true);
                Plugin.Log.LogInfo($"[RunawayHopper] '{entry.Obj.name}' sprouted legs and started hopping away!");
                break;

            case PrankType.BeybladeSpin:
                entry.Phase = PrankPhase.BeybladeActive;
                entry.ProtectUntil = now + Plugin.BeybladeDurationSeconds.Value + 1.5f;
                Plugin.Log.LogInfo($"[BeybladeSpin] '{entry.Obj.name}' started spinning wildly!");
                break;

            case PrankType.DelayedAmbush:
                entry.Phase = PrankPhase.DelayedFuse;
                float minD = Mathf.Min(Plugin.DelayedMinSeconds.Value, Plugin.DelayedMaxSeconds.Value);
                float maxD = Mathf.Max(Plugin.DelayedMinSeconds.Value, Plugin.DelayedMaxSeconds.Value);
                entry.FuseDuration = UnityEngine.Random.Range(minD, maxD);
                Plugin.Log.LogInfo($"[DelayedAmbush] '{entry.Obj.name}' fuse lit ({entry.FuseDuration:0.0}s)!");
                break;

            case PrankType.ArmedValuable:
                entry.Phase = PrankPhase.GunAiming;
                entry.ProtectUntil = now + BreakProtectionSeconds;
                Plugin.Log.LogInfo($"[ArmedValuable] '{entry.Obj.name}' locked onto player!");
                break;

            case PrankType.MimicMonster:
                entry.Phase = PrankPhase.Done;
                entry.ProtectUntil = now;
                TriggerMimicTransform(entry);
                break;

            case PrankType.LootVortex:
                entry.Phase = PrankPhase.VortexActive;
                entry.SubTimer = 0f;
                entry.ProtectUntil = now + Plugin.VortexDurationSeconds.Value + 2.0f;
                Plugin.Log.LogInfo($"[LootVortex] '{entry.Obj.name}' turned into a mini black hole!");
                break;
        }
    }

    private static int FindPreferredCheapCandidateIndex(List<PhysGrabObject> candidates, int startIdx, float maxValue)
    {
        var cheapIndices = new List<int>();
        int cheapestIdx = startIdx;
        float cheapestVal = float.MaxValue;

        for (int idx = startIdx; idx < candidates.Count; idx++)
        {
            var vo = candidates[idx].GetComponent<ValuableObject>();
            float val = vo != null ? ValuableDollarCurrentField(vo) : 0f;
            if (val < cheapestVal)
            {
                cheapestVal = val;
                cheapestIdx = idx;
            }
            if (val <= maxValue)
            {
                cheapIndices.Add(idx);
            }
        }

        if (cheapIndices.Count > 0)
        {
            return cheapIndices[UnityEngine.Random.Range(0, cheapIndices.Count)];
        }
        return cheapestIdx;
    }

    private static void TriggerMimicTransform(PrankEntry entry)
    {
        try
        {
            Vector3 spawnPos = entry.Obj.transform.position;
            var setup = PickRandomScaryEnemySetup();
            if (setup == null || setup.spawnObjects == null || setup.spawnObjects.Count == 0)
            {
                // Fallback to AmbushBonk if EnemyDirector pool isn't populated
                Plugin.Log.LogWarning("[MimicMonster] No scary EnemySetup found in EnemyDirector; falling back to AmbushBonk.");
                entry.Phase = PrankPhase.Lunging;
                entry.ProtectUntil = Time.unscaledTime + BreakProtectionSeconds;
                ApplyLungeVelocity(entry);
                return;
            }

            var prefabRef = setup.spawnObjects[0];
            if (prefabRef == null) return;

            // Consume the fake valuable cleanly with a poof effect across all clients
            var detector = entry.Obj.GetComponent<PhysGrabObjectImpactDetector>();
            if (detector != null)
            {
                detector.DestroyObject(true, true);
            }
            else if (GameManager.Multiplayer() && PhotonNetwork.IsMasterClient)
            {
                PhotonNetwork.Destroy(entry.Obj.gameObject);
            }
            else
            {
                UnityEngine.Object.Destroy(entry.Obj.gameObject);
            }

            // Instantiate the real synced monster right where the valuable was!
            GameObject? spawnedObj;
            if (GameManager.Multiplayer())
            {
                spawnedObj = PhotonNetwork.InstantiateRoomObject(prefabRef.ResourcePath, spawnPos, Quaternion.identity, 0, null);
            }
            else
            {
                spawnedObj = prefabRef.Prefab != null
                    ? UnityEngine.Object.Instantiate(prefabRef.Prefab, spawnPos, Quaternion.identity)
                    : null;
            }

            if (spawnedObj == null)
            {
                Plugin.Log.LogWarning($"[MimicMonster] Failed to instantiate '{setup.name}'.");
                return;
            }

            var parent = spawnedObj.GetComponent<EnemyParent>();
            if (parent != null)
            {
                EnemyParentSetupDoneField(parent) = true;
                var enemy = spawnedObj.GetComponentInChildren<Enemy>();
                if (enemy != null)
                {
                    enemy.EnemyTeleported(spawnPos);
                }

                float huntDuration = Mathf.Clamp(Plugin.MimicHuntDurationSeconds.Value, 15.0f, 180.0f);
                parent.SpawnedTimerSet(huntDuration);
                parent.DespawnedTimerSet(999999f, false);
                EnemyParentSpawnMethod?.Invoke(parent, null);

                ActiveMimics.Add(new ActiveMimic
                {
                    Parent = parent,
                    Target = entry.Victim,
                    TimeRemaining = huntDuration,
                    PingTimer = 0.25f
                });

                if (entry.Victim != null)
                {
                    EnemyDirector.instance?.SetInvestigate(entry.Victim.transform.position, 30f, false);
                }

                Plugin.Log.LogInfo($"[MimicMonster] Valuable transformed into '{setup.name}' for {huntDuration:0}s hunt!");
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[MimicMonster] Transform failed: {ex.Message}");
        }
    }

    private static EnemySetup? PickRandomScaryEnemySetup()
    {
        if (EnemyDirector.instance == null) return null;

        var matches = new List<EnemySetup>(8);
        CollectScarySetups(EnemyDirector.instance.enemiesDifficulty3, matches);
        CollectScarySetups(EnemyDirector.instance.enemiesDifficulty2, matches);
        CollectScarySetups(EnemyDirector.instance.enemiesDifficulty1, matches);

        if (matches.Count == 0) return null;
        return matches[UnityEngine.Random.Range(0, matches.Count)];
    }

    private static void CollectScarySetups(List<EnemySetup>? source, List<EnemySetup> dest)
    {
        if (source == null) return;
        for (int i = 0; i < source.Count; i++)
        {
            var s = source[i];
            if (s == null || s.spawnObjects == null || s.spawnObjects.Count == 0) continue;
            string? path = s.spawnObjects[0]?.ResourcePath;
            if (IsScaryMimicSetupName(s.name) || IsScaryMimicSetupName(path))
            {
                if (!dest.Contains(s)) dest.Add(s);
            }
        }
    }

    private static void TickActiveMimics(float dt)
    {
        for (int i = ActiveMimics.Count - 1; i >= 0; i--)
        {
            var m = ActiveMimics[i];
            if (m.Parent == null || m.Parent.gameObject == null)
            {
                ActiveMimics.RemoveAt(i);
                continue;
            }

            m.TimeRemaining -= dt;
            m.PingTimer -= dt;

            if (m.TimeRemaining <= 0f)
            {
                try
                {
                    m.Parent.DespawnedTimerSet(999999f, false);
                    if (EnemyParentSpawnedField(m.Parent))
                    {
                        m.Parent.Despawn();
                    }
                    Plugin.Log.LogInfo($"[MimicMonster] 30s hunt finished — despawned '{m.Parent.enemyName}'.");
                }
                catch { }
                ActiveMimics.RemoveAt(i);
                continue;
            }

            if (m.PingTimer <= 0f)
            {
                m.PingTimer = 2.5f;
                if (m.Target != null && EnemyParentSpawnedField(m.Parent))
                {
                    try
                    {
                        EnemyDirector.instance?.SetInvestigate(m.Target.transform.position, 28f, false);
                    }
                    catch { }
                }
            }
        }
    }

    private static void TickDelayedFuse(PrankEntry entry, float dt, float now)
    {
        // Keep updating the victim if someone else is currently holding it
        if (entry.Obj.grabbed)
        {
            var holder = PhysGrabLastPlayerField(entry.Obj);
            if (holder != null) entry.Victim = holder;
        }

        entry.PhaseTimer += dt;
        if (entry.PhaseTimer < entry.FuseDuration) return;

        // Surprise! Now trigger the full Ambush Bonk!
        entry.Phase = PrankPhase.Lunging;
        entry.PhaseTimer = 0f;
        entry.LaunchFired = false;
        entry.ProtectUntil = now + BreakProtectionSeconds;
        ApplyLungeVelocity(entry);
        Plugin.Log.LogInfo($"[DelayedAmbush] '{entry.Obj.name}' sprung its delayed ambush!");
    }

    private static void TickLunging(PrankEntry entry, float dt)
    {
        entry.PhaseTimer += dt;

        if (!entry.LaunchFired)
        {
            ApplyLungeVelocity(entry);

            bool closeEnough = false;
            if (entry.Victim != null)
            {
                Vector3 target = entry.Victim.transform.position + Vector3.up * 0.9f;
                closeEnough = (target - entry.Obj.transform.position).sqrMagnitude <= 0.85f * 0.85f;
            }

            if (entry.PhaseTimer >= LungeHitDelay || closeEnough)
            {
                entry.LaunchFired = true;
                LaunchVictimRandomly(entry.Victim);
            }
        }

        if (entry.PhaseTimer >= LungeTotalDuration)
        {
            BeginReturnToOrigin(entry);
        }
    }

    private static void TickLeadBrick(PrankEntry entry, float dt, float now)
    {
        entry.PhaseTimer += dt;
        ApplyLeadBrickMass(entry);

        if (entry.PhaseTimer >= Mathf.Max(0.5f, Plugin.LeadBrickDurationSeconds.Value))
        {
            RestoreMassIfNeeded(entry);
            entry.Phase = PrankPhase.Done;
            entry.ProtectUntil = now + 1.0f;
        }
    }

    private static void TickRunaway(PrankEntry entry, float dt, float now)
    {
        entry.PhaseTimer += dt;
        entry.SubTimer += dt;

        // Refresh victim if another player tries to grab it mid-escape
        if (entry.Obj.grabbed)
        {
            var holder = PhysGrabLastPlayerField(entry.Obj);
            if (holder != null) entry.Victim = holder;
        }

        if (entry.SubTimer >= 0.45f)
        {
            entry.SubTimer = 0f;
            ApplyRunawayHop(entry, firstHop: false);
        }

        if (entry.PhaseTimer >= Mathf.Max(1.0f, Plugin.RunawayDurationSeconds.Value))
        {
            entry.Phase = PrankPhase.Done;
            entry.ProtectUntil = now + 1.5f;
        }
    }

    private static void ApplyRunawayHop(PrankEntry entry, bool firstHop)
    {
        var rb = entry.Obj.rb;
        if (rb == null || rb.isKinematic) return;

        Vector3 awayDir;
        if (entry.Victim != null)
        {
            Vector3 diff = entry.Obj.transform.position - entry.Victim.transform.position;
            diff.y = 0f;
            awayDir = diff.sqrMagnitude > 0.01f ? diff.normalized : UnityEngine.Random.insideUnitCircle.normalized;
            // Add panicky zigzag angle (+/- 45 degrees)
            float angle = UnityEngine.Random.Range(-45f, 45f);
            awayDir = Quaternion.Euler(0f, angle, 0f) * awayDir;
        }
        else
        {
            Vector2 r = UnityEngine.Random.insideUnitCircle.normalized;
            awayDir = new Vector3(r.x, 0f, r.y);
        }

        float horizSpeed = firstHop ? 7.5f : UnityEngine.Random.Range(4.8f, 6.8f);
        float upSpeed = firstHop ? 5.8f : UnityEngine.Random.Range(4.5f, 6.0f);
        rb.linearVelocity = new Vector3(awayDir.x * horizSpeed, upSpeed, awayDir.z * horizSpeed);
        rb.angularVelocity = UnityEngine.Random.onUnitSphere * 10f;
    }

    private static void TickBeyblade(PrankEntry entry, float dt, float now)
    {
        entry.PhaseTimer += dt;

        var rb = entry.Obj.rb;
        if (rb != null && !rb.isKinematic)
        {
            // Wild power-drill spin + light erratic jitter
            rb.maxAngularVelocity = 50f;
            rb.angularVelocity = new Vector3(
                Mathf.Sin(entry.PhaseTimer * 23f) * 14f,
                38f,
                Mathf.Cos(entry.PhaseTimer * 19f) * 14f);
            rb.AddForce(UnityEngine.Random.insideUnitSphere * 3.5f, ForceMode.Acceleration);
        }

        if (entry.PhaseTimer >= Mathf.Max(0.5f, Plugin.BeybladeDurationSeconds.Value))
        {
            if (rb != null && !rb.isKinematic)
            {
                rb.angularVelocity = Vector3.zero;
            }
            entry.Phase = PrankPhase.Done;
            entry.ProtectUntil = now + 1.0f;
        }
    }

    private static void TickVortex(PrankEntry entry, float dt, float now)
    {
        entry.PhaseTimer += dt;
        entry.SubTimer += dt;

        Vector3 center = entry.Obj.transform.position;
        var centerRb = entry.Obj.rb;
        if (centerRb != null && !centerRb.isKinematic)
        {
            // Hover slightly & spin smoothly like a mini black hole
            centerRb.linearVelocity = Vector3.Lerp(centerRb.linearVelocity, Vector3.up * 0.4f, Mathf.Clamp01(dt * 6f));
            centerRb.angularVelocity = new Vector3(0f, 18f, 0f);
        }

        // Pull nearby loose valuables (break-protected!) every 0.08s
        if (entry.SubTimer >= 0.08f)
        {
            entry.SubTimer = 0f;
            float radius = Mathf.Clamp(Plugin.VortexRadiusMeters.Value, 3.0f, 15.0f);
            float radiusSq = radius * radius;

            try
            {
                var valuables = UnityEngine.Object.FindObjectsByType<ValuableObject>(FindObjectsSortMode.None);
                if (valuables != null)
                {
                    for (int i = 0; i < valuables.Length; i++)
                    {
                        var v = valuables[i];
                        if (v == null || v.gameObject == null) continue;
                        var pgo = v.GetComponent<PhysGrabObject>();
                        if (pgo == null || pgo == entry.Obj || pgo.rb == null || pgo.rb.isKinematic) continue;

                        Vector3 toCenter = center - pgo.transform.position;
                        float distSq = toCenter.sqrMagnitude;
                        if (distSq > radiusSq || distSq < 0.16f) continue;

                        // Protect every pulled valuable from impact damage & clinking spam!
                        var det = pgo.GetComponent<PhysGrabObjectImpactDetector>();
                        if (det != null)
                        {
                            det.ImpactDisable(1.2f);
                            det.OverrideImpactAudioDisable(0.5f);
                        }

                        Vector3 pullDir = toCenter.normalized;
                        pgo.rb.linearVelocity = Vector3.Lerp(pgo.rb.linearVelocity, pullDir * 7.5f + Vector3.up * 1.4f, 0.45f);
                    }
                }
            }
            catch { }
        }

        if (entry.PhaseTimer >= Mathf.Max(1.0f, Plugin.VortexDurationSeconds.Value))
        {
            if (centerRb != null && !centerRb.isKinematic)
            {
                centerRb.angularVelocity = Vector3.zero;
            }
            entry.Phase = PrankPhase.Done;
            entry.ProtectUntil = now + 2.0f;
        }
    }

    private static void TickGunAiming(PrankEntry entry, float dt, float now)
    {
        entry.PhaseTimer += dt;

        var rb = entry.Obj.rb;
        if (rb != null && !rb.isKinematic && entry.Victim != null)
        {
            // Aim straight at the player's torso with a tense little Huntsman shudder
            Vector3 target = entry.Victim.transform.position + Vector3.up * 1.0f;
            Vector3 toVictim = target - entry.Obj.transform.position;
            if (toVictim.sqrMagnitude > 0.001f)
            {
                Quaternion aimRot = Quaternion.LookRotation(toVictim.normalized, Vector3.up);
                rb.rotation = Quaternion.Slerp(rb.rotation, aimRot, Mathf.Clamp01(dt * 18f));
            }
            rb.linearVelocity = Vector3.up * 0.6f + UnityEngine.Random.insideUnitSphere * 0.45f;
        }

        if (entry.PhaseTimer >= GunAimDuration)
        {
            FireArmedValuableShot(entry, now);
            entry.Phase = PrankPhase.GunRecoil;
            entry.PhaseTimer = 0f;
        }
    }

    private static void TickGunRecoil(PrankEntry entry, float dt)
    {
        entry.PhaseTimer += dt;
        if (entry.PhaseTimer >= GunRecoilDuration)
        {
            BeginReturnToOrigin(entry);
        }
    }

    private static void FireArmedValuableShot(PrankEntry entry, float now)
    {
        Vector3 itemPos = entry.Obj.transform.position;
        Vector3 dirToVictim = Vector3.forward;

        if (entry.Victim != null)
        {
            Vector3 target = entry.Victim.transform.position + Vector3.up * 0.9f;
            Vector3 delta = target - itemPos;
            if (delta.sqrMagnitude > 0.001f) dirToVictim = delta.normalized;

            // 1) Deal configurable 10 HP damage (synced to vanilla clients via HurtOtherRPC!)
            int dmg = Mathf.Max(0, Plugin.ArmedValuableDamage.Value);
            if (dmg > 0 && entry.Victim.playerHealth != null)
            {
                try
                {
                    entry.Victim.playerHealth.HurtOther(dmg, itemPos, true, -1, false);
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogWarning($"ArmedValuable HurtOther failed: {ex.Message}");
                }
            }

            // 2) Short punchy gunshot knockback away from the valuable
            try
            {
                var tumble = PlayerTumbleField(entry.Victim);
                if (tumble != null)
                {
                    Vector3 pushDir = (new Vector3(dirToVictim.x, 0.35f, dirToVictim.z)).normalized;
                    tumble.TumbleRequest(true, false);
                    tumble.TumbleOverrideTime(1.1f);
                    tumble.TumbleForce(pushDir * 11.0f);
                }
            }
            catch { }
        }

        // 3) Kick the valuable itself backward with crisp gunshot recoil (break-protected)
        var rb = entry.Obj.rb;
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = (-dirToVictim * 8.5f) + (Vector3.up * 2.2f);
            rb.angularVelocity = UnityEngine.Random.onUnitSphere * 12f;
        }

        // 4) Alert nearby monsters to the gunshot noise just like the Huntsman!
        try
        {
            EnemyDirector.instance?.SetInvestigate(itemPos, 22f, false);
        }
        catch { }

        entry.ProtectUntil = now + BreakProtectionSeconds;
        Plugin.Log.LogInfo($"[ArmedValuable] '{entry.Obj.name}' FIRED ({Plugin.ArmedValuableDamage.Value} HP)!");
    }

    private static void BeginReturnToOrigin(PrankEntry entry)
    {
        entry.Phase = PrankPhase.Returning;
        entry.PhaseTimer = 0f;
        entry.ReturnStartPos = entry.Obj.transform.position;
        entry.ReturnStartRot = entry.Obj.transform.rotation;

        var rb = entry.Obj.rb;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    private static void TickReturning(PrankEntry entry, float dt)
    {
        entry.PhaseTimer += dt;
        float duration = Mathf.Max(0.15f, Plugin.ReturnDurationSeconds.Value);
        float t = Mathf.Clamp01(entry.PhaseTimer / duration);
        float smooth = t * t * (3f - 2f * t);

        Vector3 pos = Vector3.Lerp(entry.ReturnStartPos, entry.OriginPos, smooth);
        Quaternion rot = Quaternion.Slerp(entry.ReturnStartRot, entry.OriginRot, smooth);

        var rb = entry.Obj.rb;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = pos;
            rb.rotation = rot;
        }
        entry.Obj.transform.SetPositionAndRotation(pos, rot);

        if (t >= 1f)
        {
            entry.Phase = PrankPhase.Done;
            entry.ProtectUntil = Time.unscaledTime + 1.0f;
        }
    }

    private static void ApplyLeadBrickMass(PrankEntry entry)
    {
        var rb = entry.Obj.rb;
        if (rb == null || rb.isKinematic) return;
        float mult = Mathf.Max(2.0f, Plugin.LeadBrickMultiplier.Value);
        rb.mass = Mathf.Max(20f, entry.SavedOriginalMass * mult);
        rb.AddForce(Vector3.down * 25f, ForceMode.Acceleration);
    }

    private static void RestoreMassIfNeeded(PrankEntry entry)
    {
        if (entry.Type != PrankType.LeadBrick) return;
        if (entry.Obj == null || entry.Obj.rb == null) return;
        try
        {
            entry.Obj.rb.mass = entry.SavedOriginalMass > 0.01f ? entry.SavedOriginalMass : entry.Obj.massOriginal;
        }
        catch { }
    }

    private static void ApplyLungeVelocity(PrankEntry entry)
    {
        var rb = entry.Obj.rb;
        if (rb == null || rb.isKinematic || entry.Victim == null) return;

        Vector3 target = entry.Victim.transform.position + Vector3.up * 0.9f;
        Vector3 toVictim = target - entry.Obj.transform.position;
        Vector3 dir = toVictim.sqrMagnitude > 0.001f ? toVictim.normalized : Vector3.up;

        rb.linearVelocity = dir * LungeSpeed;
        rb.angularVelocity = UnityEngine.Random.onUnitSphere * 8.0f;
    }

    private static void LaunchVictimRandomly(PlayerAvatar? victim)
    {
        if (victim == null) return;

        try
        {
            var tumble = PlayerTumbleField(victim);
            if (tumble == null) return;

            float minF = Mathf.Min(Plugin.MinLaunchForce.Value, Plugin.MaxLaunchForce.Value);
            float maxF = Mathf.Max(Plugin.MinLaunchForce.Value, Plugin.MaxLaunchForce.Value);
            float force = UnityEngine.Random.Range(minF, maxF);

            float minT = Mathf.Min(Plugin.MinTumbleSeconds.Value, Plugin.MaxTumbleSeconds.Value);
            float maxT = Mathf.Max(Plugin.MinTumbleSeconds.Value, Plugin.MaxTumbleSeconds.Value);
            float tumbleTime = UnityEngine.Random.Range(minT, maxT);

            Vector2 randHoriz = UnityEngine.Random.insideUnitCircle;
            if (randHoriz.sqrMagnitude < 0.001f) randHoriz = Vector2.right;
            randHoriz.Normalize();
            float randUp = UnityEngine.Random.Range(0.25f, 1.0f);
            Vector3 launchDir = new Vector3(randHoriz.x, randUp, randHoriz.y).normalized;

            tumble.TumbleRequest(true, false);
            tumble.TumbleOverrideTime(tumbleTime);
            tumble.TumbleForce(launchDir * force);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Failed to launch prank victim: {ex.Message}");
        }
    }

    internal static int ChoosePrankCount(int valuableCount, int minConfig, int maxConfig, float roll01)
    {
        if (valuableCount <= 1) return 0;

        int safeMin = Math.Max(0, minConfig);
        int safeMax = Math.Max(safeMin, maxConfig);
        int halfCap = valuableCount / 2;
        int upper = Math.Min(safeMax, halfCap);
        int lower = Math.Min(safeMin, upper);

        if (upper <= 0) return 0;
        if (lower >= upper) return upper;

        int span = upper - lower + 1;
        int offset = Math.Min(span - 1, (int)(Math.Max(0f, Math.Min(0.9999f, roll01)) * span));
        return lower + offset;
    }
}
