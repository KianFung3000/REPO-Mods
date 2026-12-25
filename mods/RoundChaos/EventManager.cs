using System;
using System.Collections.Generic;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace RoundChaos;

internal static class EventManager
{
    public static LevelEventType CurrentEvent { get; private set; } = LevelEventType.None;
    public static WorldEventType CurrentWorldEvent { get; private set; } = WorldEventType.None;
    public static EscapePanicType CurrentEscapePanic { get; private set; } = EscapePanicType.None;
    public static bool AnyPlayerDiedThisLevel { get; private set; }
    public static int TotalBountyEarnedK { get; private set; }
    public static int TotalEscapeBonusK { get; private set; }

    // Hot Potato live state (exposed for HUD)
    public static bool IsHotPotatoActive { get; private set; }
    public static string HotPotatoHolderName { get; private set; } = "";
    public static float HotPotatoTimeLeft { get; private set; }

    // Express Escape live state (exposed for HUD)
    public static float ExpressTimeLeft { get; private set; }
    public static bool ExpressSucceeded { get; private set; }
    public static bool ExpressFailed { get; private set; }

    private static LevelEventType _previousEvent = LevelEventType.None;
    private static WorldEventType _previousWorldEvent = WorldEventType.None;
    private static EscapePanicType _previousEscapePanic = EscapePanicType.None;
    private static bool _wasInLevel;
    private static bool _announcedThisLevel;
    private static bool _jackpotApplied;
    private static bool _escapePanicTriggered;
    private static float _announceDelay;
    private static float _regenTimer;
    private static float _poltergeistTimer;
    private static float _loudmouthTimer;
    private static float _tremorTimer;
    private static PlayerAvatar? _hotPotatoHolder;
    private static float _hotPotatoCooldown;
    private static float _hotPotatoPassCooldown;
    private static bool _hotPotatoWarned5;
    private static bool _hotPotatoWarned3;
    private static bool _gravityModified;
    private static Vector3 _originalGravity = new Vector3(0f, -9.81f, 0f);
    private static bool _pendingCleanRunPayout;
    private static float _cleanRunDelay;
    private static readonly Queue<string> PendingTruckMessages = new();
    private static float _truckQueueAge;
    private static float _truckIdleSince;
    private static float _truckSendCooldown;

    private class CampTrack
    {
        public int RoomId;
        public Vector3 AnchorPos;
        public float ElapsedSeconds;
    }

    private static readonly Dictionary<int, PlayerAvatar> LastAttackerByEnemyId = new();
    private static readonly Dictionary<int, CampTrack> CampByPlayerId = new();

    private static readonly AccessTools.FieldRef<PlayerAvatar, string> PlayerNameField =
        AccessTools.FieldRefAccess<PlayerAvatar, string>("playerName");
    private static readonly AccessTools.FieldRef<PlayerAvatar, PlayerTumble> PlayerTumbleField =
        AccessTools.FieldRefAccess<PlayerAvatar, PlayerTumble>("tumble");
    private static readonly AccessTools.FieldRef<RoomVolumeCheck, bool> RoomInTruckField =
        AccessTools.FieldRefAccess<RoomVolumeCheck, bool>("inTruck");

    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> IsDisabledField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isDisabled");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> DeadSetField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("deadSet");
    private static readonly AccessTools.FieldRef<Enemy, EnemyParent> EnemyParentField =
        AccessTools.FieldRefAccess<Enemy, EnemyParent>("EnemyParent");
    private static readonly AccessTools.FieldRef<Enemy, bool> EnemyHasStateStunnedField =
        AccessTools.FieldRefAccess<Enemy, bool>("HasStateStunned");
    private static readonly AccessTools.FieldRef<Enemy, EnemyStateStunned> EnemyStateStunnedField =
        AccessTools.FieldRefAccess<Enemy, EnemyStateStunned>("StateStunned");
    private static readonly AccessTools.FieldRef<Enemy, bool> EnemyHasRigidbodyField =
        AccessTools.FieldRefAccess<Enemy, bool>("HasRigidbody");
    private static readonly AccessTools.FieldRef<Enemy, EnemyRigidbody> EnemyRigidbodyField =
        AccessTools.FieldRefAccess<Enemy, EnemyRigidbody>("Rigidbody");
    private static readonly AccessTools.FieldRef<EnemyRigidbody, Rigidbody> EnemyRbField =
        AccessTools.FieldRefAccess<EnemyRigidbody, Rigidbody>("rb");
    private static readonly AccessTools.FieldRef<EnemyParent, bool> EnemyParentSpawnedField =
        AccessTools.FieldRefAccess<EnemyParent, bool>("Spawned");
    private static readonly AccessTools.FieldRef<EnemyParent, Enemy> EnemyParentEnemyField =
        AccessTools.FieldRefAccess<EnemyParent, Enemy>("Enemy");
    private static readonly AccessTools.FieldRef<RoundDirector, bool> AllExtractionsCompletedField =
        AccessTools.FieldRefAccess<RoundDirector, bool>("allExtractionPointsCompleted");
    private static readonly AccessTools.FieldRef<ValuableObject, float> DollarCurrentField =
        AccessTools.FieldRefAccess<ValuableObject, float>("dollarValueCurrent");
    private static readonly AccessTools.FieldRef<ValuableObject, float> DollarOriginalField =
        AccessTools.FieldRefAccess<ValuableObject, float>("dollarValueOriginal");
    private static readonly AccessTools.FieldRef<ChatManager, bool> ChatActiveField =
        AccessTools.FieldRefAccess<ChatManager, bool>("chatActive");
    private static readonly AccessTools.FieldRef<MenuManager, MenuPage> CurrentMenuPageField =
        AccessTools.FieldRefAccess<MenuManager, MenuPage>("currentMenuPage");
    private static readonly AccessTools.FieldRef<TruckScreenText, bool> TruckStartedField =
        AccessTools.FieldRefAccess<TruckScreenText, bool>("started");
    private static readonly AccessTools.FieldRef<TruckScreenText, bool> TruckIsTypingField =
        AccessTools.FieldRefAccess<TruckScreenText, bool>("isTyping");
    private static readonly AccessTools.FieldRef<TruckScreenText, int> TruckCurrentPageField =
        AccessTools.FieldRefAccess<TruckScreenText, int>("currentPageIndex");
    private static readonly AccessTools.FieldRef<TruckScreenText, int> TruckCurrentLineField =
        AccessTools.FieldRefAccess<TruckScreenText, int>("currentLineIndex");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, bool> HingeBrokenField =
        AccessTools.FieldRefAccess<PhysGrabHinge, bool>("broken");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, float> HingeBrokenTimerField =
        AccessTools.FieldRefAccess<PhysGrabHinge, float>("brokenTimer");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, bool> HingeDeadField =
        AccessTools.FieldRefAccess<PhysGrabHinge, bool>("dead");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, float> HingeDeadTimerField =
        AccessTools.FieldRefAccess<PhysGrabHinge, float>("deadTimer");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, bool> HingeClosedField =
        AccessTools.FieldRefAccess<PhysGrabHinge, bool>("closed");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, bool> HingeClosingField =
        AccessTools.FieldRefAccess<PhysGrabHinge, bool>("closing");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, HingeJoint> HingeJointField =
        AccessTools.FieldRefAccess<PhysGrabHinge, HingeJoint>("joint");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, Vector3> HingeRestPosField =
        AccessTools.FieldRefAccess<PhysGrabHinge, Vector3>("restPosition");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, Quaternion> HingeRestRotField =
        AccessTools.FieldRefAccess<PhysGrabHinge, Quaternion>("restRotation");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, PhysGrabObject> HingePhysGrabField =
        AccessTools.FieldRefAccess<PhysGrabHinge, PhysGrabObject>("physGrabObject");
    private static readonly AccessTools.FieldRef<PhysGrabHinge, PhysGrabObjectImpactDetector> HingeImpactField =
        AccessTools.FieldRefAccess<PhysGrabHinge, PhysGrabObjectImpactDetector>("impactDetector");
    private static readonly AccessTools.FieldRef<PhysGrabObjectImpactDetector, bool> ImpactIsHingeField =
        AccessTools.FieldRefAccess<PhysGrabObjectImpactDetector, bool>("isHinge");
    private static readonly AccessTools.FieldRef<PhysGrabObjectImpactDetector, bool> ImpactIsBrokenHingeField =
        AccessTools.FieldRefAccess<PhysGrabObjectImpactDetector, bool>("isBrokenHinge");
    private static readonly System.Reflection.MethodInfo? HingeOpenImpulseMethod =
        AccessTools.Method(typeof(PhysGrabHinge), "OpenImpulse");
    private static readonly System.Reflection.MethodInfo? HingeCloseImpulseMethod =
        AccessTools.Method(typeof(PhysGrabHinge), "CloseImpulse", new[] { typeof(bool), typeof(bool) });
    private static readonly System.Reflection.MethodInfo? HingeWallTagSetMethod =
        AccessTools.Method(typeof(PhysGrabHinge), "WallTagSet");

