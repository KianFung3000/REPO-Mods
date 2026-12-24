using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace WeaponGrind;

public enum WeaponEvolution
{
    None,
    // Gun evolutions (7 normal + 3 cursed)
    BurstFire,
    HeavySniper,
    ShockwaveRounds,
    CritShot,
    EcoCore,
    BountyHunter,
    SiphonRounds,
    Overheated,
    CursedTrigger,
    PowerDrain,
    // Melee evolutions (7 normal + 3 cursed)
    VampireBlade,
    TitanSlam,
    Executioner,
    Berserker,
    CritCleaver,
    TeamSiphon,
    BountyCleaver,
    BloodPact,
    BrittleGiant,
    GamblersEdge
}

public struct EvolutionPair
{
    public WeaponEvolution Primary;
    public WeaponEvolution Secondary;

    public bool HasAny => Primary != WeaponEvolution.None || Secondary != WeaponEvolution.None;
    public bool IsAscended => Primary != WeaponEvolution.None && Secondary != WeaponEvolution.None;

    public bool Has(WeaponEvolution evo)
    {
        return evo != WeaponEvolution.None && (Primary == evo || Secondary == evo);
    }
}

public class WeaponProgress
{
    public string DisplayName { get; set; } = "";
    public int Level { get; set; }
    public int CurrentXP { get; set; }
    public int TotalKills { get; set; }
    public int TotalAssists { get; set; }
    public bool IsMelee { get; set; }
    public Dictionary<string, WeaponEvolution> PlayerEvolutions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, WeaponEvolution> PlayerSecondEvolutions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

internal struct RecentHitRecord
{
    public int AttackerId;
    public string AttackerName;
    public string WeaponKey;
    public string WeaponName;
    public bool IsMelee;
    public float Time;
}

internal class EnemyCombatRecord
{
    public string LastWeaponKey = "";
    public string LastWeaponName = "";
    public int LastAttackerId;
    public bool LastIsMelee;
    public PlayerAvatar? LastAttacker;
    // Keyed by (weaponKey, attackerId) so teammates assisting with the same weapon type also grant +20% assist XP,
    // while a single player hitting twice with the same weapon does not self-assist.
    public readonly Dictionary<(string WeaponKey, int AttackerId), string> Contributors = new();
    public readonly List<RecentHitRecord> RecentHits = new();
    public float LastSynergyProcTime = -99f;
    public float SynergyBurstUntil = -99f;
    public bool HadSynergyCombo;
}

internal class WeaponHurtTag : MonoBehaviour
{
    public string WeaponKey = "";
    public string DisplayName = "";
    public bool IsMelee;
    public PlayerAvatar? Attacker;
}

internal static class WeaponXPManager
{
    private static readonly Dictionary<string, WeaponProgress> ProgressByWeapon = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<int, EnemyCombatRecord> CombatByEnemyId = new();
    private static readonly Dictionary<string, WeaponEvolution> PreviousEvolutionByKey = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, int> KillstreakByPlayer = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, bool> PlayerWasDeadByKey = new(StringComparer.OrdinalIgnoreCase);

    private static readonly AccessTools.FieldRef<ItemAttributes, string> ItemNameField =
        AccessTools.FieldRefAccess<ItemAttributes, string>("itemName");
    private static readonly AccessTools.FieldRef<ItemAttributes, string> ItemAssetNameField =
        AccessTools.FieldRefAccess<ItemAttributes, string>("itemAssetName");
    private static readonly AccessTools.FieldRef<Enemy, EnemyParent> EnemyParentField =
        AccessTools.FieldRefAccess<Enemy, EnemyParent>("EnemyParent");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> PlayerIsDisabledField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isDisabled");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> PlayerDeadSetField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("deadSet");
    private static readonly AccessTools.FieldRef<PlayerAvatar, string> PlayerSteamIdField =
        AccessTools.FieldRefAccess<PlayerAvatar, string>("steamID");
    private static readonly AccessTools.FieldRef<PlayerAvatar, string> PlayerNameField =
        AccessTools.FieldRefAccess<PlayerAvatar, string>("playerName");
    private static readonly AccessTools.FieldRef<ChatManager, bool> ChatActiveField =
        AccessTools.FieldRefAccess<ChatManager, bool>("chatActive");
    private static readonly AccessTools.FieldRef<MenuManager, MenuPage> CurrentMenuPageField =
        AccessTools.FieldRefAccess<MenuManager, MenuPage>("currentMenuPage");

    internal static string LastLevelUpWeaponKey = "";
    internal static string LastLevelUpWeaponName = "";
    internal static int LastLevelUpLevel;
    internal static float LastLevelUpTime = -99f;

    internal static string LastSynergyText = "";
    internal static float LastSynergyTime = -99f;

    private static float _lastSynergyChatTime = -99f;
    private static float _deathPollTimer;

    private static string SavesFolder => Path.Combine(Paths.ConfigPath, "HostWeaponXP_Saves");

