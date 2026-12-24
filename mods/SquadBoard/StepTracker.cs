using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace SquadBoard;

public enum BadgeType
{
    StepKing,
    Mvp,
    Sprinter,
    HideMaster,
    FieldMedic,
    LootKing,
    Wingman,
    Immortal,
    HardCarry
}

public enum ShameBadgeType
{
    CardioFraud,
    ProSpectator,
    Pacifist,
    Butterfingers,
    PunchingBag
}

internal class PlayerStepStats
{
    public string SteamId = "";
    public string PlayerName = "Player";
    public float DistanceMeters;
    public float RunSeconds;
    public float HideSeconds;
    public float DeadSeconds;
    public int Kills;
    public int Deaths;
    public int Assists;
    public int TimesRevived;
    public int TeammatesRevived;
    public int TeammateHpHealed;
    public int LootDelivered;
    public int MoneyBroken;
    public int DamageTaken;
    public Vector3 LastPos;
    public bool HasLastPos;
    public bool WasDead;

    public int Steps => Mathf.RoundToInt(DistanceMeters * Plugin.StepsPerMeter.Value);
    public int MedicScore => TeammatesRevived * 50 + TeammateHpHealed;
}

public class PlayerBadgeHistory
{
    public string PlayerName { get; set; } = "Player";
    public int TotalBadges { get; set; }
    public Dictionary<string, int> Counts { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public void AddBadge(BadgeType badge)
    {
        string key = badge.ToString();
        TotalBadges++;
        Counts[key] = Counts.TryGetValue(key, out int cur) ? cur + 1 : 1;
    }
}

public class YearlyPlayerRecord
{
    public string PlayerName { get; set; } = "Player";
    public int LevelsPlayed { get; set; }
    public long TotalSteps { get; set; }
    public int BestSingleLevelSteps { get; set; }
    public double TotalRunSeconds { get; set; }
    public double TotalHideSeconds { get; set; }
    public double TotalDeadSeconds { get; set; }
    public int TotalKills { get; set; }
    public int TotalDeaths { get; set; }
    public int TotalAssists { get; set; }
    public int TotalTimesRevived { get; set; }
    public int TotalTeammatesRevived { get; set; }
    public int TotalTeammateHpHealed { get; set; }
    public long TotalLootDelivered { get; set; }
    public long TotalMoneyBroken { get; set; }
    public int TotalDamageTaken { get; set; }
    public int BestMvpStreak { get; set; }
    public int TotalBadges { get; set; }
    public Dictionary<string, int> BadgeCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> ShameBadgeCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

internal class EnemyDamageContributors
{
    public string LastAttackerKey = "";
    public readonly HashSet<string> AttackerKeys = new(StringComparer.OrdinalIgnoreCase);
}

internal static class StepTracker
{
    private static readonly Dictionary<string, PlayerStepStats> StatsByPlayer = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, PlayerBadgeHistory> RunBadgesByPlayer = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<int, EnemyDamageContributors> EnemyHitsById = new();
    private static readonly HashSet<int> CreditedExtractedValuableIds = new();

    private static readonly AccessTools.FieldRef<ValuableObject, float> ValuableDollarCurrentField =
        AccessTools.FieldRefAccess<ValuableObject, float>("dollarValueCurrent");
    private static readonly AccessTools.FieldRef<ValuableObject, PhysGrabObject> ValuablePhysGrabField =
        AccessTools.FieldRefAccess<ValuableObject, PhysGrabObject>("physGrabObject");
    private static readonly AccessTools.FieldRef<ValuableObject, Dictionary<PhysGrabber, float>> ValuableGrabbedTimeField =
        AccessTools.FieldRefAccess<ValuableObject, Dictionary<PhysGrabber, float>>("playerGrabbedTime");
    private static readonly AccessTools.FieldRef<PhysGrabObject, PlayerAvatar> PhysGrabLastPlayerField =
        AccessTools.FieldRefAccess<PhysGrabObject, PlayerAvatar>("lastPlayerGrabbing");

    private static readonly AccessTools.FieldRef<PlayerAvatar, string> PlayerNameField =
        AccessTools.FieldRefAccess<PlayerAvatar, string>("playerName");
    private static readonly AccessTools.FieldRef<PlayerAvatar, string> SteamIdField =
        AccessTools.FieldRefAccess<PlayerAvatar, string>("steamID");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> IsDisabledField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isDisabled");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> DeadSetField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("deadSet");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> IsCrouchingField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isCrouching");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> IsCrawlingField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isCrawling");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> IsSprintingField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isSprinting");
    private static readonly AccessTools.FieldRef<ChatManager, bool> ChatActiveField =
        AccessTools.FieldRefAccess<ChatManager, bool>("chatActive");
    private static readonly AccessTools.FieldRef<MenuManager, MenuPage> CurrentMenuPageField =
        AccessTools.FieldRefAccess<MenuManager, MenuPage>("currentMenuPage");