    private class HingeSnapshot
    {
        public Vector3 Anchor;
        public Vector3 Axis;
        public bool AutoConfigureConnectedAnchor;
        public Vector3 ConnectedAnchor;
        public Rigidbody? ConnectedBody;
        public bool UseLimits;
        public JointLimits Limits;
        public bool UseSpring;
        public JointSpring Spring;
        public float BreakForce;
        public float BreakTorque;
        public bool EnableCollision;
        public int OriginalLayer;
        public Vector3 FallbackPosition;
        public Quaternion FallbackRotation;
    }

    private static readonly Dictionary<int, HingeSnapshot> HingeSnapshots = new();

    internal enum PoltergeistAction
    {
        None,
        Slam,
        Repair
    }

    public static void RecordHingeSnapshot(PhysGrabHinge hinge)
    {
        try
        {
            if (hinge == null || hinge.gameObject == null) return;
            var j = HingeJointField(hinge) ?? hinge.GetComponent<HingeJoint>();
            if (j == null) return;

            HingeSnapshots[hinge.GetInstanceID()] = new HingeSnapshot
            {
                Anchor = j.anchor,
                Axis = j.axis,
                AutoConfigureConnectedAnchor = j.autoConfigureConnectedAnchor,
                ConnectedAnchor = j.connectedAnchor,
                ConnectedBody = j.connectedBody,
                UseLimits = j.useLimits,
                Limits = j.limits,
                UseSpring = j.useSpring,
                Spring = j.spring,
                BreakForce = j.breakForce,
                BreakTorque = j.breakTorque,
                EnableCollision = j.enableCollision,
                OriginalLayer = hinge.gameObject.layer,
                FallbackPosition = hinge.transform.position,
                FallbackRotation = hinge.transform.rotation
            };
        }
        catch { }
    }

    internal static PoltergeistAction ChoosePoltergeistAction(int intactCount, int brokenCount, float roll)
    {
        if (intactCount <= 0 && brokenCount <= 0) return PoltergeistAction.None;
        if (brokenCount <= 0) return PoltergeistAction.Slam;
        if (intactCount <= 0) return PoltergeistAction.Repair;
        return roll < 0.5f ? PoltergeistAction.Repair : PoltergeistAction.Slam;
    }

    public static void RollEventForNewLevel()
    {
        RestoreGravity();

        var pool = BuildEnabledPool();
        if (pool.Count == 0)
        {
            CurrentEvent = LevelEventType.None;
        }
        else
        {
            if (pool.Count > 1 && _previousEvent != LevelEventType.None)
            {
                pool.Remove(_previousEvent);
            }
            CurrentEvent = pool[UnityEngine.Random.Range(0, pool.Count)];
            _previousEvent = CurrentEvent;
        }

        // Roll simultaneous Slot 2 World/Map event
        if (Plugin.EnableWorldEvents.Value)
        {
            var worldPool = BuildEnabledWorldPool(CurrentEvent);
            if (worldPool.Count == 0)
            {
                CurrentWorldEvent = WorldEventType.None;
            }
            else
            {
                if (worldPool.Count > 1 && _previousWorldEvent != WorldEventType.None)
                {
                    worldPool.Remove(_previousWorldEvent);
                }
                CurrentWorldEvent = worldPool[UnityEngine.Random.Range(0, worldPool.Count)];
                _previousWorldEvent = CurrentWorldEvent;
            }
        }
        else
        {
            CurrentWorldEvent = WorldEventType.None;
        }

        AnyPlayerDiedThisLevel = false;
        TotalBountyEarnedK = 0;
        TotalEscapeBonusK = 0;
        CurrentEscapePanic = EscapePanicType.None;
        _escapePanicTriggered = false;
        ExpressTimeLeft = 0f;
        ExpressSucceeded = false;
        ExpressFailed = false;
        ResetHotPotatoState();
        _hotPotatoCooldown = 18f;
        _announcedThisLevel = false;
        _jackpotApplied = false;
        _announceDelay = 3.0f;
        _regenTimer = Plugin.RegenAuraIntervalSec.Value;
        _poltergeistTimer = Plugin.PoltergeistIntervalSec.Value;
        _loudmouthTimer = Plugin.LoudmouthIntervalSec.Value;
        _tremorTimer = 2.0f;
        LastAttackerByEnemyId.Clear();
        CampByPlayerId.Clear();
        HingeSnapshots.Clear();
        ClearTruckMessageQueue();

        if (CurrentWorldEvent == WorldEventType.LowGravity)
        {
            ApplyGravityScale(Plugin.LowGravityMultiplier.Value);
        }
        else if (CurrentWorldEvent == WorldEventType.HeavyGravity)
        {
            ApplyGravityScale(Plugin.HeavyGravityMultiplier.Value);
        }

        Plugin.Log.LogInfo($"Rolled events -> Slot1: {CurrentEvent}, Slot2(World): {CurrentWorldEvent}");
    }

    private static void ResetHotPotatoState()
    {
        IsHotPotatoActive = false;
        _hotPotatoHolder = null;
        HotPotatoHolderName = "";
        HotPotatoTimeLeft = 0f;
        _hotPotatoPassCooldown = 0f;
        _hotPotatoWarned5 = false;
        _hotPotatoWarned3 = false;
    }

    private static int GetLobbyPlayerCount()
    {
        try
        {
            if (GameDirector.instance != null && GameDirector.instance.PlayerList != null)
            {
                int count = 0;
                foreach (var p in GameDirector.instance.PlayerList)
                {
                    if (p != null) count++;
                }
                return count;
            }
        }
        catch { }
        return 1;
    }

    private static List<WorldEventType> BuildEnabledWorldPool(LevelEventType slot1)
    {
        var list = new List<WorldEventType>(8);
        if (Plugin.EnableLowGravity.Value) list.Add(WorldEventType.LowGravity);
        if (Plugin.EnableHeavyGravity.Value) list.Add(WorldEventType.HeavyGravity);
        if (Plugin.EnablePoltergeist.Value) list.Add(WorldEventType.Poltergeist);
        if (Plugin.EnableLoudmouth.Value) list.Add(WorldEventType.Loudmouth);
        if (Plugin.EnableCampEject.Value) list.Add(WorldEventType.CampEject);
        if (Plugin.EnableHotPotato.Value && GetLobbyPlayerCount() >= 2) list.Add(WorldEventType.HotPotato);
        if (Plugin.EnableRegenAura.Value) list.Add(WorldEventType.RegenAura);
        if (Plugin.EnableFragileMonsters.Value && slot1 != LevelEventType.TitanBounty)
            list.Add(WorldEventType.FragileMonsters);
        return list;
    }

    private static List<EscapePanicType> BuildEnabledEscapePool(WorldEventType slot2)
    {
        var list = new List<EscapePanicType>(5);
        if (Plugin.EnableAdrenalineEscape.Value) list.Add(EscapePanicType.AdrenalineEscape);
        if (Plugin.EnableCollapseTremors.Value) list.Add(EscapePanicType.CollapseTremors);
        if (Plugin.EnableExpressEscape.Value) list.Add(EscapePanicType.ExpressEscape);
        if (Plugin.EnableShockwaveBreak.Value) list.Add(EscapePanicType.ShockwaveBreak);
        if (Plugin.EnableZeroGEscape.Value && slot2 != WorldEventType.LowGravity)
            list.Add(EscapePanicType.ZeroGEscape);
        return list;
    }

    public static bool IsHeavyGravityActive =>
        _gravityModified && CurrentWorldEvent == WorldEventType.HeavyGravity;

    public static Vector3 GetHeavyGravityCompensation()
    {
        float compY = ComputeHeavyGravityCompensation(Physics.gravity.y, _originalGravity.y);
        return compY > 0f ? new Vector3(0f, compY, 0f) : Vector3.zero;
    }

    internal static float ComputeHeavyGravityCompensation(float currentGravityY, float originalGravityY)
    {
        // Both values are negative in Unity (e.g. -13.73 vs -9.81).
        // Only compensate when gravity is stronger downward than baseline.
        if (currentGravityY >= originalGravityY) return 0f;
        return originalGravityY - currentGravityY;
    }

    private static void ApplyGravityScale(float multiplier)
    {
        if (!_gravityModified)
        {
            _originalGravity = Physics.gravity;
            _gravityModified = true;
        }
        Physics.gravity = _originalGravity * multiplier;
    }

    public static void RestoreGravity()
    {
        if (_gravityModified)
        {
            Physics.gravity = _originalGravity;
            _gravityModified = false;
        }
    }

    private static List<LevelEventType> BuildEnabledPool()
    {
        var list = new List<LevelEventType>(12);
        if (Plugin.EnableGoldRush.Value) list.Add(LevelEventType.GoldRush);
        if (Plugin.EnableIroncladLoot.Value) list.Add(LevelEventType.IroncladLoot);
        if (Plugin.EnableBountyHunt.Value) list.Add(LevelEventType.BountyHunt);
        if (Plugin.EnableOverchargedGear.Value) list.Add(LevelEventType.OverchargedGear);
        if (Plugin.EnableBloodlust.Value) list.Add(LevelEventType.Bloodlust);
        if (Plugin.EnableHighStakes.Value) list.Add(LevelEventType.HighStakes);
        if (Plugin.EnableTitanBounty.Value) list.Add(LevelEventType.TitanBounty);
        if (Plugin.EnableFeatherweight.Value) list.Add(LevelEventType.Featherweight);
        if (Plugin.EnableJackpotValuable.Value) list.Add(LevelEventType.JackpotValuable);
        if (Plugin.EnableCleanRunBonus.Value) list.Add(LevelEventType.CleanRunBonus);
        if (Plugin.EnableStunFestival.Value) list.Add(LevelEventType.StunFestival);
        if (Plugin.EnableKnockbackChaos.Value) list.Add(LevelEventType.KnockbackChaos);
        return list;
    }