    public static int GetXPForNextLevel(int currentLevel)
    {
        double raw = Plugin.BaseXP.Value * Math.Pow(Plugin.XPMultiplierPerLevel.Value, Math.Max(0, currentLevel));
        if (raw > int.MaxValue) return int.MaxValue;
        return Math.Max(1, (int)Math.Round(raw));
    }

    public static int GetLevel(string weaponKey)
    {
        if (string.IsNullOrEmpty(weaponKey)) return 0;
        return ProgressByWeapon.TryGetValue(weaponKey, out var prog) ? prog.Level : 0;
    }

    public static string GetPlayerKey(PlayerAvatar? player)
    {
        if (player == null) return "local";
        try
        {
            string sid = PlayerSteamIdField(player) ?? "";
            if (!string.IsNullOrWhiteSpace(sid)) return sid;
        }
        catch { }
        return player.GetInstanceID().ToString();
    }

    public static string GetPlayerDisplayName(PlayerAvatar? player)
    {
        if (player == null) return "Player";
        try
        {
            string n = PlayerNameField(player) ?? "";
            if (!string.IsNullOrWhiteSpace(n)) return n;
        }
        catch { }
        return "Player";
    }

    private static List<WeaponEvolution> BuildEvolutionPool(bool isMelee)
    {
        var candidates = isMelee
            ? new List<WeaponEvolution>
            {
                WeaponEvolution.VampireBlade, WeaponEvolution.TitanSlam, WeaponEvolution.Executioner,
                WeaponEvolution.Berserker, WeaponEvolution.CritCleaver, WeaponEvolution.TeamSiphon,
                WeaponEvolution.BountyCleaver
            }
            : new List<WeaponEvolution>
            {
                WeaponEvolution.BurstFire, WeaponEvolution.HeavySniper, WeaponEvolution.ShockwaveRounds,
                WeaponEvolution.CritShot, WeaponEvolution.EcoCore, WeaponEvolution.BountyHunter,
                WeaponEvolution.SiphonRounds
            };

        if (Plugin.IncludeCursedEvolutions.Value)
        {
            if (isMelee)
            {
                candidates.Add(WeaponEvolution.BloodPact);
                candidates.Add(WeaponEvolution.BrittleGiant);
                candidates.Add(WeaponEvolution.GamblersEdge);
            }
            else
            {
                candidates.Add(WeaponEvolution.Overheated);
                candidates.Add(WeaponEvolution.CursedTrigger);
                candidates.Add(WeaponEvolution.PowerDrain);
            }
        }

        return candidates;
    }

    public static EvolutionPair GetOrRollEvolutions(string weaponKey, bool isMelee, PlayerAvatar? player, bool announceIfNew = true)
    {
        var result = default(EvolutionPair);
        if (!Plugin.EnableEvolutions.Value || string.IsNullOrEmpty(weaponKey))
            return result;

        if (!ProgressByWeapon.TryGetValue(weaponKey, out var prog))
            return result;

        if (prog.Level < Plugin.EvolutionUnlockLevel.Value)
            return result;

        prog.IsMelee = isMelee;
        prog.PlayerEvolutions ??= new Dictionary<string, WeaponEvolution>(StringComparer.OrdinalIgnoreCase);
        prog.PlayerSecondEvolutions ??= new Dictionary<string, WeaponEvolution>(StringComparer.OrdinalIgnoreCase);

        string pKey = GetPlayerKey(player);
        bool rolledPrimary = false;
        bool rolledSecondary = false;

        if (prog.PlayerEvolutions.TryGetValue(pKey, out var existingPrimary) && existingPrimary != WeaponEvolution.None)
        {
            result.Primary = existingPrimary;
        }
        else
        {
            var candidates = BuildEvolutionPool(isMelee);
            string prevLookup1 = $"{weaponKey}:{pKey}:1";
            if (candidates.Count > 1 && PreviousEvolutionByKey.TryGetValue(prevLookup1, out var prevEvo1))
            {
                candidates.Remove(prevEvo1);
            }

            result.Primary = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            prog.PlayerEvolutions[pKey] = result.Primary;
            PreviousEvolutionByKey[prevLookup1] = result.Primary;
            rolledPrimary = true;
        }

        // Lv.10+ Ascended Dual Evolution: roll a 2nd distinct random evolution (no limit to normal or cursed!)
        if (prog.Level >= Plugin.AscendedUnlockLevel.Value)
        {
            if (prog.PlayerSecondEvolutions.TryGetValue(pKey, out var existingSecondary)
                && existingSecondary != WeaponEvolution.None
                && existingSecondary != result.Primary)
            {
                result.Secondary = existingSecondary;
            }
            else
            {
                var candidates2 = BuildEvolutionPool(isMelee);
                candidates2.Remove(result.Primary);
                string prevLookup2 = $"{weaponKey}:{pKey}:2";
                if (candidates2.Count > 1 && PreviousEvolutionByKey.TryGetValue(prevLookup2, out var prevEvo2))
                {
                    candidates2.Remove(prevEvo2);
                }

                if (candidates2.Count > 0)
                {
                    result.Secondary = candidates2[UnityEngine.Random.Range(0, candidates2.Count)];
                    prog.PlayerSecondEvolutions[pKey] = result.Secondary;
                    PreviousEvolutionByKey[prevLookup2] = result.Secondary;
                    rolledSecondary = true;
                }
            }
        }

        if (rolledPrimary || rolledSecondary)
        {
            string pName = GetPlayerDisplayName(player);
            if (rolledPrimary && rolledSecondary)
            {
                Plugin.Log.LogInfo($"[ASCENDED EVOLVE] {pName}'s {prog.DisplayName} rolled -> {GetEvolutionName(result.Primary)} + {GetEvolutionName(result.Secondary)}");
                if (announceIfNew && Plugin.AnnounceLevelUpsInChat.Value)
                {
                    BroadcastChat($"[WXP] {pName}'s {prog.DisplayName} [ASCENDED] rolled {GetEvolutionName(result.Primary)} + {GetEvolutionName(result.Secondary)}!");
                }
            }
            else if (rolledSecondary)
            {
                Plugin.Log.LogInfo($"[ASCENDED EVOLVE] {pName}'s {prog.DisplayName} unlocked 2nd -> {GetEvolutionName(result.Secondary)}");
                if (announceIfNew && Plugin.AnnounceLevelUpsInChat.Value)
                {
                    BroadcastChat($"[WXP] {pName}'s {prog.DisplayName} ASCENDED! Added 2nd evolution: {GetEvolutionName(result.Secondary)} ({GetEvolutionShortDesc(result.Secondary)})!");
                }
            }
            else
            {
                Plugin.Log.LogInfo($"[EVOLVE] {pName}'s {prog.DisplayName} rolled -> {GetEvolutionName(result.Primary)}");
                if (announceIfNew && Plugin.AnnounceLevelUpsInChat.Value)
                {
                    BroadcastChat($"[WXP] {pName}'s {prog.DisplayName} rolled {GetEvolutionName(result.Primary)} ({GetEvolutionShortDesc(result.Primary)})!");
                }
            }
        }

        return result;
    }

