using System;
using System.Collections.Generic;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace RoundChaos;

internal static class MostWantedManager
{
    private static readonly AccessTools.FieldRef<ValuableObject, float> DollarCurrentField =
        AccessTools.FieldRefAccess<ValuableObject, float>("dollarValueCurrent");
    private static readonly AccessTools.FieldRef<ValuableObject, float> DollarOriginalField =
        AccessTools.FieldRefAccess<ValuableObject, float>("dollarValueOriginal");
    private static readonly AccessTools.FieldRef<EnemyHealth, bool> SpawnValuableField =
        AccessTools.FieldRefAccess<EnemyHealth, bool>("spawnValuable");
    private static readonly AccessTools.FieldRef<PhysGrabObjectImpactDetector, PhysGrabObject> DetectorPhysGrabField =
        AccessTools.FieldRefAccess<PhysGrabObjectImpactDetector, PhysGrabObject>("physGrabObject");

    private static bool _wasInLevel;
    private static bool _rolledThisLevel;
    private static float _rollDelay;
    private static float _announceDelay;
    private static bool _announcedTarget;

    private static float _pendingOrbScanTimer;
    private static float _pendingOrbScanInterval;
    private static Vector3 _pendingKillPos;
    private static readonly HashSet<int> BoostedOrbIds = new();
    private static readonly Dictionary<int, float> ProtectedOrbUntil = new();

    public static string TargetEnemyName { get; private set; } = string.Empty;
    public static bool BountyCompleted { get; private set; }
    public static bool HasTarget => !string.IsNullOrEmpty(TargetEnemyName);

    public static void Reset()
    {
        _wasInLevel = false;
        _rolledThisLevel = false;
        _rollDelay = 0f;
        _announceDelay = 0f;
        _announcedTarget = false;
        _pendingOrbScanTimer = 0f;
        _pendingOrbScanInterval = 0f;
        TargetEnemyName = string.Empty;
        BountyCompleted = false;
        BoostedOrbIds.Clear();
        ProtectedOrbUntil.Clear();
    }