    public static void Tick(float dt)
    {
        if (dt <= 0f || dt > 0.5f) return;

        bool isHost;
        try { isHost = SemiFunc.IsMasterClientOrSingleplayer(); }
        catch { return; }

        if (!isHost)
        {
            RestoreGravity();
            CurrentEvent = LevelEventType.None;
            CurrentWorldEvent = WorldEventType.None;
            CurrentEscapePanic = EscapePanicType.None;
            ResetHotPotatoState();
            ClearTruckMessageQueue();
            _wasInLevel = false;
            return;
        }

        bool inLevel;
        bool inShop;
        bool inLobby;
        try
        {
            inLevel = SemiFunc.RunIsLevel();
            inShop = SemiFunc.RunIsShop();
            inLobby = SemiFunc.RunIsLobby() || SemiFunc.RunIsLobbyMenu();
        }
        catch { return; }

        if (inLevel && !_wasInLevel)
        {
            _wasInLevel = true;
            _pendingCleanRunPayout = false;
            if (CurrentEvent == LevelEventType.None && CurrentWorldEvent == WorldEventType.None)
            {
                RollEventForNewLevel();
            }
        }
        else if (!inLevel && _wasInLevel)
        {
            _wasInLevel = false;
            bool earnedCleanRun = CurrentEvent == LevelEventType.CleanRunBonus && !AnyPlayerDiedThisLevel && inShop;
            RestoreGravity();
            CurrentEvent = LevelEventType.None;
            CurrentWorldEvent = WorldEventType.None;
            CurrentEscapePanic = EscapePanicType.None;
            _escapePanicTriggered = false;
            ResetHotPotatoState();
            ClearTruckMessageQueue();
            LastAttackerByEnemyId.Clear();

            if (earnedCleanRun)
            {
                _pendingCleanRunPayout = true;
                _cleanRunDelay = 2.5f;
            }
        }

        if (inLobby)
        {
            RestoreGravity();
            CurrentEvent = LevelEventType.None;
            CurrentWorldEvent = WorldEventType.None;
            CurrentEscapePanic = EscapePanicType.None;
            _escapePanicTriggered = false;
            ResetHotPotatoState();
            ClearTruckMessageQueue();
            _pendingCleanRunPayout = false;
            LastAttackerByEnemyId.Clear();
        }

        if (_pendingCleanRunPayout)
        {
            if (!inShop)
            {
                _pendingCleanRunPayout = false;
            }
            else
            {
                _cleanRunDelay -= dt;
                if (_cleanRunDelay <= 0f)
                {
                    _pendingCleanRunPayout = false;
                    PayCleanRunBonus();
                }
            }
        }

        if (!inLevel) return;

        // Track player deaths for Clean Run Bonus
        if (CurrentEvent == LevelEventType.CleanRunBonus && !AnyPlayerDiedThisLevel)
        {
            CheckAnyPlayerDead();
        }

        // Wait until level generation finishes before applying Jackpot, World Modifiers, Escape Panic & announcing
        bool genDone = false;
        try { genDone = SemiFunc.LevelGenDone(); } catch { }
        if (!genDone) return;

        // Check Final Extraction Panic trigger (Slot 3)
        if (Plugin.EnableEscapePanic.Value && !_escapePanicTriggered)
        {
            try
            {
                if (RoundDirector.instance != null && AllExtractionsCompletedField(RoundDirector.instance))
                {
                    _escapePanicTriggered = true;
                    TriggerEscapePanic();
                }
            }
            catch { }
        }

        if (CurrentEscapePanic != EscapePanicType.None)
        {
            TickEscapePanic(dt);
        }

        if (CurrentWorldEvent == WorldEventType.RegenAura)
        {
            _regenTimer -= dt;
            if (_regenTimer <= 0f)
            {
                _regenTimer = Mathf.Max(0.5f, Plugin.RegenAuraIntervalSec.Value);
                ApplyRegenTick();
            }
        }
        else if (CurrentWorldEvent == WorldEventType.Poltergeist)
        {
            _poltergeistTimer -= dt;
            if (_poltergeistTimer <= 0f)
            {
                float baseInterval = Mathf.Max(2.0f, Plugin.PoltergeistIntervalSec.Value);
                _poltergeistTimer = UnityEngine.Random.Range(baseInterval * 0.7f, baseInterval * 1.3f);
                TriggerPoltergeistDoor();
            }
        }
        else if (CurrentWorldEvent == WorldEventType.Loudmouth)
        {
            _loudmouthTimer -= dt;
            if (_loudmouthTimer <= 0f)
            {
                _loudmouthTimer = Mathf.Max(5.0f, Plugin.LoudmouthIntervalSec.Value);
                TriggerLoudmouthShout();
            }
        }
        else if (CurrentWorldEvent == WorldEventType.CampEject)
        {
            TickCampEject(dt);
        }
        else if (CurrentWorldEvent == WorldEventType.HotPotato)
        {
            TickHotPotato(dt);
        }

        if (!_jackpotApplied && CurrentEvent == LevelEventType.JackpotValuable)
        {
            _jackpotApplied = true;
            ApplyJackpotToRandomValuable();
        }

        if (!_announcedThisLevel && (CurrentEvent != LevelEventType.None || CurrentWorldEvent != WorldEventType.None))
        {
            bool inMainState = GameDirector.instance != null
                && GameDirector.instance.currentState == GameDirector.gameState.Main;
            if (inMainState)
            {
                _announceDelay -= dt;
                if (_announceDelay <= 0f)
                {
                    _announcedThisLevel = true;
                    bool zh = Plugin.Language.Value == EventLanguage.Chinese;
                    string prefix = zh ? "[回合乱斗]" : "[Chaos]";
                    var parts = new List<string>(2);
                    var truckLines = new List<string>(2);
                    if (CurrentEvent != LevelEventType.None)
                    {
                        var (n1, d1, _) = GetEventMeta(CurrentEvent, zh);
                        parts.Add($"{n1}: {d1}");
                        truckLines.Add($"<b>{n1}</b>: {d1}");
                    }
                    if (CurrentWorldEvent != WorldEventType.None)
                    {
                        var (n2, d2, _) = GetWorldEventMeta(CurrentWorldEvent, zh);
                        parts.Add($"{n2}: {d2}");
                        truckLines.Add($"<b>{n2}</b>: {d2}");
                    }
                    if (parts.Count > 0)
                    {
                        if (Plugin.AnnounceInChat.Value)
                            BroadcastChat($"{prefix} {string.Join(" | ", parts)}");
                        if (Plugin.AnnounceOnTruckScreen.Value)
                            PostToTruckScreen($"<b><color=#FFCC33>{prefix}</color></b>\n{string.Join("\n", truckLines)}");
                    }
                }
            }
        }

        TickTruckScreenQueue(dt);
    }

    private static void ApplyRegenTick()
    {
        if (GameDirector.instance == null || GameDirector.instance.PlayerList == null) return;
        int heal = Plugin.RegenAuraHealHP.Value;
        foreach (var p in GameDirector.instance.PlayerList)
        {
            if (p == null || p.playerHealth == null) continue;
            try
            {
                if (!DeadSetField(p) && !IsDisabledField(p))
                {
                    p.playerHealth.HealOther(heal, false);
                }
            }
            catch { }
        }
    }