    public static EvolutionPair GetLocalPlayerEvolutions(string weaponKey)
    {
        var pair = default(EvolutionPair);
        if (!Plugin.EnableEvolutions.Value || string.IsNullOrEmpty(weaponKey))
            return pair;
        if (!ProgressByWeapon.TryGetValue(weaponKey, out var prog))
            return pair;
        if (prog.Level < Plugin.EvolutionUnlockLevel.Value)
            return pair;

        string pKey = GetPlayerKey(PlayerAvatar.instance);
        if (prog.PlayerEvolutions != null && prog.PlayerEvolutions.TryGetValue(pKey, out var primary))
            pair.Primary = primary;
        if (prog.Level >= Plugin.AscendedUnlockLevel.Value && prog.PlayerSecondEvolutions != null && prog.PlayerSecondEvolutions.TryGetValue(pKey, out var secondary) && secondary != pair.Primary)
            pair.Secondary = secondary;
        return pair;
    }

    public static string GetCompactEvolutionName(WeaponEvolution evo)
    {
        string full = GetEvolutionName(evo);
        return full.Replace(" [Cursed]", "*");
    }

    public static string GetEvolutionName(WeaponEvolution evo)
    {
        return evo switch
        {
            WeaponEvolution.BurstFire => "Burst Fire",
            WeaponEvolution.HeavySniper => "Heavy Sniper",
            WeaponEvolution.ShockwaveRounds => "Shockwave",
            WeaponEvolution.CritShot => "Crit Shot",
            WeaponEvolution.EcoCore => "Eco Core",
            WeaponEvolution.BountyHunter => "Bounty Hunter",
            WeaponEvolution.SiphonRounds => "Siphon Rounds",
            WeaponEvolution.Overheated => "Overheated [Cursed]",
            WeaponEvolution.CursedTrigger => "Cursed Trigger [Cursed]",
            WeaponEvolution.PowerDrain => "Power Drain [Cursed]",
            WeaponEvolution.VampireBlade => "Vampire Blade",
            WeaponEvolution.TitanSlam => "Titan Slam",
            WeaponEvolution.Executioner => "Executioner",
            WeaponEvolution.Berserker => "Berserker",
            WeaponEvolution.CritCleaver => "Crit Cleaver",
            WeaponEvolution.TeamSiphon => "Team Siphon",
            WeaponEvolution.BountyCleaver => "Bounty Cleaver",
            WeaponEvolution.BloodPact => "Blood Pact [Cursed]",
            WeaponEvolution.BrittleGiant => "Brittle Giant [Cursed]",
            WeaponEvolution.GamblersEdge => "Gambler's Edge [Cursed]",
            _ => ""
        };
    }