    public static bool IsProtected(PhysGrabObjectImpactDetector detector)
    {
        if (ProtectedOrbUntil.Count == 0 || detector == null) return false;
        try
        {
            var pgo = DetectorPhysGrabField(detector) ?? detector.GetComponent<PhysGrabObject>();
            if (pgo == null) return false;
            if (ProtectedOrbUntil.TryGetValue(pgo.GetInstanceID(), out float until))
            {
                return Time.unscaledTime <= until;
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

        if (!isHost || !Plugin.Enabled.Value || !Plugin.EnableMostWanted.Value)
        {
            if (_wasInLevel || HasTarget) Reset();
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
            if (_wasInLevel) Reset();
            return;
        }

        if (!_wasInLevel)
        {
            _wasInLevel = true;
            _rolledThisLevel = false;
            _announcedTarget = false;
            _rollDelay = 2.5f;
            _announceDelay = 0f;
            TargetEnemyName = string.Empty;
            BountyCompleted = false;
            BoostedOrbIds.Clear();
            ProtectedOrbUntil.Clear();
        }

        if (!_rolledThisLevel)
        {
            _rollDelay -= dt;
            if (_rollDelay <= 0f)
            {
                RollMostWantedTarget();
            }
        }

        if (HasTarget && !_announcedTarget)
        {
            _announceDelay -= dt;
            if (_announceDelay <= 0f)
            {
                _announcedTarget = true;
                AnnounceTargetOnTruckScreen();
            }
        }

        if (_pendingOrbScanTimer > 0f)
        {
            _pendingOrbScanTimer -= dt;
            _pendingOrbScanInterval -= dt;
            if (_pendingOrbScanInterval <= 0f)
            {
                _pendingOrbScanInterval = 0.2f;
                TryBoostNearbySoulOrb();
            }
        }
    }

    private static void RollMostWantedTarget()
    {
        _rolledThisLevel = true;

        try
        {
            var director = EnemyDirector.instance;
            if (director == null || director.enemiesSpawned == null || director.enemiesSpawned.Count == 0)
            {
                return;
            }

            var preferred = new List<string>();
            var fallback = new List<string>();

            for (int i = 0; i < director.enemiesSpawned.Count; i++)
            {
                var ep = director.enemiesSpawned[i];
                if (ep == null || string.IsNullOrWhiteSpace(ep.enemyName)) continue;

                string clean = ep.enemyName.Trim();
                var health = ep.GetComponentInChildren<EnemyHealth>(true);
                bool dropsOrb = health != null && SpawnValuableField(health);

                if (dropsOrb)
                {
                    if (!preferred.Contains(clean)) preferred.Add(clean);
                }
                else if (health != null)
                {
                    if (!fallback.Contains(clean)) fallback.Add(clean);
                }
            }

            var pool = preferred.Count > 0 ? preferred : fallback;
            if (pool.Count == 0) return;

            TargetEnemyName = pool[UnityEngine.Random.Range(0, pool.Count)];
            BountyCompleted = false;
            _announceDelay = 2.0f; // slight delay after Slot 1/2 truck screen announcement
            Plugin.Log.LogInfo($"MostWanted target rolled: {TargetEnemyName} ({Plugin.MostWantedOrbMultiplier.Value:0.##}x orb, {Plugin.MostWantedOrbProtectSec.Value:0}s shield).");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"MostWanted roll error: {ex.Message}");
        }
    }

    public static void OnEnemyKilled(Enemy enemy)
    {
        if (!Plugin.Enabled.Value || !Plugin.EnableMostWanted.Value) return;
        if (!HasTarget || BountyCompleted || enemy == null) return;

        try
        {
            var ep = enemy.GetComponentInParent<EnemyParent>();
            if (ep == null || string.IsNullOrWhiteSpace(ep.enemyName)) return;

            if (!string.Equals(ep.enemyName.Trim(), TargetEnemyName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            BountyCompleted = true;
            _pendingKillPos = enemy.transform.position;
            _pendingOrbScanTimer = 6.0f;
            _pendingOrbScanInterval = 0.1f;

            AnnounceBountyCompleted();
            Plugin.Log.LogInfo($"MostWanted target '{TargetEnemyName}' eliminated! Watching for Soul Orb to apply {Plugin.MostWantedOrbMultiplier.Value:0.##}x value + {Plugin.MostWantedOrbProtectSec.Value:0}s shield.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"MostWanted OnEnemyKilled error: {ex.Message}");
        }
    }

    private static void TryBoostNearbySoulOrb()
    {
        try
        {
            var orbs = UnityEngine.Object.FindObjectsByType<EnemyValuable>(FindObjectsSortMode.None);
            if (orbs == null || orbs.Length == 0) return;

            float mult = Mathf.Clamp(Plugin.MostWantedOrbMultiplier.Value, 1.25f, 5.0f);
            float protectSec = Mathf.Clamp(Plugin.MostWantedOrbProtectSec.Value, 1.0f, 15.0f);

            for (int i = 0; i < orbs.Length; i++)
            {
                var orb = orbs[i];
                if (orb == null) continue;

                var pgo = orb.GetComponent<PhysGrabObject>();
                var val = orb.GetComponent<ValuableObject>();
                if (pgo == null || val == null) continue;

                int id = pgo.GetInstanceID();
                if (BoostedOrbIds.Contains(id)) continue;

                float dist = Vector3.Distance(orb.transform.position, _pendingKillPos);
                if (dist > 8.0f) continue;

                BoostedOrbIds.Add(id);
                ProtectedOrbUntil[id] = Time.unscaledTime + protectSec;

                float baseVal = DollarCurrentField(val);
                if (baseVal <= 0f) baseVal = DollarOriginalField(val);
                if (baseVal <= 0f) baseVal = 2000f;

                float boosted = Mathf.Round((baseVal * mult) / 100f) * 100f;
                if (boosted < 100f) boosted = 100f;

                DollarOriginalField(val) = boosted;
                DollarCurrentField(val) = boosted;

                // Sync boosted value to vanilla teammates via native RPC
                try
                {
                    if (SemiFunc.IsMultiplayer())
                    {
                        var pv = val.GetComponent<PhotonView>();
                        if (pv != null)
                        {
                            pv.RPC("DollarValueSetRPC", RpcTarget.Others, boosted);
                        }
                    }
                }
                catch { }

                // Apply native shatter-protection so high-strength players don't accidentally smash the orb
                try
                {
                    var detector = orb.GetComponent<PhysGrabObjectImpactDetector>();
                    if (detector != null)
                    {
                        detector.ImpactDisable(protectSec);
                        detector.OverrideImpactAudioDisable(protectSec);
                    }
                }
                catch { }

                _pendingOrbScanTimer = 0f;
                Plugin.Log.LogInfo($"MostWanted Soul Orb boosted: ${baseVal:0} -> ${boosted:0} with {protectSec:0}s shatter shield.");
                break;
            }
        }
        catch { }
    }

    private static void AnnounceTargetOnTruckScreen()
    {
        if (!Plugin.AnnounceOnTruckScreen.Value || !HasTarget) return;
        try
        {
            var truck = TruckScreenText.instance;
            if (truck == null) return;

            bool zh = Plugin.Language.Value == EventLanguage.Chinese;
            float mult = Plugin.MostWantedOrbMultiplier.Value;
            float sec = Plugin.MostWantedOrbProtectSec.Value;

            string msg = zh
                ? $"[头号通缉] 本局悬赏：{TargetEnemyName} — 击杀后灵魂球 {mult:0.#}x 价值 + {sec:0}秒防碎！"
                : $"[MOST WANTED] Target: {TargetEnemyName} — Kill for {mult:0.#}x Soul Orb + {sec:0}s Shatter Shield!";

            truck.MessageSendCustom("", msg, 0);
        }
        catch { }
    }

    private static void AnnounceBountyCompleted()
    {
        bool zh = Plugin.Language.Value == EventLanguage.Chinese;
        float mult = Plugin.MostWantedOrbMultiplier.Value;

        // 1. Native center-screen BigMessageUI banner for Host (silent, no TTS)
        try
        {
            if (BigMessageUI.instance != null)
            {
                string title = zh ? "头号通缉已击杀！" : "MOST WANTED DOWN!";
                string sub = zh
                    ? $"{TargetEnemyName} — 灵魂球 {mult:0.#}x 赏金！"
                    : $"{TargetEnemyName} — {mult:0.#}x SOUL ORB!";
                BigMessageUI.instance.BigMessage(title, sub, 3.5f, new Color(1f, 0.82f, 0.25f), new Color(1f, 0.95f, 0.7f));
            }
        }
        catch { }

        // 2. Quiet Taxman Truck Screen announcement for everyone
        if (Plugin.AnnounceOnTruckScreen.Value)
        {
            try
            {
                var truck = TruckScreenText.instance;
                if (truck != null)
                {
                    string msg = zh
                        ? $"[悬赏达成] {TargetEnemyName} 已被击杀！掉落灵魂球价值已翻倍至 {mult:0.#}x！"
                        : $"[BOUNTY CLAIMED] {TargetEnemyName} eliminated! Soul Orb boosted to {mult:0.#}x value!";
                    truck.MessageSendCustom("", msg, 0);
                }
            }
            catch { }
        }
    }
}