    private static void TriggerPoltergeistDoor()
    {
        try
        {
            if (GameDirector.instance == null || GameDirector.instance.PlayerList == null) return;

            var alivePositions = new List<Vector3>();
            foreach (var p in GameDirector.instance.PlayerList)
            {
                if (p != null && !DeadSetField(p) && !IsDisabledField(p))
                    alivePositions.Add(p.transform.position);
            }
            if (alivePositions.Count == 0) return;

            var hinges = UnityEngine.Object.FindObjectsByType<PhysGrabHinge>(FindObjectsSortMode.None);
            if (hinges == null || hinges.Length == 0) return;

            var intactNearby = new List<PhysGrabHinge>();
            var brokenNearby = new List<PhysGrabHinge>();
            foreach (var h in hinges)
            {
                if (h == null || HingeDeadField(h)) continue;

                bool isBroken = HingeBrokenField(h);
                if (isBroken)
                {
                    if (!HingeSnapshots.ContainsKey(h.GetInstanceID())) continue;
                    var pgo = HingePhysGrabField(h);
                    if (pgo != null && pgo.grabbed) continue;
                }

                Vector3 pos = h.transform.position;
                bool isNearPlayer = false;
                foreach (var pPos in alivePositions)
                {
                    if ((pos - pPos).sqrMagnitude <= 22f * 22f)
                    {
                        isNearPlayer = true;
                        break;
                    }
                }

                if (!isNearPlayer) continue;
                if (isBroken) brokenNearby.Add(h);
                else intactNearby.Add(h);
            }

            var action = ChoosePoltergeistAction(intactNearby.Count, brokenNearby.Count, UnityEngine.Random.value);
            if (action == PoltergeistAction.Repair)
            {
                var chosenBroken = brokenNearby[UnityEngine.Random.Range(0, brokenNearby.Count)];
                if (TryRepairHinge(chosenBroken))
                {
                    return;
                }
                // Fallback to slamming an intact door if repair couldn't complete
                if (intactNearby.Count == 0) return;
            }
            else if (action == PoltergeistAction.None)
            {
                return;
            }

            var chosen = intactNearby[UnityEngine.Random.Range(0, intactNearby.Count)];
            var rb = chosen.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                float dir = UnityEngine.Random.value < 0.5f ? 1f : -1f;
                rb.AddForce(chosen.transform.forward * (dir * UnityEngine.Random.Range(5f, 10f)), ForceMode.Impulse);
                rb.AddTorque(Vector3.up * (dir * UnityEngine.Random.Range(6f, 12f)), ForceMode.Impulse);
            }

            if (HingeClosedField(chosen))
            {
                HingeOpenImpulseMethod?.Invoke(chosen, null);
            }
            else
            {
                HingeCloseImpulseMethod?.Invoke(chosen, new object[] { UnityEngine.Random.value < 0.5f, true });
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Poltergeist door tick failed: {ex.Message}");
        }
    }