    public static string GetEvolutionShortDesc(WeaponEvolution evo)
    {
        return evo switch
        {
            WeaponEvolution.BurstFire => "3-round burst (1.26x DPS)",
            WeaponEvolution.HeavySniper => "+35% DMG",
            WeaponEvolution.ShockwaveRounds => "+15% DMG & 2x Knockback",
            WeaponEvolution.CritShot => "25% chance for 1.75x Crit",
            WeaponEvolution.EcoCore => "-65% extra battery drain",
            WeaponEvolution.BountyHunter => "+$1K cash per kill",
            WeaponEvolution.SiphonRounds => "+8 HP healed per kill",
            WeaponEvolution.Overheated => "+50% DMG, 1.75x drain & -4HP/shot",
            WeaponEvolution.CursedTrigger => "+40% DMG, 25% misfire (1 DMG)",
            WeaponEvolution.PowerDrain => "+45% DMG, 2x battery drain",
            WeaponEvolution.VampireBlade => "1.5x kill heal & +2HP/hit",
            WeaponEvolution.TitanSlam => "+20% DMG & 2.2x Knockback",
            WeaponEvolution.Executioner => "+40% DMG vs <50% HP / Boss",
            WeaponEvolution.Berserker => "Up to +50% DMG at low HP",
            WeaponEvolution.CritCleaver => "25% chance for 1.8x Crit",
            WeaponEvolution.TeamSiphon => "Kills heal whole team +10 HP",
            WeaponEvolution.BountyCleaver => "+$1K cash per melee kill",
            WeaponEvolution.BloodPact => "+50% DMG, -4 HP per hit",
            WeaponEvolution.BrittleGiant => "+40% DMG & 2.2x Knockback, 2x drain",
            WeaponEvolution.GamblersEdge => "75% +40% DMG, 25% glance (0.5x)",
            _ => ""
        };
    }

    public static float GetDamageMultiplier(string weaponKey)
    {
        int level = GetLevel(weaponKey);
        if (level <= 0) return 1f;
        return 1f + level * Plugin.DamageBonusPerLevel.Value;
    }

    public static float GetBatteryReduction(string weaponKey)
    {
        int level = GetLevel(weaponKey);
        if (level <= 0) return 0f;
        return Mathf.Clamp(level * Plugin.BatteryReductionPerLevel.Value, 0f, Plugin.MaxBatteryReduction.Value);
    }

    public static bool TryGetWeaponInfo(GameObject go, out string weaponKey, out string displayName)
    {
        weaponKey = "";
        displayName = "";
        if (go == null) return false;

        var attrs = go.GetComponent<ItemAttributes>() ?? go.GetComponentInParent<ItemAttributes>();
        if (attrs != null)
        {
            string assetName = "";
            string name = "";
            try { assetName = ItemAssetNameField(attrs) ?? ""; } catch { }
            try { name = ItemNameField(attrs) ?? ""; } catch { }

            if (string.IsNullOrWhiteSpace(assetName) && attrs.item != null)
                assetName = attrs.item.name;
            if (string.IsNullOrWhiteSpace(name) && attrs.item != null)
                name = attrs.item.itemName;

            weaponKey = NormalizeKey(!string.IsNullOrWhiteSpace(assetName) ? assetName : name);
            displayName = CleanDisplayName(!string.IsNullOrWhiteSpace(name) ? name : weaponKey);
            if (!string.IsNullOrEmpty(weaponKey)) return true;
        }

        weaponKey = NormalizeKey(go.name);
        displayName = CleanDisplayName(go.name);
        return !string.IsNullOrEmpty(weaponKey);
    }

    private static string NormalizeKey(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        return raw.Replace("(Clone)", "").Trim();
    }

    private static string CleanDisplayName(string raw)
    {
        string s = NormalizeKey(raw);
        if (s.StartsWith("Item Gun ", StringComparison.OrdinalIgnoreCase))
            s = s.Substring("Item Gun ".Length);
        else if (s.StartsWith("Item Melee ", StringComparison.OrdinalIgnoreCase))
            s = s.Substring("Item Melee ".Length);
        else if (s.StartsWith("Item ", StringComparison.OrdinalIgnoreCase))
            s = s.Substring("Item ".Length);
        return s.Trim();
    }

    public static void Tick(float dt)
    {
        if (!Plugin.EnableKillstreaks.Value) return;
        _deathPollTimer += dt;
        if (_deathPollTimer < 0.25f) return;
        _deathPollTimer = 0f;

        try
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (!SemiFunc.RunIsLevel() || GameDirector.instance == null) return;

            int threshold = Plugin.KillstreakStartThreshold.Value;
            foreach (var player in GameDirector.instance.PlayerList)
            {
                if (player == null) continue;
                string pKey = GetPlayerKey(player);
                bool isDead = PlayerIsDisabledField(player) || PlayerDeadSetField(player);
                bool wasDead = PlayerWasDeadByKey.TryGetValue(pKey, out var prev) && prev;

                if (isDead && !wasDead)
                {
                    if (KillstreakByPlayer.TryGetValue(pKey, out int prevStreak) && prevStreak >= threshold)
                    {
                        string pName = GetPlayerDisplayName(player);
                        Plugin.Log.LogInfo($"[STREAK] {pName}'s {prevStreak}-kill streak ended on death.");
                        if (Plugin.AnnounceLevelUpsInChat.Value)
                        {
                            BroadcastChat($"[WXP] {pName}'s {prevStreak}-kill streak ended!");
                        }
                    }
                    KillstreakByPlayer[pKey] = 0;
                }

                PlayerWasDeadByKey[pKey] = isDead;
            }
        }
        catch { }
    }