    private static bool _wasInLevel;
    private static bool _pendingShopReport;
    private static float _shopReportDelayTimer;
    private static readonly Queue<string> PendingChatLines = new();
    private static float _chatSendCooldown;

    // Rivalry / consecutive MVP or HARD CARRY streak state (reset on return to lobby)
    public static string CurrentStreakHolderName { get; private set; } = "";
    public static int CurrentStreakCount { get; private set; }
    public static bool CurrentStreakIsHardCarry { get; private set; }
    private static string _streakHolderKey = "";
    private static string _pendingRivalryLine = "";

    internal static string HistoryFolder => Path.Combine(Paths.ConfigPath, "SquadBoard_History");
    private static string LegacyHistoryFolder => Path.Combine(Paths.ConfigPath, "StepBoard_History");
    internal static string DocumentsRecapFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "REPO_SquadBoard");

    public static void Tick(float dt)
    {
        if (dt <= 0f || dt > 0.5f) return;

        bool isHost;
        try { isHost = SemiFunc.IsMasterClientOrSingleplayer(); }
        catch { return; }

        if (!isHost)
        {
            ClearAll();
            return;
        }

        if (PendingChatLines.Count > 0)
        {
            _chatSendCooldown -= dt;
            if (_chatSendCooldown <= 0f)
            {
                string line = PendingChatLines.Dequeue();
                SendChatImmediate(line);
                _chatSendCooldown = 1.6f;
            }
        }

        bool inLevel;
        bool inShop;
        bool inLobbyMenu;
        try
        {
            inLevel = SemiFunc.RunIsLevel();
            inShop = SemiFunc.RunIsShop();
            inLobbyMenu = SemiFunc.RunIsLobbyMenu() || SemiFunc.RunIsLobby();
        }
        catch { return; }

        if (inLevel && !_wasInLevel)
        {
            _wasInLevel = true;
            _pendingShopReport = false;
            EnemyHitsById.Clear();
            CreditedExtractedValuableIds.Clear();
            if (Plugin.ResetEachLevel.Value)
            {
                StatsByPlayer.Clear();
            }
            else
            {
                foreach (var s in StatsByPlayer.Values)
                {
                    s.HasLastPos = false;
                    s.WasDead = false;
                }
            }
        }
        else if (!inLevel && _wasInLevel)
        {
            _wasInLevel = false;
            if (inShop && StatsByPlayer.Count > 0)
            {
                RecordLevelBadgesAndYearlyHistory();
                if (Plugin.AutoReportInShop.Value)
                {
                    _pendingShopReport = true;
                    _shopReportDelayTimer = 3.5f;
                }
            }
        }

        if (inLobbyMenu && (StatsByPlayer.Count > 0 || RunBadgesByPlayer.Count > 0 || CurrentStreakCount > 0))
        {
            StatsByPlayer.Clear();
            RunBadgesByPlayer.Clear();
            ResetStreakState();
            _pendingShopReport = false;
        }

        if (_pendingShopReport)
        {
            if (!inShop)
            {
                _pendingShopReport = false;
            }
            else
            {
                _shopReportDelayTimer -= dt;
                if (_shopReportDelayTimer <= 0f)
                {
                    _pendingShopReport = false;
                    BroadcastLeaderboard();
                }
            }
        }

        if (!inLevel) return;
        SamplePlayers(dt);
    }

    private static void SamplePlayers(float dt)
    {
        if (GameDirector.instance == null || GameDirector.instance.PlayerList == null)
            return;

        foreach (var player in GameDirector.instance.PlayerList)
        {
            if (player == null) continue;
            var stats = GetOrCreateStats(player);

            bool isDead = false;
            try { isDead = IsDisabledField(player) || DeadSetField(player); }
            catch { }

            if (isDead)
            {
                if (!stats.WasDead)
                {
                    stats.Deaths++;
                    stats.WasDead = true;
                }
                stats.DeadSeconds += dt;
                stats.HasLastPos = false;
                continue;
            }

            stats.WasDead = false;

            Vector3 pos = player.transform.position;
            float horizDist = 0f;
            if (stats.HasLastPos)
            {
                float dx = pos.x - stats.LastPos.x;
                float dz = pos.z - stats.LastPos.z;
                horizDist = Mathf.Sqrt(dx * dx + dz * dz);

                if (horizDist > 0.005f && horizDist < 4.0f)
                    stats.DistanceMeters += horizDist;
                else
                    horizDist = 0f;
            }

            stats.LastPos = pos;
            stats.HasLastPos = true;

            bool crouching = false;
            bool sprinting = false;
            try
            {
                crouching = IsCrouchingField(player) || IsCrawlingField(player);
                sprinting = IsSprintingField(player);
            }
            catch { }

            float speed = horizDist / dt;
            if (crouching)
                stats.HideSeconds += dt;
            else if (sprinting || speed >= Plugin.SprintSpeedThreshold.Value)
                stats.RunSeconds += dt;
        }
    }

    public static void RecordEnemyHit(Enemy enemy, PlayerAvatar attacker)
    {
        if (enemy == null || attacker == null) return;

        var stats = GetOrCreateStats(attacker);
        int enemyId = enemy.GetInstanceID();
        if (!EnemyHitsById.TryGetValue(enemyId, out var rec))
        {
            rec = new EnemyDamageContributors();
            EnemyHitsById[enemyId] = rec;
        }

        rec.LastAttackerKey = stats.SteamId;
        rec.AttackerKeys.Add(stats.SteamId);
    }

    public static void RecordEnemyKill(Enemy enemy)
    {
        if (enemy == null) return;
        int enemyId = enemy.GetInstanceID();
        if (!EnemyHitsById.TryGetValue(enemyId, out var rec))
            return;

        EnemyHitsById.Remove(enemyId);
        if (string.IsNullOrEmpty(rec.LastAttackerKey))
            return;

        if (StatsByPlayer.TryGetValue(rec.LastAttackerKey, out var killerStats))
            killerStats.Kills++;

        foreach (string key in rec.AttackerKeys)
        {
            if (string.Equals(key, rec.LastAttackerKey, StringComparison.OrdinalIgnoreCase))
                continue;

            if (StatsByPlayer.TryGetValue(key, out var assistStats))
                assistStats.Assists++;
        }
    }

    public static void RecordPlayerRevive(PlayerAvatar revivedPlayer, PlayerAvatar? savior, bool revivedByTruck)
    {
        if (revivedPlayer == null) return;

        var revivedStats = GetOrCreateStats(revivedPlayer);
        revivedStats.TimesRevived++;

        if (!revivedByTruck && savior != null && savior != revivedPlayer)
        {
            var saviorStats = GetOrCreateStats(savior);
            if (!string.Equals(saviorStats.SteamId, revivedStats.SteamId, StringComparison.OrdinalIgnoreCase))
            {
                saviorStats.TeammatesRevived++;
                Plugin.Log.LogInfo($"[SquadBoard] {saviorStats.PlayerName} revived teammate {revivedStats.PlayerName}!");
            }
        }
    }

    public static void RecordTeammateHeal(PlayerAvatar healer, int hpAmount)
    {
        if (healer == null || hpAmount <= 0) return;
        var stats = GetOrCreateStats(healer);
        stats.TeammateHpHealed += hpAmount;
    }

    public static void RecordDamageTaken(PlayerAvatar victim, int hpLost)
    {
        if (victim == null || hpLost <= 0) return;
        var stats = GetOrCreateStats(victim);
        stats.DamageTaken += hpLost;
    }

    public static void RecordLootBroken(PlayerAvatar breaker, int dollarsLost)
    {
        if (breaker == null || dollarsLost <= 0) return;
        var stats = GetOrCreateStats(breaker);
        stats.MoneyBroken += dollarsLost;
    }

    public static void CreditExtractedHaulList()
    {
        try
        {
            if (RoundDirector.instance == null || RoundDirector.instance.dollarHaulList == null) return;

            foreach (var go in RoundDirector.instance.dollarHaulList)
            {
                if (go == null) continue;
                var val = go.GetComponent<ValuableObject>();
                if (val == null) continue;

                int vid = val.GetInstanceID();
                if (!CreditedExtractedValuableIds.Add(vid)) continue;

                float dollars = ValuableDollarCurrentField(val);
                if (dollars < 1f) continue;

                bool creditedByTime = false;
                var grabTimes = ValuableGrabbedTimeField(val);
                if (grabTimes != null && grabTimes.Count > 0)
                {
                    float totalTime = 0f;
                    var validHolders = new List<(PlayerAvatar Avatar, float Time)>();
                    foreach (var kv in grabTimes)
                    {
                        if (kv.Key != null && kv.Key.playerAvatar != null && kv.Value > 0.05f)
                        {
                            validHolders.Add((kv.Key.playerAvatar, kv.Value));
                            totalTime += kv.Value;
                        }
                    }

                    if (totalTime > 0.05f && validHolders.Count > 0)
                    {
                        creditedByTime = true;
                        foreach (var (avatar, holdTime) in validHolders)
                        {
                            int share = Mathf.RoundToInt(dollars * (holdTime / totalTime));
                            if (share > 0)
                                GetOrCreateStats(avatar).LootDelivered += share;
                        }
                    }
                }

                if (!creditedByTime)
                {
                    var pgo = ValuablePhysGrabField(val) ?? go.GetComponent<PhysGrabObject>();
                    var lastGrabber = pgo != null ? PhysGrabLastPlayerField(pgo) : null;
                    if (lastGrabber != null)
                        GetOrCreateStats(lastGrabber).LootDelivered += Mathf.RoundToInt(dollars);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Failed to credit extracted haul list: {ex.Message}");
        }
    }

    private static PlayerStepStats GetOrCreateStats(PlayerAvatar player)
    {
        string steamId = "";
        string name = "Player";
        try
        {
            steamId = SteamIdField(player) ?? "";
            name = PlayerNameField(player) ?? "Player";
        }
        catch { }

        string key = !string.IsNullOrWhiteSpace(steamId) ? steamId : player.GetInstanceID().ToString();
        if (!StatsByPlayer.TryGetValue(key, out var stats))
        {
            stats = new PlayerStepStats { SteamId = key, PlayerName = name };
            StatsByPlayer[key] = stats;
        }
        else if (!string.IsNullOrWhiteSpace(name))
        {
            stats.PlayerName = name;
        }

        return stats;
    }

    private static Dictionary<string, List<BadgeType>> ComputeCurrentBadges()
    {
        var map = new Dictionary<string, List<BadgeType>>(StringComparer.OrdinalIgnoreCase);
        if (StatsByPlayer.Count == 0) return map;

        var list = StatsByPlayer.Values.ToList();
        foreach (var p in list)
            map[p.SteamId] = new List<BadgeType>();

        var topSteps = list.OrderByDescending(p => p.Steps).FirstOrDefault();
        var topKills = list.OrderByDescending(p => p.Kills).FirstOrDefault();
        var topRun = list.OrderByDescending(p => p.RunSeconds).FirstOrDefault();
        var topHide = list.OrderByDescending(p => p.HideSeconds).FirstOrDefault();
        var topMedic = list.OrderByDescending(p => p.MedicScore).FirstOrDefault();
        var topLoot = list.OrderByDescending(p => p.LootDelivered).FirstOrDefault();
        var topAssists = list.OrderByDescending(p => p.Assists).FirstOrDefault();

        if (topSteps != null && topSteps.Steps > 0) map[topSteps.SteamId].Add(BadgeType.StepKing);
        if (topKills != null && topKills.Kills > 0) map[topKills.SteamId].Add(BadgeType.Mvp);
        if (topRun != null && topRun.RunSeconds >= 10f) map[topRun.SteamId].Add(BadgeType.Sprinter);
        if (topHide != null && topHide.HideSeconds >= 10f) map[topHide.SteamId].Add(BadgeType.HideMaster);
        if (topMedic != null && (topMedic.TeammatesRevived >= 1 || topMedic.TeammateHpHealed >= 20))
            map[topMedic.SteamId].Add(BadgeType.FieldMedic);
        if (topLoot != null && topLoot.LootDelivered >= 500)
            map[topLoot.SteamId].Add(BadgeType.LootKing);
        if (topAssists != null && topAssists.Assists >= 2)
            map[topAssists.SteamId].Add(BadgeType.Wingman);

        // Immortal: survived with 0 deaths in co-op when at least one teammate died
        if (list.Count >= 2 && list.Any(p => p.Deaths > 0))
        {
            foreach (var survivor in list.Where(p => p.Deaths == 0))
                map[survivor.SteamId].Add(BadgeType.Immortal);
        }

        // If a player swept 3+ categories in one level, they also earn HARD CARRY!
        foreach (var kv in map)
        {
            if (kv.Value.Count >= 3)
            {
                kv.Value.Add(BadgeType.HardCarry);
            }
        }

        return map;
    }

    private static string FormatBadgeDisplay(List<BadgeType> badges, bool zh)
    {
        if (!Plugin.ShowFunTitles.Value || badges.Count == 0) return "";

        // Sweep (3+ categories -> HARD CARRY badge)
        if (badges.Contains(BadgeType.HardCarry))
        {
            return zh ? "[绝世大腿]" : "[HARD CARRY]";
        }

        // 1 or 2 badges -> show all stacked!
        return string.Join(" ", badges.Select(b => $"[{GetBadgeLabel(b, zh)}]"));
    }

    private static Dictionary<string, List<ShameBadgeType>> ComputeShameBadges()
    {
        var map = new Dictionary<string, List<ShameBadgeType>>(StringComparer.OrdinalIgnoreCase);
        if (!Plugin.ShowShameBadges.Value || StatsByPlayer.Count < 2) return map;

        var list = StatsByPlayer.Values.ToList();
        foreach (var p in list)
            map[p.SteamId] = new List<ShameBadgeType>();

        // 1) Cardio Fraud: fewest steps (< 50% of top steps, when top >= 100 steps)
        int topSteps = list.Max(p => p.Steps);
        if (topSteps >= 100)
        {
            int minSteps = list.Min(p => p.Steps);
            if (minSteps < topSteps * 0.5f)
            {
                foreach (var p in list.Where(x => x.Steps == minSteps))
                    map[p.SteamId].Add(ShameBadgeType.CardioFraud);
            }
        }

        // 2) Pro Spectator: longest time spent dead (>= 20s)
        float maxDead = list.Max(p => p.DeadSeconds);
        if (maxDead >= 20f)
        {
            var topSpectator = list.OrderByDescending(p => p.DeadSeconds).First();
            map[topSpectator.SteamId].Add(ShameBadgeType.ProSpectator);
        }

        // 3) Pacifist: 0 kills & 0 assists in a level where teammates killed monsters
        bool anyKills = list.Any(p => p.Kills > 0);
        if (anyKills)
        {
            foreach (var p in list.Where(x => x.Kills == 0 && x.Assists == 0))
                map[p.SteamId].Add(ShameBadgeType.Pacifist);
        }

        // 4) Butterfingers (败家之手): EVERY player who broke >= $4,200 of valuables (no player limit!)
        foreach (var p in list.Where(x => x.MoneyBroken >= 4200))
            map[p.SteamId].Add(ShameBadgeType.Butterfingers);

        // 5) Punching Bag (人形沙包): most HP damage taken (>= 80 HP)
        int maxDamage = list.Max(p => p.DamageTaken);
        if (maxDamage >= 80)
        {
            var topVictim = list.OrderByDescending(p => p.DamageTaken).First();
            map[topVictim.SteamId].Add(ShameBadgeType.PunchingBag);
        }

        return map;
    }

    private static string FormatShameDisplay(PlayerStepStats stats, List<ShameBadgeType> shames, bool zh)
    {
        if (!Plugin.ShowShameBadges.Value || shames.Count == 0) return "";
        return string.Join(" ", shames.Select(s =>
        {
            string lbl = GetShameBadgeLabel(s, zh);
            if (s == ShameBadgeType.Butterfingers && stats.MoneyBroken > 0)
                return $"({lbl} -${stats.MoneyBroken:N0})";
            return $"({lbl})";
        }));
    }

    public static string GetShameBadgeLabel(ShameBadgeType shame, bool zh)
    {
        return shame switch
        {
            ShameBadgeType.CardioFraud => zh ? "躺平冠军" : "Cardio Fraud",
            ShameBadgeType.ProSpectator => zh ? "专业观战" : "Pro Spectator",
            ShameBadgeType.Pacifist => zh ? "和平大使" : "Pacifist",
            ShameBadgeType.Butterfingers => zh ? "败家之手" : "Butterfingers",
            ShameBadgeType.PunchingBag => zh ? "人形沙包" : "Punching Bag",
            _ => shame.ToString()
        };
    }

    public static string GetBadgeLabel(BadgeType badge, bool zh)
    {
        return badge switch
        {
            BadgeType.StepKing => zh ? "步数冠军" : "Step King",
            BadgeType.Mvp => zh ? "杀神" : "MVP",
            BadgeType.Sprinter => zh ? "飞毛腿" : "Sprinter",
            BadgeType.HideMaster => zh ? "伏地魔" : "Hide Master",
            BadgeType.FieldMedic => zh ? "医者仁心" : "Field Medic",
            BadgeType.LootKing => zh ? "搬砖劳模" : "Loot King",
            BadgeType.Wingman => zh ? "最佳拍档" : "Wingman",
            BadgeType.Immortal => zh ? "不死之身" : "Immortal",
            BadgeType.HardCarry => zh ? "绝世大腿" : "HARD CARRY",
            _ => badge.ToString()
        };
    }

    internal static string GetBadgeLabelFromKey(string key, bool zh)
    {
        return Enum.TryParse<BadgeType>(key, true, out var b) ? GetBadgeLabel(b, zh) : key;
    }

    internal static string GetShameLabelFromKey(string key, bool zh)
    {
        return Enum.TryParse<ShameBadgeType>(key, true, out var s) ? GetShameBadgeLabel(s, zh) : key;
    }

    private static void UpdateRivalryStreak(Dictionary<string, List<BadgeType>> levelBadges)
    {
        _pendingRivalryLine = "";
        if (!Plugin.ShowRivalryStreaks.Value || StatsByPlayer.Count == 0) return;

        // Pick crown winner: HardCarry first, otherwise MVP
        PlayerStepStats? winner = null;
        bool isHardCarry = false;

        foreach (var p in StatsByPlayer.Values)
        {
            if (levelBadges.TryGetValue(p.SteamId, out var b) && b.Contains(BadgeType.HardCarry))
            {
                winner = p;
                isHardCarry = true;
                break;
            }
        }

        if (winner == null)
        {
            foreach (var p in StatsByPlayer.Values)
            {
                if (levelBadges.TryGetValue(p.SteamId, out var b) && b.Contains(BadgeType.Mvp))
                {
                    winner = p;
                    break;
                }
            }
        }

        if (winner == null) return;

        bool zh = Plugin.Language.Value == ReportLanguage.Chinese;
        if (string.Equals(_streakHolderKey, winner.SteamId, StringComparison.OrdinalIgnoreCase))
        {
            CurrentStreakCount++;
            CurrentStreakHolderName = winner.PlayerName;
            CurrentStreakIsHardCarry = isHardCarry;

            if (CurrentStreakCount >= 2)
            {
                string crown = isHardCarry ? (zh ? "绝世大腿" : "HARD CARRY") : (zh ? "杀神" : "MVP");
                _pendingRivalryLine = zh
                    ? $"[战绩榜] {winner.PlayerName} 已连续 {CurrentStreakCount} 关蝉联 {crown}！"
                    : $"[SquadBoard] {winner.PlayerName} is on a {CurrentStreakCount}-level {crown} streak!";
            }
        }
        else
        {
            if (CurrentStreakCount >= 2 && !string.IsNullOrEmpty(CurrentStreakHolderName))
            {
                _pendingRivalryLine = zh
                    ? $"[战绩榜] {winner.PlayerName} 终结了 {CurrentStreakHolderName} 的 {CurrentStreakCount} 连胜！"
                    : $"[SquadBoard] {winner.PlayerName} ENDED {CurrentStreakHolderName}'s {CurrentStreakCount}-level streak!";
            }

            _streakHolderKey = winner.SteamId;
            CurrentStreakHolderName = winner.PlayerName;
            CurrentStreakCount = 1;
            CurrentStreakIsHardCarry = isHardCarry;
        }
    }

    private static void RecordLevelBadgesAndYearlyHistory()
    {
        var levelBadges = ComputeCurrentBadges();
        var levelShames = ComputeShameBadges();
        UpdateRivalryStreak(levelBadges);

        // Update run-wide badge recap (skill badges only — shame badges never count toward ★ totals!)
        foreach (var p in StatsByPlayer.Values)
        {
            if (!RunBadgesByPlayer.TryGetValue(p.SteamId, out var hist))
            {
                hist = new PlayerBadgeHistory { PlayerName = p.PlayerName };
                RunBadgesByPlayer[p.SteamId] = hist;
            }
            else
            {
                hist.PlayerName = p.PlayerName;
            }

            if (levelBadges.TryGetValue(p.SteamId, out var earned))
            {
                foreach (var b in earned)
                    hist.AddBadge(b);
            }
        }

        if (!Plugin.SaveYearlyHistory.Value) return;

        // Append to yearly JSON file and regenerate Wrapped HTML Recap
        try
        {
            Directory.CreateDirectory(HistoryFolder);
            int year = DateTime.Now.Year;
            string path = Path.Combine(HistoryFolder, $"yearly_{year}.json");
            string loadPath = File.Exists(path) ? path : Path.Combine(LegacyHistoryFolder, $"yearly_{year}.json");
            var yearly = LoadYearlyDictionary(loadPath);

            foreach (var p in StatsByPlayer.Values)
            {
                if (!yearly.TryGetValue(p.SteamId, out var rec))
                {
                    rec = new YearlyPlayerRecord { PlayerName = p.PlayerName };
                    yearly[p.SteamId] = rec;
                }
                else
                {
                    rec.PlayerName = p.PlayerName;
                    rec.BadgeCounts ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    rec.ShameBadgeCounts ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                }

                rec.LevelsPlayed++;
                rec.TotalSteps += p.Steps;
                if (p.Steps > rec.BestSingleLevelSteps)
                    rec.BestSingleLevelSteps = p.Steps;
                rec.TotalRunSeconds += p.RunSeconds;
                rec.TotalHideSeconds += p.HideSeconds;
                rec.TotalDeadSeconds += p.DeadSeconds;
                rec.TotalKills += p.Kills;
                rec.TotalDeaths += p.Deaths;
                rec.TotalAssists += p.Assists;
                rec.TotalTimesRevived += p.TimesRevived;
                rec.TotalTeammatesRevived += p.TeammatesRevived;
                rec.TotalTeammateHpHealed += p.TeammateHpHealed;
                rec.TotalLootDelivered += p.LootDelivered;
                rec.TotalMoneyBroken += p.MoneyBroken;
                rec.TotalDamageTaken += p.DamageTaken;

                if (string.Equals(_streakHolderKey, p.SteamId, StringComparison.OrdinalIgnoreCase)
                    && CurrentStreakCount > rec.BestMvpStreak)
                {
                    rec.BestMvpStreak = CurrentStreakCount;
                }

                if (levelBadges.TryGetValue(p.SteamId, out var earned))
                {
                    foreach (var b in earned)
                    {
                        string bk = b.ToString();
                        rec.TotalBadges++;
                        rec.BadgeCounts[bk] = rec.BadgeCounts.TryGetValue(bk, out int cur) ? cur + 1 : 1;
                    }
                }

                if (levelShames.TryGetValue(p.SteamId, out var shames))
                {
                    foreach (var s in shames)
                    {
                        string sk = s.ToString();
                        rec.ShameBadgeCounts[sk] = rec.ShameBadgeCounts.TryGetValue(sk, out int cur) ? cur + 1 : 1;
                    }
                }
            }

            File.WriteAllText(path, JsonConvert.SerializeObject(yearly, Formatting.Indented));

            if (Plugin.GenerateYearlyRecapHtml.Value)
            {
                bool zh = Plugin.Language.Value == ReportLanguage.Chinese;
                string html = YearlyRecapHtml.Generate(year, yearly, zh);
                string htmlPath = Path.Combine(HistoryFolder, $"Recap_{year}.html");
                File.WriteAllText(htmlPath, html);

                if (Plugin.MirrorRecapToDocuments.Value)
                {
                    try
                    {
                        Directory.CreateDirectory(DocumentsRecapFolder);
                        string docPath = Path.Combine(DocumentsRecapFolder, $"Recap_{year}.html");
                        File.WriteAllText(docPath, html);
                    }
                    catch (Exception docEx)
                    {
                        Plugin.Log.LogWarning($"Could not mirror Yearly Recap to Documents: {docEx.Message}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Failed to save yearly SquadBoard history: {ex.Message}");
        }
    }

    private static Dictionary<string, YearlyPlayerRecord> LoadYearlyDictionary(string path)
    {
        var yearly = new Dictionary<string, YearlyPlayerRecord>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path)) return yearly;

        var loaded = JsonConvert.DeserializeObject<Dictionary<string, YearlyPlayerRecord>>(File.ReadAllText(path));
        if (loaded != null)
        {
            foreach (var kv in loaded)
            {
                kv.Value.BadgeCounts ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                kv.Value.ShameBadgeCounts ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                yearly[kv.Key] = kv.Value;
            }
        }
        return yearly;
    }

    public static bool CanTriggerHotkeyReport()
    {
        try
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return false;
            if (PlayerAvatar.instance == null) return false;
            if (ChatManager.instance != null && ChatActiveField(ChatManager.instance)) return false;
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static void BroadcastLeaderboard()
    {
        bool zh = Plugin.Language.Value == ReportLanguage.Chinese;

        if (StatsByPlayer.Count == 0)
        {
            EnqueueChat(zh ? "[战绩榜] 本局暂无战绩数据。" : "[SquadBoard] No squad stats recorded yet.");
            return;
        }

        var ranked = GetRankedWithTitles();
        int rank = 1;
        foreach (var (p, title, shameTitle, totalBadges) in ranked)
        {
            string runStr = FormatTime(p.RunSeconds);
            string hideStr = FormatTime(p.HideSeconds);
            string kdaPart = Plugin.ShowKDA.Value ? $" | KDA {p.Kills}/{p.Deaths}/{p.Assists}" : "";
            string deadPart = p.DeadSeconds >= 10f ? (zh ? $" | 躺尸 {FormatTime(p.DeadSeconds)}" : $" | Dead {FormatTime(p.DeadSeconds)}") : "";
            string savesPart = p.TeammatesRevived > 0 ? (zh ? $" | 救人 {p.TeammatesRevived}" : $" | Saves {p.TeammatesRevived}") : "";
            string titlePart = string.IsNullOrEmpty(title) ? "" : $" {title}";
            string shamePart = string.IsNullOrEmpty(shameTitle) ? "" : $" {shameTitle}";
            string badgeCountPart = totalBadges > 0 ? (zh ? $" (共{totalBadges}徽章)" : $" ({totalBadges}★)") : "";

            string line = zh
                ? $"[战绩榜] #{rank} {p.PlayerName}: {p.Steps}步{kdaPart} | 跑 {runStr} | 躲 {hideStr}{deadPart}{savesPart}{titlePart}{shamePart}{badgeCountPart}"
                : $"[Squad] #{rank} {p.PlayerName}: {p.Steps} steps{kdaPart} | Run {runStr} | Hide {hideStr}{deadPart}{savesPart}{titlePart}{shamePart}{badgeCountPart}";

            EnqueueChat(line);
            rank++;
        }

        if (!string.IsNullOrEmpty(_pendingRivalryLine))
        {
            EnqueueChat(_pendingRivalryLine);
            _pendingRivalryLine = "";
        }

        // Post Run Badge Recap if enabled and anyone has earned badges
        if (Plugin.ShowBadgeRecap.Value && RunBadgesByPlayer.Values.Any(h => h.TotalBadges > 0))
        {
            foreach (var hist in RunBadgesByPlayer.Values.OrderByDescending(h => h.TotalBadges))
            {
                if (hist.TotalBadges <= 0) continue;
                var breakdown = string.Join(", ", hist.Counts
                    .OrderByDescending(kv => kv.Value)
                    .Select(kv => $"{kv.Value}x {GetBadgeLabelFromKey(kv.Key, zh)}"));

                string recapLine = zh
                    ? $"[称号总结] {hist.PlayerName} ({hist.TotalBadges}枚): {breakdown}"
                    : $"[Recap] {hist.PlayerName} ({hist.TotalBadges} badges): {breakdown}";
                EnqueueChat(recapLine);
            }
        }
    }

    public static bool ShouldShowHud()
    {
        try
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return false;
            if (MenuManager.instance != null && CurrentMenuPageField(MenuManager.instance) != null)
                return false;
            return SemiFunc.RunIsLevel() || SemiFunc.RunIsShop();
        }
        catch
        {
            return false;
        }
    }

    public static List<(PlayerStepStats Stats, string Title, string ShameTitle, int TotalRunBadges)> GetRankedWithTitles()
    {
        var result = new List<(PlayerStepStats, string, string, int)>();
        if (StatsByPlayer.Count == 0) return result;

        bool zh = Plugin.Language.Value == ReportLanguage.Chinese;
        var badgesByPlayer = ComputeCurrentBadges();
        var shamesByPlayer = ComputeShameBadges();
        var ranked = StatsByPlayer.Values.OrderByDescending(p => p.Steps).ToList();

        foreach (var p in ranked)
        {
            var earned = badgesByPlayer.TryGetValue(p.SteamId, out var list) ? list : new List<BadgeType>();
            var shames = shamesByPlayer.TryGetValue(p.SteamId, out var sList) ? sList : new List<ShameBadgeType>();
            string title = FormatBadgeDisplay(earned, zh);
            string shameTitle = FormatShameDisplay(p, shames, zh);
            int totalBadges = RunBadgesByPlayer.TryGetValue(p.SteamId, out var hist) ? hist.TotalBadges : 0;
            result.Add((p, title, shameTitle, totalBadges));
        }

        return result;
    }

    public static string FormatTimePublic(float seconds) => FormatTime(seconds);

    private static string FormatTime(float seconds)
    {
        int total = Mathf.RoundToInt(seconds);
        if (total < 60) return $"{total}s";
        int m = total / 60;
        int s = total % 60;
        return $"{m}m{s:00}s";
    }

    private static void EnqueueChat(string line) => PendingChatLines.Enqueue(line);

    private static void SendChatImmediate(string message)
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
            Plugin.Log.LogWarning($"Failed to broadcast step report: {ex.Message}");
        }
    }

    private static void ResetStreakState()
    {
        _streakHolderKey = "";
        CurrentStreakHolderName = "";
        CurrentStreakCount = 0;
        CurrentStreakIsHardCarry = false;
        _pendingRivalryLine = "";
    }

    private static void ClearAll()
    {
        StatsByPlayer.Clear();
        RunBadgesByPlayer.Clear();
        EnemyHitsById.Clear();
        CreditedExtractedValuableIds.Clear();
        PendingChatLines.Clear();
        ResetStreakState();
        _wasInLevel = false;
        _pendingShopReport = false;
    }
}