    private static bool TryRepairHinge(PhysGrabHinge hinge)
    {
        try
        {
            if (hinge == null || hinge.gameObject == null) return false;
            if (!HingeSnapshots.TryGetValue(hinge.GetInstanceID(), out var snap)) return false;

            Vector3 targetPos = HingeRestPosField(hinge);
            Quaternion targetRot = HingeRestRotField(hinge);
            if (targetPos.sqrMagnitude < 0.0001f)
            {
                targetPos = snap.FallbackPosition;
                targetRot = snap.FallbackRotation;
            }

            var rb = hinge.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = targetPos;
                rb.rotation = targetRot;
            }
            hinge.transform.SetPositionAndRotation(targetPos, targetRot);

            // Restore original hinge collision layer on root & children
            hinge.gameObject.layer = snap.OriginalLayer;
            foreach (Transform child in hinge.transform)
            {
                if (child != null && child.gameObject != null)
                {
                    child.gameObject.layer = snap.OriginalLayer;
                }
            }

            // Re-attach HingeJoint with the original saved configuration
            var joint = HingeJointField(hinge) ?? hinge.GetComponent<HingeJoint>();
            if (joint == null)
            {
                joint = hinge.gameObject.AddComponent<HingeJoint>();
            }
            joint.connectedBody = snap.ConnectedBody;
            joint.anchor = snap.Anchor;
            joint.axis = snap.Axis;
            joint.autoConfigureConnectedAnchor = snap.AutoConfigureConnectedAnchor;
            if (!snap.AutoConfigureConnectedAnchor)
            {
                joint.connectedAnchor = snap.ConnectedAnchor;
            }
            joint.useLimits = snap.UseLimits;
            joint.limits = snap.Limits;
            joint.useSpring = snap.UseSpring;
            joint.spring = snap.Spring;
            joint.breakForce = snap.BreakForce;
            joint.breakTorque = snap.BreakTorque;
            joint.enableCollision = snap.EnableCollision;

            HingeJointField(hinge) = joint;
            HingeBrokenField(hinge) = false;
            HingeBrokenTimerField(hinge) = 0f;
            HingeDeadField(hinge) = false;
            HingeDeadTimerField(hinge) = 0f;
            HingeClosedField(hinge) = true;
            HingeClosingField(hinge) = false;

            var detector = HingeImpactField(hinge);
            if (detector != null)
            {
                ImpactIsHingeField(detector) = true;
                ImpactIsBrokenHingeField(detector) = false;
                detector.particleDisable = true;
            }

            HingeWallTagSetMethod?.Invoke(hinge, null);
            // Send vanilla CloseImpulseRPC so all clients hear the spooky snap-back slam
            HingeCloseImpulseMethod?.Invoke(hinge, new object[] { true, true });

            Plugin.Log.LogInfo($"[Poltergeist] Spookily repaired broken door '{hinge.name}'!");
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Poltergeist] Failed to repair hinge: {ex.Message}");
            return false;
        }
    }

    private static readonly string[] LoudmouthLinesEn =
    {
        "HEY MONSTERS, I'M OVER HERE!",
        "ANYBODY HOME?!",
        "DON'T MIND ME, JUST STEALING LOOT!",
        "FREE SNACKS OVER HERE!",
        "COME AND GET ME!"
    };

    private static readonly string[] LoudmouthLinesZh =
    {
        "怪物们，我在这儿呢！",
        "有人在家吗？！",
        "别管我，我只是来搬东西的！",
        "这里有免费外卖！",
        "有本事来抓我呀！"
    };

    private static void TriggerLoudmouthShout()
    {
        try
        {
            if (GameDirector.instance == null || GameDirector.instance.PlayerList == null) return;

            var candidates = new List<PlayerAvatar>();
            foreach (var p in GameDirector.instance.PlayerList)
            {
                if (p == null || DeadSetField(p) || IsDisabledField(p)) continue;
                bool inTruck = p.RoomVolumeCheck != null && RoomInTruckField(p.RoomVolumeCheck);
                if (!inTruck) candidates.Add(p);
            }

            if (candidates.Count == 0) return;

            var chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            bool zh = Plugin.Language.Value == EventLanguage.Chinese;
            string line = zh
                ? LoudmouthLinesZh[UnityEngine.Random.Range(0, LoudmouthLinesZh.Length)]
                : LoudmouthLinesEn[UnityEngine.Random.Range(0, LoudmouthLinesEn.Length)];

            // Speak directly from the chosen player's own robot TTS voice!
            SpeakAsPlayer(chosen, line);

            if (EnemyDirector.instance != null)
            {
                EnemyDirector.instance.SetInvestigate(chosen.transform.position, 22f, false);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Loudmouth shout failed: {ex.Message}");
        }
    }

    private static void TickCampEject(float dt)
    {
        if (GameDirector.instance == null || GameDirector.instance.PlayerList == null) return;
        if (GameDirector.instance.currentState != GameDirector.gameState.Main) return;
        float limit = Mathf.Max(15f, Plugin.CampEjectSeconds.Value);

        foreach (var p in GameDirector.instance.PlayerList)
        {
            if (p == null) continue;
            int pid = p.GetInstanceID();

            if (DeadSetField(p) || IsDisabledField(p))
            {
                CampByPlayerId.Remove(pid);
                continue;
            }

            bool inTruck = p.RoomVolumeCheck != null && RoomInTruckField(p.RoomVolumeCheck);

            int roomId = 0;
            if (inTruck)
            {
                roomId = -999; // Treat the truck as a room too so truck-camping also gets yeeted
            }
            else if (p.RoomVolumeCheck != null && p.RoomVolumeCheck.CurrentRooms != null && p.RoomVolumeCheck.CurrentRooms.Count > 0 && p.RoomVolumeCheck.CurrentRooms[0] != null)
            {
                roomId = p.RoomVolumeCheck.CurrentRooms[0].GetInstanceID();
            }

            Vector3 pos = p.transform.position;
            if (!CampByPlayerId.TryGetValue(pid, out var track))
            {
                CampByPlayerId[pid] = new CampTrack { RoomId = roomId, AnchorPos = pos, ElapsedSeconds = 0f };
                continue;
            }

            bool sameSpot = roomId != 0
                ? (track.RoomId == roomId)
                : ((pos - track.AnchorPos).sqrMagnitude <= 6f * 6f);

            if (!sameSpot)
            {
                track.RoomId = roomId;
                track.AnchorPos = pos;
                track.ElapsedSeconds = 0f;
                continue;
            }

            track.ElapsedSeconds += dt;
            if (track.ElapsedSeconds >= limit)
            {
                track.ElapsedSeconds = 0f;
                YeetPlayer(p);
            }
        }
    }

    private static void YeetPlayer(PlayerAvatar player)
    {
        YeetPlayerPure(player, Plugin.CampEjectForce.Value, 2.0f);
        string name = PlayerNameField(player) ?? "Player";
        bool zh = Plugin.Language.Value == EventLanguage.Chinese;
        string msg = zh
            ? $"[弹射起步] {name} 在同一个房间躲太久了，直接弹飞！"
            : $"[Camp Eject] {name} hid in the same room too long — YEETED!";
        if (Plugin.AnnounceInChat.Value)
        {
            BroadcastChat(msg);
        }
    }

    private static void YeetPlayerPure(PlayerAvatar player, float force, float tumbleTime = 2.0f)
    {
        try
        {
            var tumble = PlayerTumbleField(player);
            if (tumble != null)
            {
                tumble.TumbleRequest(true, false);
                tumble.TumbleOverrideTime(tumbleTime);
                Vector2 randDir = UnityEngine.Random.insideUnitCircle.normalized;
                Vector3 impulse = new Vector3(randDir.x, 0.85f, randDir.y).normalized * force;
                tumble.TumbleForce(impulse);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Ragdoll yeet failed: {ex.Message}");
        }
    }

    private static void TickHotPotato(float dt)
    {
        if (GameDirector.instance == null || GameDirector.instance.PlayerList == null) return;
        bool zh = Plugin.Language.Value == EventLanguage.Chinese;

        if (!IsHotPotatoActive)
        {
            _hotPotatoCooldown -= dt;
            if (_hotPotatoCooldown > 0f) return;

            var outsideAlive = new List<PlayerAvatar>();
            foreach (var p in GameDirector.instance.PlayerList)
            {
                if (p == null || DeadSetField(p) || IsDisabledField(p)) continue;
                bool inTruck = p.RoomVolumeCheck != null && RoomInTruckField(p.RoomVolumeCheck);
                if (!inTruck) outsideAlive.Add(p);
            }

            if (outsideAlive.Count == 0)
            {
                _hotPotatoCooldown = 5.0f;
                return;
            }

            _hotPotatoHolder = outsideAlive[UnityEngine.Random.Range(0, outsideAlive.Count)];
            HotPotatoHolderName = PlayerNameField(_hotPotatoHolder) ?? "Player";
            HotPotatoTimeLeft = Mathf.Max(5f, Plugin.HotPotatoFuseSec.Value);
            _hotPotatoPassCooldown = 1.2f;
            _hotPotatoWarned5 = false;
            _hotPotatoWarned3 = false;
            IsHotPotatoActive = true;

            int sec = Mathf.CeilToInt(HotPotatoTimeLeft);
            SpeakAsPlayer(_hotPotatoHolder, zh
                ? $"烫手山芋在我身上！{sec}秒！快碰队友或怪物！"
                : $"HOT POTATO ON ME! {sec} SECONDS! TOUCH SOMEONE!");
            Plugin.Log.LogInfo($"[HotPotato] Started on {HotPotatoHolderName} ({sec}s)");
            return;
        }

        if (_hotPotatoHolder == null || DeadSetField(_hotPotatoHolder) || IsDisabledField(_hotPotatoHolder))
        {
            ResetHotPotatoState();
            _hotPotatoCooldown = Mathf.Max(10f, Plugin.HotPotatoIntervalSec.Value);
            return;
        }

        HotPotatoTimeLeft -= dt;
        if (_hotPotatoPassCooldown > 0f) _hotPotatoPassCooldown -= dt;

        // Countdown voice alerts directly from the bomb holder's robot
        if (!_hotPotatoWarned5 && HotPotatoTimeLeft <= 5.0f && HotPotatoTimeLeft > 3.0f)
        {
            _hotPotatoWarned5 = true;
            SpeakAsPlayer(_hotPotatoHolder, zh ? "还剩五秒！快帮帮我！" : "FIVE SECONDS LEFT! HELP!");
        }
        else if (!_hotPotatoWarned3 && HotPotatoTimeLeft <= 3.0f && HotPotatoTimeLeft > 0.5f)
        {
            _hotPotatoWarned3 = true;
            SpeakAsPlayer(_hotPotatoHolder, zh ? "三！二！一！" : "THREE! TWO! ONE!");
        }

        Vector3 holderPos = _hotPotatoHolder.transform.position;

        // 1) Check if holder shoves the Hot Potato onto a living monster (3.2m)
        if (EnemyDirector.instance != null && EnemyDirector.instance.enemiesSpawned != null)
        {
            foreach (var parent in EnemyDirector.instance.enemiesSpawned)
            {
                if (parent == null || !EnemyParentSpawnedField(parent)) continue;
                var enemy = EnemyParentEnemyField(parent);
                if (enemy == null) continue;
                Vector3 ePos = enemy.CenterTransform != null ? enemy.CenterTransform.position : enemy.transform.position;
                if ((ePos - holderPos).sqrMagnitude <= 3.2f * 3.2f)
                {
                    StunAndLaunchEnemy(enemy, holderPos, 4.5f, 16f);
                    SpeakAsPlayer(_hotPotatoHolder, zh
                        ? "轰！我把烫手山芋塞给怪物了！"
                        : "BOOM! SHOVED THE HOT POTATO ONTO A MONSTER!");
                    Plugin.Log.LogInfo($"[HotPotato] {HotPotatoHolderName} passed bomb onto monster '{parent.enemyName}'!");
                    ResetHotPotatoState();
                    _hotPotatoCooldown = Mathf.Max(10f, Plugin.HotPotatoIntervalSec.Value);
                    return;
                }
            }
        }

        // 2) Check if holder passes the Hot Potato to a teammate (2.8m)
        if (_hotPotatoPassCooldown <= 0f)
        {
            foreach (var other in GameDirector.instance.PlayerList)
            {
                if (other == null || other == _hotPotatoHolder || DeadSetField(other) || IsDisabledField(other)) continue;
                if ((other.transform.position - holderPos).sqrMagnitude <= 2.8f * 2.8f)
                {
                    _hotPotatoHolder = other;
                    HotPotatoHolderName = PlayerNameField(other) ?? "Player";
                    _hotPotatoPassCooldown = 1.2f;
                    int rem = Mathf.Max(1, Mathf.CeilToInt(HotPotatoTimeLeft));
                    SpeakAsPlayer(other, zh
                        ? $"完了！烫手山芋传给我了！还剩 {rem} 秒！"
                        : $"NO! I GOT THE HOT POTATO! {rem} SECONDS!");
                    Plugin.Log.LogInfo($"[HotPotato] Passed to {HotPotatoHolderName} ({rem}s left)");
                    return;
                }
            }
        }

        // 3) Timer hit 0 -> 0 HP pure funny ragdoll yeet!
        if (HotPotatoTimeLeft <= 0f)
        {
            var victim = _hotPotatoHolder;
            YeetPlayerPure(victim, Plugin.CampEjectForce.Value, 2.0f);
            SpeakAsPlayer(victim, zh
                ? "砰！烫手山芋炸了，我起飞了！"
                : "BOOM! HOT POTATO YEETED ME!");
            Plugin.Log.LogInfo($"[HotPotato] Exploded (0 HP pure yeet) on {HotPotatoHolderName}");
            ResetHotPotatoState();
            _hotPotatoCooldown = Mathf.Max(10f, Plugin.HotPotatoIntervalSec.Value);
        }
    }

    private static void TriggerEscapePanic()
    {
        var pool = BuildEnabledEscapePool(CurrentWorldEvent);
        if (pool.Count == 0)
        {
            CurrentEscapePanic = EscapePanicType.None;
            return;
        }

        if (pool.Count > 1 && _previousEscapePanic != EscapePanicType.None)
        {
            pool.Remove(_previousEscapePanic);
        }

        CurrentEscapePanic = pool[UnityEngine.Random.Range(0, pool.Count)];
        _previousEscapePanic = CurrentEscapePanic;

        bool zh = Plugin.Language.Value == EventLanguage.Chinese;
        var (name, desc, _) = GetEscapePanicMeta(CurrentEscapePanic, zh);
        string prefix = zh ? "[撤离危机]" : "[ESCAPE PANIC]";

        if (Plugin.AnnounceInChat.Value)
            BroadcastChat($"{prefix} {name}: {desc}");
        if (Plugin.AnnounceOnTruckScreen.Value)
            PostToTruckScreen($"<b><color=#FF5555>{prefix}</color></b>\n<b>{name}</b>: {desc}");

        Plugin.Log.LogInfo($"[EscapePanic] Triggered -> {CurrentEscapePanic}");

        switch (CurrentEscapePanic)
        {
            case EscapePanicType.AdrenalineEscape:
                HealAllLivingPlayers(Plugin.AdrenalineEscapeHealHP.Value);
                break;
            case EscapePanicType.CollapseTremors:
                _tremorTimer = 2.0f;
                break;
            case EscapePanicType.ExpressEscape:
                ExpressTimeLeft = Mathf.Max(15f, Plugin.ExpressEscapeTimeLimitSec.Value);
                ExpressSucceeded = false;
                ExpressFailed = false;
                break;
            case EscapePanicType.ShockwaveBreak:
                int affected = TriggerShockwaveBreak();
                Plugin.Log.LogInfo($"[EscapePanic] Shockwave Break stunned/launched {affected} active monsters.");
                break;
            case EscapePanicType.ZeroGEscape:
                ApplyGravityScale(Plugin.ZeroGEscapeGravityMultiplier.Value);
                break;
        }
    }

    private static void TickEscapePanic(float dt)
    {
        if (CurrentEscapePanic == EscapePanicType.CollapseTremors)
        {
            _tremorTimer -= dt;
            if (_tremorTimer <= 0f)
            {
                _tremorTimer = Mathf.Max(2.5f, Plugin.CollapseTremorIntervalSec.Value);
                TriggerCollapseTremor();
            }
        }
        else if (CurrentEscapePanic == EscapePanicType.ExpressEscape && !ExpressSucceeded && !ExpressFailed)
        {
            bool allInTruck = false;
            try { allInTruck = SemiFunc.PlayersAllInTruck(); } catch { }

            if (allInTruck)
            {
                ExpressSucceeded = true;
                int bonusK = Plugin.ExpressEscapeBonusK.Value;
                try
                {
                    SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() + bonusK);
                    TotalEscapeBonusK += bonusK;
                }
                catch { }

                bool zh = Plugin.Language.Value == EventLanguage.Chinese;
                int secLeft = Mathf.Max(1, Mathf.CeilToInt(ExpressTimeLeft));
                string msg = zh
                    ? $"[限时撤离奖] 成功提前 {secLeft} 秒回到卡车！团队获得 +${bonusK}K！"
                    : $"[Express Escape] Made it to the truck with {secLeft}s to spare! +${bonusK}K bonus!";
                if (Plugin.AnnounceInChat.Value) BroadcastChat(msg);
                if (Plugin.AnnounceOnTruckScreen.Value) PostToTruckScreen(msg);
                return;
            }

            ExpressTimeLeft -= dt;
            if (ExpressTimeLeft <= 0f)
            {
                ExpressTimeLeft = 0f;
                ExpressFailed = true;
                bool zh = Plugin.Language.Value == EventLanguage.Chinese;
                if (Plugin.AnnounceInChat.Value)
                {
                    BroadcastChat(zh
                        ? "[限时撤离奖] 倒计时结束，错失限时奖金！"
                        : "[Express Escape] Timer expired — missed the express bonus!");
                }
            }
        }
    }

    private static void HealAllLivingPlayers(int healHP)
    {
        if (healHP <= 0 || GameDirector.instance == null || GameDirector.instance.PlayerList == null) return;
        foreach (var p in GameDirector.instance.PlayerList)
        {
            if (p == null || p.playerHealth == null) continue;
            try
            {
                if (!DeadSetField(p) && !IsDisabledField(p))
                    p.playerHealth.HealOther(healHP, true);
            }
            catch { }
        }
    }

    private static int TriggerShockwaveBreak()
    {
        int count = 0;
        if (EnemyDirector.instance == null || EnemyDirector.instance.enemiesSpawned == null) return 0;

        Vector3 center = PlayerAvatar.instance != null ? PlayerAvatar.instance.transform.position : Vector3.zero;
        float stunSec = Mathf.Max(2f, Plugin.ShockwaveBreakStunSec.Value);

        foreach (var parent in EnemyDirector.instance.enemiesSpawned)
        {
            if (parent == null || !EnemyParentSpawnedField(parent)) continue;
            var enemy = EnemyParentEnemyField(parent);
            if (enemy == null) continue;
            StunAndLaunchEnemy(enemy, center, stunSec, 14f);
            count++;
        }

        return count;
    }

    private static void StunAndLaunchEnemy(Enemy enemy, Vector3 awayFromPos, float stunSeconds, float launchForce)
    {
        try
        {
            if (EnemyHasStateStunnedField(enemy))
            {
                var stunned = EnemyStateStunnedField(enemy);
                if (stunned != null)
                    stunned.Set(stunSeconds);
            }

            if (EnemyHasRigidbodyField(enemy))
            {
                var erb = EnemyRigidbodyField(enemy);
                var rb = erb != null ? EnemyRbField(erb) : null;
                if (rb != null && !rb.isKinematic)
                {
                    Vector3 dir = rb.position - awayFromPos;
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 0.01f)
                    {
                        Vector2 r = UnityEngine.Random.insideUnitCircle.normalized;
                        dir = new Vector3(r.x, 0f, r.y);
                    }
                    Vector3 impulse = (dir.normalized + Vector3.up * 0.65f).normalized * launchForce;
                    rb.AddForce(impulse, ForceMode.Impulse);
                }
            }
        }
        catch { }
    }

    private static void TriggerCollapseTremor()
    {
        try
        {
            if (GameDirector.instance == null || GameDirector.instance.PlayerList == null) return;

            var alivePlayers = new List<PlayerAvatar>();
            foreach (var p in GameDirector.instance.PlayerList)
            {
                if (p != null && !DeadSetField(p) && !IsDisabledField(p))
                    alivePlayers.Add(p);
            }
            if (alivePlayers.Count == 0) return;

            // 1) Hop nearby loose valuables/props (visible to vanilla friends!)
            var valuables = UnityEngine.Object.FindObjectsByType<ValuableObject>(FindObjectsSortMode.None);
            int hopped = 0;
            if (valuables != null)
            {
                foreach (var v in valuables)
                {
                    if (v == null || hopped >= 16) break;
                    Vector3 vPos = v.transform.position;
                    bool nearAny = false;
                    foreach (var p in alivePlayers)
                    {
                        if ((vPos - p.transform.position).sqrMagnitude <= 22f * 22f) { nearAny = true; break; }
                    }
                    if (!nearAny) continue;

                    var rb = v.GetComponent<Rigidbody>();
                    if (rb != null && !rb.isKinematic)
                    {
                        Vector2 side = UnityEngine.Random.insideUnitCircle * 1.4f;
                        rb.AddForce(new Vector3(side.x, UnityEngine.Random.Range(2.2f, 3.8f), side.y), ForceMode.VelocityChange);
                        hopped++;
                    }
                }
            }

            // 2) Slam 2 nearby doors
            TriggerPoltergeistDoor();
            TriggerPoltergeistDoor();

            // 3) Jostle spawned monsters slightly
            if (EnemyDirector.instance != null && EnemyDirector.instance.enemiesSpawned != null)
            {
                foreach (var parent in EnemyDirector.instance.enemiesSpawned)
                {
                    if (parent == null || !EnemyParentSpawnedField(parent)) continue;
                    var enemy = EnemyParentEnemyField(parent);
                    if (enemy == null || !EnemyHasRigidbodyField(enemy)) continue;
                    var erb = EnemyRigidbodyField(enemy);
                    var rb = erb != null ? EnemyRbField(erb) : null;
                    if (rb != null && !rb.isKinematic)
                    {
                        Vector2 j = UnityEngine.Random.insideUnitCircle.normalized * 5f;
                        rb.AddForce(new Vector3(j.x, 4f, j.y), ForceMode.Impulse);
                    }
                }
            }

            // 4) Lightly jostle standing players outside the truck (30% chance so it's chaotic, not annoying)
            foreach (var p in alivePlayers)
            {
                bool inTruck = p.RoomVolumeCheck != null && RoomInTruckField(p.RoomVolumeCheck);
                if (!inTruck && UnityEngine.Random.value < 0.30f)
                {
                    YeetPlayerPure(p, 5.5f, 0.55f);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Collapse Tremor tick failed: {ex.Message}");
        }
    }

    private static void CheckAnyPlayerDead()
    {
        if (GameDirector.instance == null || GameDirector.instance.PlayerList == null) return;
        foreach (var p in GameDirector.instance.PlayerList)
        {
            if (p == null) continue;
            try
            {
                if (DeadSetField(p) || IsDisabledField(p))
                {
                    AnyPlayerDiedThisLevel = true;
                    break;
                }
            }
            catch { }
        }
    }

    private static void ApplyJackpotToRandomValuable()
    {
        try
        {
            var valuables = UnityEngine.Object.FindObjectsByType<ValuableObject>(FindObjectsSortMode.None);
            if (valuables == null || valuables.Length == 0) return;

            var chosen = valuables[UnityEngine.Random.Range(0, valuables.Length)];
            if (chosen == null) return;

            float mult = Plugin.JackpotMultiplier.Value;
            float newVal = Mathf.Round((DollarCurrentField(chosen) * mult) / 100f) * 100f;
            if (newVal < 100f) newVal = 100f;

            DollarOriginalField(chosen) = newVal;
            DollarCurrentField(chosen) = newVal;

            var pv = chosen.GetComponent<PhotonView>();
            if (SemiFunc.IsMultiplayer() && pv != null)
            {
                pv.RPC("DollarValueSetRPC", RpcTarget.All, newVal);
            }

            Plugin.Log.LogInfo($"Jackpot Valuable selected: '{chosen.name}' -> ${newVal:N0}");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Failed to apply Jackpot Valuable: {ex.Message}");
        }
    }

    private static void PayCleanRunBonus()
    {
        try
        {
            int bonusK = Plugin.CleanRunBonusK.Value;
            int current = SemiFunc.StatGetRunCurrency();
            SemiFunc.StatSetRunCurrency(current + bonusK);

            bool zh = Plugin.Language.Value == EventLanguage.Chinese;
            string msg = zh
                ? $"[回合乱斗] 完美零伤亡通关！团队获得额外奖励 +${bonusK}K！"
                : $"[Chaos] Flawless Run (0 deaths)! Team awarded +${bonusK}K bonus!";
            if (Plugin.AnnounceInChat.Value)
                BroadcastChat(msg);

            Plugin.Log.LogInfo($"Clean Run Bonus paid: +${bonusK}K");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Clean Run Bonus payout failed: {ex.Message}");
        }
    }

    public static void RecordEnemyHit(Enemy enemy, PlayerAvatar attacker)
    {
        if (enemy == null || attacker == null) return;
        LastAttackerByEnemyId[enemy.GetInstanceID()] = attacker;
    }

    public static void OnEnemyKilled(Enemy enemy)
    {
        if (enemy == null) return;
        if (CurrentEvent == LevelEventType.None && CurrentEscapePanic != EscapePanicType.AdrenalineEscape) return;

        int id = enemy.GetInstanceID();
        LastAttackerByEnemyId.TryGetValue(id, out var killer);
        LastAttackerByEnemyId.Remove(id);

        if (CurrentEscapePanic == EscapePanicType.AdrenalineEscape)
        {
            int escapeK = Plugin.AdrenalineEscapeKillBonusK.Value;
            try
            {
                SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() + escapeK);
                TotalEscapeBonusK += escapeK;
                Plugin.Log.LogInfo($"[AdrenalineEscape] Kill bonus +${escapeK}K (escape total: +${TotalEscapeBonusK}K)");
            }
            catch { }
        }

        if (CurrentEvent == LevelEventType.BountyHunt || CurrentEvent == LevelEventType.TitanBounty)
        {
            int bountyK = GetBountyK(enemy);
            if (CurrentEvent == LevelEventType.TitanBounty)
                bountyK *= 2;

            try
            {
                int cur = SemiFunc.StatGetRunCurrency();
                SemiFunc.StatSetRunCurrency(cur + bountyK);
                TotalBountyEarnedK += bountyK;
                Plugin.Log.LogInfo($"Bounty payout: +${bountyK}K (total this level: ${TotalBountyEarnedK}K)");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Bounty payout failed: {ex.Message}");
            }
        }
        else if (CurrentEvent == LevelEventType.Bloodlust && killer != null && killer.playerHealth != null)
        {
            try
            {
                if (!DeadSetField(killer) && !IsDisabledField(killer))
                {
                    killer.playerHealth.HealOther(Plugin.BloodlustHealHP.Value, true);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Bloodlust heal failed: {ex.Message}");
            }
        }
    }

    private static int GetBountyK(Enemy enemy)
    {
        try
        {
            var parent = EnemyParentField(enemy);
            if (parent != null)
            {
                return parent.difficulty switch
                {
                    EnemyParent.Difficulty.Difficulty1 => Plugin.BountySmallK.Value,
                    EnemyParent.Difficulty.Difficulty2 => Plugin.BountyMediumK.Value,
                    EnemyParent.Difficulty.Difficulty3 => Plugin.BountyHeavyK.Value,
                    _ => Plugin.BountySmallK.Value
                };
            }
        }
        catch { }

        return Plugin.BountySmallK.Value;
    }

    public static bool ShouldShowHud()
    {
        try
        {
            if (CurrentEvent == LevelEventType.None && CurrentWorldEvent == WorldEventType.None && CurrentEscapePanic == EscapePanicType.None) return false;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return false;
            if (MenuManager.instance != null && CurrentMenuPageField(MenuManager.instance) != null)
                return false;
            return SemiFunc.RunIsLevel();
        }
        catch
        {
            return false;
        }
    }

    public static (string Name, string Desc, Color Accent) GetEscapePanicMeta(EscapePanicType panic, bool zh)
    {
        Color crimson = new Color(1.0f, 0.34f, 0.38f);
        Color amber = new Color(1.0f, 0.72f, 0.20f);
        Color mint = new Color(0.28f, 0.94f, 0.62f);
        Color sky = new Color(0.45f, 0.80f, 1.0f);
        Color violet = new Color(0.84f, 0.54f, 1.0f);

        return panic switch
        {
            EscapePanicType.AdrenalineEscape => (
                zh ? "肾上腺素" : "Adrenaline Escape",
                zh ? $"全队立即恢复 +{Plugin.AdrenalineEscapeHealHP.Value} HP，撤离途中击杀怪物 +${Plugin.AdrenalineEscapeKillBonusK.Value}K！" : $"Team healed +{Plugin.AdrenalineEscapeHealHP.Value} HP & +${Plugin.AdrenalineEscapeKillBonusK.Value}K per monster kill!",
                mint),
            EscapePanicType.CollapseTremors => (
                zh ? "塌方地震" : "Collapse Tremors",
                zh ? "撤离途中地图会间歇震动，物品跳起、房门猛摔！" : "Periodic map tremors hop loose items, slam doors & jostle monsters!",
                amber),
            EscapePanicType.ExpressEscape => (
                zh ? "限时撤离奖" : "Express Escape",
                zh ? $"{Plugin.ExpressEscapeTimeLimitSec.Value:0} 秒内全员返回卡车可获得 +${Plugin.ExpressEscapeBonusK.Value}K 奖金！" : $"Get everyone back to the truck within {Plugin.ExpressEscapeTimeLimitSec.Value:0}s for +${Plugin.ExpressEscapeBonusK.Value}K!",
                crimson),
            EscapePanicType.ShockwaveBreak => (
                zh ? "震撼突围" : "Shockwave Break",
                zh ? $"提取冲击波震晕并击退所有怪物 {Plugin.ShockwaveBreakStunSec.Value:0} 秒，快跑回卡车！" : $"Extraction blast stunned & launched monsters for {Plugin.ShockwaveBreakStunSec.Value:0}s — RUN!",
                violet),
            EscapePanicType.ZeroGEscape => (
                zh ? "失重撤离" : "Zero-G Escape",
                zh ? $"撤离重力降至 {Mathf.RoundToInt(Plugin.ZeroGEscapeGravityMultiplier.Value * 100f)}%，飘着冲回卡车！" : $"Gravity dropped to {Mathf.RoundToInt(Plugin.ZeroGEscapeGravityMultiplier.Value * 100f)}% for the float-sprint back to the truck!",
                sky),
            _ => ("", "", Color.white)
        };
    }

    public static (string Name, string Desc, Color Accent) GetWorldEventMeta(WorldEventType evt, bool zh)
    {
        Color sky = new Color(0.45f, 0.78f, 1.0f);
        Color steel = new Color(0.76f, 0.62f, 1.0f);
        Color ghost = new Color(0.68f, 0.92f, 0.96f);
        Color mint = new Color(0.32f, 0.94f, 0.64f);
        Color orange = new Color(1.0f, 0.58f, 0.28f);

        return evt switch
        {
            WorldEventType.LowGravity => (
                zh ? "月球重力" : "Moon Gravity",
                zh ? $"物理重力降至 {Mathf.RoundToInt(Plugin.LowGravityMultiplier.Value * 100f)}%！" : $"Physics gravity reduced to {Mathf.RoundToInt(Plugin.LowGravityMultiplier.Value * 100f)}%!",
                sky),
            WorldEventType.HeavyGravity => (
                zh ? "超重星球" : "Heavy Gravity",
                zh ? $"物理重力提升至 {Mathf.RoundToInt(Plugin.HeavyGravityMultiplier.Value * 100f)}%！" : $"Physics gravity cranked up to {Mathf.RoundToInt(Plugin.HeavyGravityMultiplier.Value * 100f)}%!",
                steel),
            WorldEventType.Poltergeist => (
                zh ? "闹鬼大楼" : "Poltergeist",
                zh ? "附近的门会自己猛然甩动，断掉的门还会诡异地自己装回去！" : "Nearby doors randomly slam on their own — or broken doors spookily fix themselves!",
                ghost),
            WorldEventType.Loudmouth => (
                zh ? "大嗓门" : "Loudmouth",
                zh ? $"每 {Plugin.LoudmouthIntervalSec.Value:0} 秒随机一名玩家会大喊并吸引附近怪物！" : $"Every {Plugin.LoudmouthIntervalSec.Value:0}s a random player shouts loudly, alerting monsters!",
                orange),
            WorldEventType.CampEject => (
                zh ? "弹射起步" : "Camp Eject",
                zh ? $"在同一个房间躲超过 {Plugin.CampEjectSeconds.Value:0} 秒会被直接弹飞！" : $"Hide in the same room over {Plugin.CampEjectSeconds.Value:0}s and get ragdoll-yeeted!",
                orange),
            WorldEventType.HotPotato => (
                zh ? "烫手山芋" : "Hot Potato",
                zh ? $"每 {Plugin.HotPotatoIntervalSec.Value:0} 秒随机一名玩家语音倒计时 {Plugin.HotPotatoFuseSec.Value:0} 秒，碰队友或怪物传出，否则0伤弹飞！" : $"Every {Plugin.HotPotatoIntervalSec.Value:0}s a player yells a {Plugin.HotPotatoFuseSec.Value:0}s bomb in TTS — touch a teammate or monster, or get 0 HP yeeted!",
                new Color(1.0f, 0.36f, 0.32f)),
            WorldEventType.RegenAura => (
                zh ? "生命脉冲" : "Healing Pulse",
                zh ? $"全员每 {Plugin.RegenAuraIntervalSec.Value:0.#} 秒恢复 +{Plugin.RegenAuraHealHP.Value} HP！" : $"All players heal +{Plugin.RegenAuraHealHP.Value} HP every {Plugin.RegenAuraIntervalSec.Value:0.#}s!",
                mint),
            WorldEventType.FragileMonsters => (
                zh ? "纸糊怪物" : "Paper Monsters",
                zh ? $"本关怪物血量减少 {Mathf.RoundToInt((1f - Plugin.FragileMonstersHpMultiplier.Value) * 100f)}%！" : $"Monsters spawn with {Mathf.RoundToInt((1f - Plugin.FragileMonstersHpMultiplier.Value) * 100f)}% less HP!",
                orange),
            _ => ("", "", Color.white)
        };
    }

    public static bool CanToggleHud()
    {
        try
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return false;
            if (ChatManager.instance != null && ChatActiveField(ChatManager.instance)) return false;
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static (string Name, string Desc, Color Accent) GetEventMeta(LevelEventType evt, bool zh)
    {
        Color gold = new Color(1.0f, 0.80f, 0.22f);
        Color cyan = new Color(0.28f, 0.86f, 0.96f);
        Color crimson = new Color(0.96f, 0.34f, 0.36f);
        Color green = new Color(0.26f, 0.90f, 0.52f);
        Color purple = new Color(0.76f, 0.48f, 1.0f);

        return evt switch
        {
            LevelEventType.GoldRush => (
                zh ? "发薪狂潮" : "Payday Frenzy",
                zh ? $"本关所有贵重品价值 {Plugin.GoldRushMultiplier.Value:0.##}x！" : $"All valuables are worth {Plugin.GoldRushMultiplier.Value:0.##}x!",
                gold),
            LevelEventType.IroncladLoot => (
                zh ? "防摔神货" : "Unbreakable Cargo",
                zh ? "本关贵重品免疫碰撞损坏！" : "Valuables take 0 impact damage!",
                cyan),
            LevelEventType.BountyHunt => (
                zh ? "赏金猎手" : "Headhunter",
                zh ? $"击杀怪物直接获得现金赏金 (${Plugin.BountySmallK.Value}K/${Plugin.BountyMediumK.Value}K/${Plugin.BountyHeavyK.Value}K)！" : $"Monster kills pay cash (${Plugin.BountySmallK.Value}K/${Plugin.BountyMediumK.Value}K/${Plugin.BountyHeavyK.Value}K)!",
                gold),
            LevelEventType.OverchargedGear => (
                zh ? "超级省电" : "Turbo Battery",
                zh ? $"本关所有装备耗电减少 {Mathf.RoundToInt(Plugin.OverchargedDrainReduction.Value * 100f)}%！" : $"All weapons & gear drain {Mathf.RoundToInt(Plugin.OverchargedDrainReduction.Value * 100f)}% less battery!",
                cyan),
            LevelEventType.Bloodlust => (
                zh ? "吸血狂潮" : "Vampire Mode",
                zh ? $"击杀任意怪物立即恢复 +{Plugin.BloodlustHealHP.Value} HP！" : $"Every monster kill heals +{Plugin.BloodlustHealHP.Value} HP!",
                crimson),
            LevelEventType.HighStakes => (
                zh ? "豪赌时刻" : "Double or Nothing",
                zh ? $"贵重品价值 {Plugin.HighStakesValueMultiplier.Value:0.##}x，但碰撞掉价 {Plugin.HighStakesDamageMultiplier.Value:0.##}x！" : $"Valuables worth {Plugin.HighStakesValueMultiplier.Value:0.##}x, but take {Plugin.HighStakesDamageMultiplier.Value:0.##}x impact damage!",
                crimson),
            LevelEventType.TitanBounty => (
                zh ? "巨兽通缉" : "Boss Bounties",
                zh ? $"怪物血量 {Plugin.TitanHpMultiplier.Value:0.##}x，但击杀赏金翻倍 (2x)！" : $"Monsters have {Plugin.TitanHpMultiplier.Value:0.##}x HP, but pay 2x Headhunter cash!",
                purple),
            LevelEventType.Featherweight => (
                zh ? "轻如鸿毛" : "Feather Cargo",
                zh ? $"本关所有贵重品重量减半 ({Mathf.RoundToInt((1f - Plugin.FeatherweightMassMultiplier.Value) * 100f)}% 更轻)！" : $"All valuables are {Mathf.RoundToInt((1f - Plugin.FeatherweightMassMultiplier.Value) * 100f)}% lighter to carry!",
                green),
            LevelEventType.JackpotValuable => (
                zh ? "天降头奖" : "Mega Jackpot",
                zh ? $"地图上随机一件贵重品价值暴涨至 {Plugin.JackpotMultiplier.Value:0.##}x！" : $"One random valuable on this map is worth {Plugin.JackpotMultiplier.Value:0.##}x!",
                gold),
            LevelEventType.CleanRunBonus => (
                zh ? "完美零伤" : "Flawless Bonus",
                zh ? $"全队 0 死亡通关将在商店获得 +${Plugin.CleanRunBonusK.Value}K 奖金！" : $"Finish with 0 deaths for a +${Plugin.CleanRunBonusK.Value}K bonus in the shop!",
                green),
            LevelEventType.StunFestival => (
                zh ? "眩晕拉满" : "Stun Lock",
                zh ? $"本关怪物眩晕时间延长 {Plugin.StunFestivalMultiplier.Value:0.##}x！" : $"All monster stuns last {Plugin.StunFestivalMultiplier.Value:0.##}x longer!",
                purple),
            LevelEventType.KnockbackChaos => (
                zh ? "起飞击退" : "Yeet Force",
                zh ? $"本关武器击退力度提升至 {Plugin.KnockbackChaosMultiplier.Value:0.##}x！" : $"Weapons launch monsters with {Plugin.KnockbackChaosMultiplier.Value:0.##}x knockback!",
                purple),
            _ => ("", "", Color.white)
        };
    }

    public static void SpeakAsPlayer(PlayerAvatar? player, string message)
    {
        if (!Plugin.AnnounceInChat.Value || string.IsNullOrWhiteSpace(message)) return;
        if (player == null)
        {
            BroadcastChat(message);
            return;
        }

        try
        {
            string locale = Plugin.Language.Value == EventLanguage.Chinese ? "zh-CN" : "en-US";
            if (SemiFunc.IsMultiplayer() && player.photonView != null)
            {
                player.photonView.RPC("ChatMessageSendRPC", RpcTarget.All, message, false, locale);
            }
            else
            {
                player.ChatMessageSend(message, locale);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"SpeakAsPlayer failed, falling back to host chat: {ex.Message}");
            BroadcastChat(message);
        }
    }

    private static void ClearTruckMessageQueue()
    {
        PendingTruckMessages.Clear();
        _truckQueueAge = 0f;
        _truckIdleSince = 0f;
        _truckSendCooldown = 0f;
    }

    public static void PostToTruckScreen(string message)
    {
        if (!Plugin.AnnounceOnTruckScreen.Value || string.IsNullOrWhiteSpace(message)) return;
        if (PendingTruckMessages.Count == 0)
        {
            _truckQueueAge = 0f;
            _truckIdleSince = 0f;
        }
        PendingTruckMessages.Enqueue(message);
    }

    private static void TickTruckScreenQueue(float dt)
    {
        if (PendingTruckMessages.Count == 0)
        {
            _truckQueueAge = 0f;
            _truckIdleSince = 0f;
            return;
        }

        if (!Plugin.AnnounceOnTruckScreen.Value)
        {
            ClearTruckMessageQueue();
            return;
        }

        if (_truckSendCooldown > 0f)
        {
            _truckSendCooldown -= dt;
            return;
        }

        var tst = TruckScreenText.instance;
        if (tst == null) return;

        bool inMainState = GameDirector.instance != null
            && GameDirector.instance.currentState == GameDirector.gameState.Main;
        if (!inMainState) return;

        bool started;
        bool isTyping;
        try
        {
            started = TruckStartedField(tst);
            isTyping = TruckIsTypingField(tst);
        }
        catch
        {
            return;
        }

        _truckQueueAge += dt;

        // TruckScreenText.MessageSendCustomRPC immediately returns while isTyping == true!
        if (!started || isTyping)
        {
            _truckIdleSince = 0f;
            return;
        }

        bool pageFinished = true;
        try
        {
            int pageIdx = TruckCurrentPageField(tst);
            int lineIdx = TruckCurrentLineField(tst);
            if (tst.pages != null && pageIdx >= 0 && pageIdx < tst.pages.Count)
            {
                var page = tst.pages[pageIdx];
                if (page != null && page.textLines != null)
                {
                    if (lineIdx < page.textLines.Count)
                        pageFinished = false;
                    else if (page.goToNextPageAutomatically && pageIdx + 1 < tst.pages.Count)
                        pageFinished = false;
                }
            }
        }
        catch
        {
            pageFinished = true;
        }

        _truckIdleSince += dt;

        bool ready = (pageFinished && _truckIdleSince >= 0.35f) || _truckQueueAge >= 15.0f;
        if (!ready) return;

        string nextMsg = PendingTruckMessages.Dequeue();
        _truckQueueAge = 0f;
        _truckIdleSince = 0f;
        _truckSendCooldown = 0.5f;

        try
        {
            tst.MessageSendCustom("", nextMsg, 0);
            Plugin.Log.LogInfo($"[TruckScreen] Posted Taxman announcement ({PendingTruckMessages.Count} remaining).");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Truck screen post failed: {ex.Message}");
        }
    }

    public static void BroadcastChat(string message)
    {
        try
        {
            if (PlayerAvatar.instance != null && !string.IsNullOrWhiteSpace(message))
            {
                PlayerAvatar.instance.ChatMessageSend(message, "");
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Event chat broadcast failed: {ex.Message}");
        }
    }
}