    public static int GetLocalPlayerStreak()
    {
        if (!Plugin.EnableKillstreaks.Value || PlayerAvatar.instance == null) return 0;
        string pKey = GetPlayerKey(PlayerAvatar.instance);
        return KillstreakByPlayer.TryGetValue(pKey, out int streak) ? streak : 0;
    }

    public static float GetStreakXPMultiplier(int streak)
    {
        if (!Plugin.EnableKillstreaks.Value) return 1f;
        int start = Plugin.KillstreakStartThreshold.Value;
        if (streak >= start + 5) return 1.35f;
        if (streak >= start + 2) return 1.25f;
        if (streak >= start) return 1.15f;
        return 1f;
    }

    public static string GetStreakTierLabel(int streak)
    {
        int start = Plugin.KillstreakStartThreshold.Value;
        if (streak >= start + 5) return "UNSTOPPABLE";
        if (streak >= start + 2) return "ON FIRE";
        if (streak >= start) return "HOT STREAK";
        return "";
    }

    public static bool RecordHit(Enemy enemy, string weaponKey, string displayName, bool isMelee, PlayerAvatar? attacker)
    {
        if (enemy == null || string.IsNullOrEmpty(weaponKey)) return false;

        int id = enemy.GetInstanceID();
        if (!CombatByEnemyId.TryGetValue(id, out var rec))
        {
            rec = new EnemyCombatRecord();
            CombatByEnemyId[id] = rec;
        }

        int attackerId = (attacker != null && attacker.photonView != null) ? attacker.photonView.ViewID : 0;
        string attackerName = GetPlayerDisplayName(attacker);
        float now = Time.unscaledTime;

        bool synergyTriggered = false;
        if (Plugin.EnableCoopSynergy.Value && attackerId != 0)
        {
            // Keep all pellets of a triggering shotgun shot / simultaneous burst boosted
            if (now <= rec.SynergyBurstUntil)
            {
                synergyTriggered = true;
            }
            else if (now - rec.LastSynergyProcTime >= 2.5f)
            {
                float window = Plugin.SynergyWindowSeconds.Value;
                rec.RecentHits.RemoveAll(h => now - h.Time > window);

                for (int i = rec.RecentHits.Count - 1; i >= 0; i--)
                {
                    var prev = rec.RecentHits[i];
                    if (prev.AttackerId != 0
                        && prev.AttackerId != attackerId
                        && !string.Equals(prev.WeaponKey, weaponKey, StringComparison.OrdinalIgnoreCase))
                    {
                        synergyTriggered = true;
                        rec.LastSynergyProcTime = now;
                        rec.SynergyBurstUntil = now + 0.15f;
                        rec.HadSynergyCombo = true;

                        int dmgPct = Mathf.RoundToInt(Plugin.SynergyDamageBonus.Value * 100f);
                        LastSynergyText = $"SYNERGY! {prev.AttackerName} + {attackerName} (+{dmgPct}% DMG)";
                        LastSynergyTime = now;

                        Plugin.Log.LogInfo($"[SYNERGY] {prev.AttackerName} ({prev.WeaponName}) + {attackerName} ({displayName}) -> +{dmgPct}% DMG");
                        if (Plugin.AnnounceLevelUpsInChat.Value && now - _lastSynergyChatTime >= 3.0f)
                        {
                            _lastSynergyChatTime = now;
                            BroadcastChat($"[WXP] COMBO! {prev.AttackerName} ({prev.WeaponName}) + {attackerName} ({displayName}) -> +{dmgPct}% DMG!");
                        }
                        break;
                    }
                }
            }

            // Record this hit for future teammate combos
            rec.RecentHits.RemoveAll(h => h.AttackerId == attackerId && string.Equals(h.WeaponKey, weaponKey, StringComparison.OrdinalIgnoreCase));
            rec.RecentHits.Add(new RecentHitRecord
            {
                AttackerId = attackerId,
                AttackerName = attackerName,
                WeaponKey = weaponKey,
                WeaponName = displayName,
                IsMelee = isMelee,
                Time = now
            });
        }

        rec.LastWeaponKey = weaponKey;
        rec.LastWeaponName = displayName;
        rec.LastAttackerId = attackerId;
        rec.LastIsMelee = isMelee;
        if (attacker != null)
            rec.LastAttacker = attacker;

        rec.Contributors[(weaponKey.ToLowerInvariant(), attackerId)] = displayName;
        return synergyTriggered;
    }

    public static void OnEnemyKilled(Enemy enemy)
    {
        if (enemy == null) return;
        int id = enemy.GetInstanceID();
        if (!CombatByEnemyId.TryGetValue(id, out var rec))
            return;

        CombatByEnemyId.Remove(id);
        if (string.IsNullOrEmpty(rec.LastWeaponKey))
            return;

        // Track Killstreak Momentum for the killer
        float streakMult = 1f;
        if (Plugin.EnableKillstreaks.Value && rec.LastAttacker != null)
        {
            string killerKey = GetPlayerKey(rec.LastAttacker);
            int newStreak = (KillstreakByPlayer.TryGetValue(killerKey, out int cur) ? cur : 0) + 1;
            KillstreakByPlayer[killerKey] = newStreak;
            streakMult = GetStreakXPMultiplier(newStreak);

            int start = Plugin.KillstreakStartThreshold.Value;
            bool isMilestone = newStreak == start
                || newStreak == start + 2
                || newStreak == start + 5
                || (newStreak > start + 5 && newStreak % 5 == 0);
            if (isMilestone)
            {
                string killerName = GetPlayerDisplayName(rec.LastAttacker);
                string tier = GetStreakTierLabel(newStreak);
                int xpBonusPct = Mathf.RoundToInt((streakMult - 1f) * 100f);
                Plugin.Log.LogInfo($"[STREAK] {killerName} reached {newStreak} kills ({tier}, +{xpBonusPct}% XP)");
                if (Plugin.AnnounceLevelUpsInChat.Value)
                {
                    BroadcastChat($"[WXP] {killerName} is {tier}! ({newStreak} kill streak -> +{xpBonusPct}% XP!)");
                }
            }
        }

        float synergyXPMult = (Plugin.EnableCoopSynergy.Value && rec.HadSynergyCombo)
            ? (1f + Plugin.SynergyBonusXPPercent.Value)
            : 1f;

        int baseKillXP = GetKillXP(enemy);
        int killXP = Mathf.Max(1, Mathf.RoundToInt(baseKillXP * streakMult * synergyXPMult));
        int assistXP = Mathf.Max(1, Mathf.RoundToInt(baseKillXP * synergyXPMult * Plugin.AssistXPPercent.Value));

        // 1) Killer weapon gets 100% XP (boosted by Killstreak Momentum & Co-op Synergy)
        AwardXP(rec.LastWeaponKey, rec.LastWeaponName, killXP, isKill: true, isMelee: rec.LastIsMelee);

        // 2) Assisting hits get 20% XP (different weapon type OR a different teammate using the same weapon type)
        if (Plugin.AssistXPPercent.Value > 0f)
        {
            string lastKeyLower = rec.LastWeaponKey.ToLowerInvariant();
            foreach (var kv in rec.Contributors)
            {
                bool sameWeapon = string.Equals(kv.Key.WeaponKey, lastKeyLower, StringComparison.OrdinalIgnoreCase);
                bool sameAttacker = kv.Key.AttackerId == rec.LastAttackerId;
                if (sameWeapon && sameAttacker)
                    continue;

                AwardXP(kv.Key.WeaponKey, kv.Value, assistXP, isKill: false, isMelee: false);
            }
        }

        // 3) Kill-triggered evolution effects (stacks cleanly for Lv.10 Ascended dual evolutions!)
        var killerEvos = GetOrRollEvolutions(rec.LastWeaponKey, rec.LastIsMelee, rec.LastAttacker, announceIfNew: false);

        if (killerEvos.Has(WeaponEvolution.BountyHunter) || killerEvos.Has(WeaponEvolution.BountyCleaver))
        {
            try
            {
                SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() + 1);
            }
            catch { }
        }
        if (killerEvos.Has(WeaponEvolution.SiphonRounds))
        {
            ApplyMeleeKillHeal(rec.LastAttacker, 8);
        }
        if (killerEvos.Has(WeaponEvolution.TeamSiphon))
        {
            ApplyTeamHeal(10);
        }

        if (rec.LastIsMelee && Plugin.MeleeHealOnKillPerLevel.Value > 0)
        {
            int killerLevel = GetLevel(rec.LastWeaponKey);
            if (killerLevel > 0)
            {
                int healAmount = killerLevel * Plugin.MeleeHealOnKillPerLevel.Value;
                if (killerEvos.Has(WeaponEvolution.VampireBlade))
                    healAmount = Mathf.RoundToInt(healAmount * 1.5f);
                ApplyMeleeKillHeal(rec.LastAttacker, healAmount);
            }
        }
    }

    private static int GetKillXP(Enemy enemy)
    {
        int baseXP = Plugin.SmallEnemyXP.Value;
        try
        {
            var parent = EnemyParentField(enemy);
            if (parent != null)
            {
                baseXP = parent.difficulty switch
                {
                    EnemyParent.Difficulty.Difficulty1 => Plugin.SmallEnemyXP.Value,
                    EnemyParent.Difficulty.Difficulty2 => Plugin.MediumEnemyXP.Value,
                    EnemyParent.Difficulty.Difficulty3 => Plugin.HeavyEnemyXP.Value,
                    _ => Plugin.SmallEnemyXP.Value
                };
            }
        }
        catch { }

        float mapMult = 1f;
        try
        {
            if (RunManager.instance != null && Plugin.MapLevelXPBonusPerLevel.Value > 0f)
            {
                int completed = Math.Max(0, RunManager.instance.levelsCompleted);
                mapMult = 1f + completed * Plugin.MapLevelXPBonusPerLevel.Value;
            }
        }
        catch { }

        return Mathf.Max(1, Mathf.RoundToInt(baseXP * mapMult));
    }

    private static void AwardXP(string weaponKey, string displayName, int amount, bool isKill, bool isMelee)
    {
        if (amount <= 0) return;

        if (!ProgressByWeapon.TryGetValue(weaponKey, out var prog))
        {
            prog = new WeaponProgress { DisplayName = displayName };
            ProgressByWeapon[weaponKey] = prog;
        }
        else if (!string.IsNullOrWhiteSpace(displayName))
        {
            prog.DisplayName = displayName;
        }

        if (isKill) prog.TotalKills++;
        else prog.TotalAssists++;

        int maxLevel = Plugin.MaxLevel.Value;
        if (maxLevel > 0 && prog.Level >= maxLevel)
            return;

        prog.CurrentXP += amount;
        bool leveledUp = false;

        while (true)
        {
            if (maxLevel > 0 && prog.Level >= maxLevel)
            {
                prog.CurrentXP = 0;
                break;
            }

            int needed = GetXPForNextLevel(prog.Level);
            if (prog.CurrentXP < needed)
                break;

            prog.CurrentXP -= needed;
            prog.Level++;
            leveledUp = true;
        }

        Plugin.Log.LogInfo(
            $"[{(isKill ? "KILL" : "ASSIST")}] {prog.DisplayName} +{amount} XP -> Lv.{prog.Level} ({prog.CurrentXP}/{GetXPForNextLevel(prog.Level)})");

        if (leveledUp)
        {
            prog.IsMelee = isMelee;
            LastLevelUpWeaponKey = weaponKey;
            LastLevelUpWeaponName = prog.DisplayName;
            LastLevelUpLevel = prog.Level;
            LastLevelUpTime = Time.unscaledTime;

            if (Plugin.AnnounceLevelUpsInChat.Value)
            {
                int dmgPct = Mathf.RoundToInt(prog.Level * Plugin.DamageBonusPerLevel.Value * 100f);
                int batPct = Mathf.RoundToInt(GetBatteryReduction(weaponKey) * 100f);
                string extra = isMelee && Plugin.MeleeHealOnKillPerLevel.Value > 0
                    ? $", +{prog.Level * Plugin.MeleeHealOnKillPerLevel.Value}HP/kill"
                    : "";
                BroadcastChat($"[WXP] {prog.DisplayName} Lv.{prog.Level}! (+{dmgPct}% DMG, -{batPct}% Drain{extra})");
            }

            // Immediately roll personal evolutions (and Lv.10 Ascended 2nd slot!) for all players in the room
            if (Plugin.EnableEvolutions.Value && prog.Level >= Plugin.EvolutionUnlockLevel.Value && GameDirector.instance != null)
            {
                foreach (var player in GameDirector.instance.PlayerList)
                {
                    if (player != null)
                        GetOrRollEvolutions(weaponKey, isMelee, player, announceIfNew: true);
                }
            }
        }
    }

    private static void ApplyTeamHeal(int healAmount)
    {
        if (healAmount <= 0 || GameDirector.instance == null) return;
        try
        {
            foreach (var player in GameDirector.instance.PlayerList)
            {
                if (player != null && player.playerHealth != null && !PlayerIsDisabledField(player))
                {
                    player.playerHealth.HealOther(healAmount, true);
                }
            }
        }
        catch { }
    }

    private static void ApplyMeleeKillHeal(PlayerAvatar? killer, int healAmount)
    {
        if (healAmount <= 0) return;

        try
        {
            if (Plugin.MeleeHealWholeTeam.Value && GameDirector.instance != null)
            {
                foreach (var player in GameDirector.instance.PlayerList)
                {
                    if (player != null && player.playerHealth != null && !PlayerIsDisabledField(player))
                    {
                        player.playerHealth.HealOther(healAmount, true);
                    }
                }
            }
            else if (killer != null && killer.playerHealth != null && !PlayerIsDisabledField(killer))
            {
                killer.playerHealth.HealOther(healAmount, true);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Failed to apply melee kill heal: {ex.Message}");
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

    public static List<(string Key, WeaponProgress Progress)> GetTopProgress(int maxCount)
    {
        return ProgressByWeapon
            .OrderByDescending(kv => kv.Value.Level)
            .ThenByDescending(kv => kv.Value.CurrentXP)
            .Take(maxCount)
            .Select(kv => (kv.Key, kv.Value))
            .ToList();
    }

    public static bool TryGetHeldWeaponHudInfo(out string key, out string displayName, out bool isMelee, out WeaponProgress progress)
    {
        key = "";
        displayName = "";
        isMelee = false;
        progress = new WeaponProgress();

        try
        {
            var grabber = PhysGrabber.instance;
            if (grabber == null || !grabber.grabbed || grabber.grabbedObjectTransform == null)
                return false;

            var go = grabber.grabbedObjectTransform.gameObject;
            var melee = go.GetComponent<ItemMelee>() ?? go.GetComponentInParent<ItemMelee>();
            var gun = melee == null ? (go.GetComponent<ItemGun>() ?? go.GetComponentInParent<ItemGun>()) : null;

            GameObject? weaponGo = melee != null ? melee.gameObject : (gun != null ? gun.gameObject : null);
            if (weaponGo == null) return false;

            isMelee = melee != null;
            if (!TryGetWeaponInfo(weaponGo, out key, out displayName))
                return false;

            if (ProgressByWeapon.TryGetValue(key, out var existing))
            {
                progress = existing;
            }
            else
            {
                progress = new WeaponProgress { DisplayName = displayName, Level = 0, CurrentXP = 0 };
            }

            return true;
        }
        catch
        {
            return false;
        }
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

    public static void ReportProgressToChat()
    {
        if (ProgressByWeapon.Count == 0)
        {
            BroadcastChat("[WXP] No weapon XP earned yet this run.");
            return;
        }

        var top = ProgressByWeapon.Values
            .OrderByDescending(p => p.Level)
            .ThenByDescending(p => p.CurrentXP)
            .Take(5);

        var sb = new StringBuilder("[WXP] ");
        bool first = true;
        foreach (var p in top)
        {
            if (!first) sb.Append(" | ");
            first = false;
            int maxLevel = Plugin.MaxLevel.Value;
            string xpText = (maxLevel > 0 && p.Level >= maxLevel)
                ? "MAX"
                : $"{p.CurrentXP}/{GetXPForNextLevel(p.Level)}";
            sb.Append($"{p.DisplayName} Lv.{p.Level} ({xpText})");
        }

        BroadcastChat(sb.ToString());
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
            Plugin.Log.LogWarning($"Chat broadcast failed: {ex.Message}");
        }
    }

    // --- Option 4A Save / Load (tied to R.E.P.O.'s save lifecycle) ---

    public static void SaveForFile(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return;
        try
        {
            Directory.CreateDirectory(SavesFolder);
            string path = GetSavePath(fileName);
            string json = JsonConvert.SerializeObject(ProgressByWeapon, Formatting.Indented);
            File.WriteAllText(path, json);
            Plugin.Log.LogInfo($"Saved {ProgressByWeapon.Count} weapon XP entries for '{fileName}'.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Failed to save WeaponXP for '{fileName}': {ex}");
        }
    }

    public static void LoadForFile(string fileName)
    {
        ClearRuntime();
        if (string.IsNullOrWhiteSpace(fileName)) return;
        try
        {
            string path = GetSavePath(fileName);
            if (!File.Exists(path))
            {
                Plugin.Log.LogInfo($"No existing WeaponXP save for '{fileName}', starting fresh.");
                return;
            }

            string json = File.ReadAllText(path);
            var loaded = JsonConvert.DeserializeObject<Dictionary<string, WeaponProgress>>(json);
            if (loaded != null)
            {
                foreach (var kv in loaded)
                {
                    kv.Value.PlayerEvolutions ??= new Dictionary<string, WeaponEvolution>(StringComparer.OrdinalIgnoreCase);
                    kv.Value.PlayerSecondEvolutions ??= new Dictionary<string, WeaponEvolution>(StringComparer.OrdinalIgnoreCase);
                    ProgressByWeapon[kv.Key] = kv.Value;
                }
            }
            Plugin.Log.LogInfo($"Loaded {ProgressByWeapon.Count} weapon XP entries for '{fileName}'.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Failed to load WeaponXP for '{fileName}': {ex}");
        }
    }

    public static void ClearRuntime()
    {
        ProgressByWeapon.Clear();
        CombatByEnemyId.Clear();
        PreviousEvolutionByKey.Clear();
        KillstreakByPlayer.Clear();
        PlayerWasDeadByKey.Clear();
    }

    public static void ClearCombatRecords()
    {
        CombatByEnemyId.Clear();
        KillstreakByPlayer.Clear();
        PlayerWasDeadByKey.Clear();
        if (Plugin.RerollEvolutionsEveryLevel.Value)
        {
            foreach (var kv in ProgressByWeapon)
            {
                if (kv.Value.PlayerEvolutions != null && kv.Value.PlayerEvolutions.Count > 0)
                {
                    foreach (var pe in kv.Value.PlayerEvolutions)
                    {
                        PreviousEvolutionByKey[$"{kv.Key}:{pe.Key}:1"] = pe.Value;
                    }
                    kv.Value.PlayerEvolutions.Clear();
                }

                if (kv.Value.PlayerSecondEvolutions != null && kv.Value.PlayerSecondEvolutions.Count > 0)
                {
                    foreach (var pe in kv.Value.PlayerSecondEvolutions)
                    {
                        PreviousEvolutionByKey[$"{kv.Key}:{pe.Key}:2"] = pe.Value;
                    }
                    kv.Value.PlayerSecondEvolutions.Clear();
                }
            }
        }
    }

    private static string GetSavePath(string fileName)
    {
        string safe = string.Concat(fileName.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(SavesFolder, $"{safe}.json");
    }
}
