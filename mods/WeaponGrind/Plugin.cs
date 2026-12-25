using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace WeaponGrind;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "local.weapongrind";
    public const string PluginName = "WeaponGrind";
    public const string PluginVersion = "2.1.2";

    internal static ManualLogSource Log = null!;
    internal static Plugin Instance = null!;

    // General
    internal static ConfigEntry<bool> Enabled = null!;
    internal static ConfigEntry<int> MaxLevel = null!;
    internal static ConfigEntry<bool> AnnounceLevelUpsInChat = null!;
    internal static ConfigEntry<KeyCode> ReportKey = null!;
    internal static ConfigEntry<bool> ShowHud = null!;
    internal static ConfigEntry<KeyCode> ToggleHudKey = null!;

    // XP Curve & Rewards
    internal static ConfigEntry<int> BaseXP = null!;
    internal static ConfigEntry<float> XPMultiplierPerLevel = null!;
    internal static ConfigEntry<float> MapLevelXPBonusPerLevel = null!;
    internal static ConfigEntry<int> SmallEnemyXP = null!;
    internal static ConfigEntry<int> MediumEnemyXP = null!;
    internal static ConfigEntry<int> HeavyEnemyXP = null!;
    internal static ConfigEntry<float> AssistXPPercent = null!;

    // 3. Weapon Stats
    internal static ConfigEntry<float> DamageBonusPerLevel = null!;
    internal static ConfigEntry<float> BatteryReductionPerLevel = null!;
    internal static ConfigEntry<float> MaxBatteryReduction = null!;
    internal static ConfigEntry<int> MeleeHealOnKillPerLevel = null!;
    internal static ConfigEntry<bool> MeleeHealWholeTeam = null!;

    // 3b. Lv.5 Roguelike Evolutions & Lv.10 Ascended Dual Evolutions
    internal static ConfigEntry<bool> EnableEvolutions = null!;
    internal static ConfigEntry<int> EvolutionUnlockLevel = null!;
    internal static ConfigEntry<int> AscendedUnlockLevel = null!;
    internal static ConfigEntry<bool> RerollEvolutionsEveryLevel = null!;
    internal static ConfigEntry<bool> IncludeCursedEvolutions = null!;

    // 3c. Co-op Weapon Synergy & Killstreak Momentum
    internal static ConfigEntry<bool> EnableCoopSynergy = null!;
    internal static ConfigEntry<float> SynergyDamageBonus = null!;
    internal static ConfigEntry<float> SynergyWindowSeconds = null!;
    internal static ConfigEntry<float> SynergyBonusXPPercent = null!;
    internal static ConfigEntry<bool> EnableKillstreaks = null!;
    internal static ConfigEntry<int> KillstreakStartThreshold = null!;

    // HUD Layout
    internal static ConfigEntry<float> HudOffsetX = null!;
    internal static ConfigEntry<float> HudOffsetY = null!;
    internal static ConfigEntry<float> HudScale = null!;

    private Harmony? _harmony;
    private float _lastReportTime = -10f;

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        BindConfig();

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll(typeof(Patches));

        Log.LogInfo($"{PluginName} v{PluginVersion} loaded (100% host-only).");
    }

    private void Update()
    {
        if (!Enabled.Value) return;

        WeaponXPManager.Tick(Time.unscaledDeltaTime);

        if (ToggleHudKey.Value != KeyCode.None && UnityInput.Current.GetKeyDown(ToggleHudKey.Value))
        {
            if (WeaponXPManager.CanTriggerHotkeyReport())
            {
                ShowHud.Value = !ShowHud.Value;
            }
        }

        if (ReportKey.Value != KeyCode.None && Time.unscaledTime - _lastReportTime >= 1.5f)
        {
            if (UnityInput.Current.GetKeyDown(ReportKey.Value) && WeaponXPManager.CanTriggerHotkeyReport())
            {
                _lastReportTime = Time.unscaledTime;
                WeaponXPManager.ReportProgressToChat();
            }
        }
    }

    private void OnGUI()
    {
        if (!Enabled.Value || !ShowHud.Value) return;
        WeaponHud.Draw();
    }

    private void OnDestroy()
    {
        _harmony?.UnpatchSelf();
    }

    private void BindConfig()
    {
        Enabled = Config.Bind(
            "1. General",
            "Enabled",
            true,
            "Enable or disable WeaponGrind.");

        MaxLevel = Config.Bind(
            "1. General",
            "Max Level",
            10,
            new ConfigDescription("Maximum weapon level (0 = unlimited).", new AcceptableValueRange<int>(0, 100)));

        AnnounceLevelUpsInChat = Config.Bind(
            "1. General",
            "Announce Level Ups In Chat",
            false,
            "Post weapon level-ups, evolutions, combos, and streaks in vanilla chat (robot TTS). Off by default so no player speaks level-ups aloud.");

        ReportKey = Config.Bind(
            "1. General",
            "Report Key",
            KeyCode.K,
            "Hotkey for the host to report current weapon levels & XP to team chat (set to None to disable).");

        ShowHud = Config.Bind(
            "1. General",
            "Show Local HUD",
            false,
            "Show the legacy standalone Weapon XP HUD overlay (off by default when using unified HostHUD).");

        ToggleHudKey = Config.Bind(
            "1. General",
            "Toggle HUD Key",
            KeyCode.F7,
            "Hotkey to toggle the local Weapon XP HUD overlay on/off (None to disable).");

        BaseXP = Config.Bind(
            "2. XP & Leveling",
            "Base XP (Lv 0 to 1)",
            100,
            new ConfigDescription(
                "XP needed to reach Level 1. Subsequent levels multiply by XP Multiplier Per Level (e.g. 100 -> 200 -> 400 -> 800).",
                new AcceptableValueRange<int>(10, 50000)));

        XPMultiplierPerLevel = Config.Bind(
            "2. XP & Leveling",
            "XP Multiplier Per Level",
            2.0f,
            new ConfigDescription(
                "Multiplier applied to required XP each level (2.0 = doubles every level: 100, 200, 400, 800...).",
                new AcceptableValueRange<float>(1.0f, 5.0f)));

        MapLevelXPBonusPerLevel = Config.Bind(
            "2. XP & Leveling",
            "Map Level XP Bonus",
            0.15f,
            new ConfigDescription(
                "Extra XP multiplier per completed map level (0.15 = +15% XP per map level: Map 5 = 1.6x, Map 10 = 2.35x).",
                new AcceptableValueRange<float>(0f, 1.0f)));

        SmallEnemyXP = Config.Bind(
            "2. XP & Leveling",
            "Small Enemy Kill XP",
            20,
            new ConfigDescription("XP awarded for killing a Difficulty 1 (small) enemy.", new AcceptableValueRange<int>(1, 5000)));

        MediumEnemyXP = Config.Bind(
            "2. XP & Leveling",
            "Medium Enemy Kill XP",
            50,
            new ConfigDescription("XP awarded for killing a Difficulty 2 (medium) enemy.", new AcceptableValueRange<int>(1, 5000)));

        HeavyEnemyXP = Config.Bind(
            "2. XP & Leveling",
            "Heavy Enemy Kill XP",
            100,
            new ConfigDescription("XP awarded for killing a Difficulty 3 (heavy/boss) enemy.", new AcceptableValueRange<int>(1, 5000)));

        AssistXPPercent = Config.Bind(
            "2. XP & Leveling",
            "Assist XP Percent",
            0.20f,
            new ConfigDescription("Fraction of kill XP awarded to assisting weapon types (0.20 = 20%).", new AcceptableValueRange<float>(0f, 1f)));

        DamageBonusPerLevel = Config.Bind(
            "3. Weapon Stats",
            "Damage Bonus Per Level",
            0.25f,
            new ConfigDescription("Bonus weapon damage per level (0.25 = +25% per level).", new AcceptableValueRange<float>(0f, 2f)));

        BatteryReductionPerLevel = Config.Bind(
            "3. Weapon Stats",
            "Battery Drain Reduction Per Level",
            0.12f,
            new ConfigDescription("Battery drain reduction per level (0.12 = -12% per level).", new AcceptableValueRange<float>(0f, 0.5f)));

        MaxBatteryReduction = Config.Bind(
            "3. Weapon Stats",
            "Max Battery Drain Reduction",
            0.85f,
            new ConfigDescription("Maximum battery drain reduction cap (0.85 = -85% max).", new AcceptableValueRange<float>(0f, 0.95f)));

        MeleeHealOnKillPerLevel = Config.Bind(
            "3. Weapon Stats",
            "Melee Heal On Kill Per Level",
            3,
            new ConfigDescription("HP healed per weapon level when killing an enemy with a MELEE weapon (0 = off).", new AcceptableValueRange<int>(0, 50)));

        MeleeHealWholeTeam = Config.Bind(
            "3. Weapon Stats",
            "Melee Heal Whole Team",
            false,
            "If true, melee kill heal applies to all living teammates instead of only the player who got the kill.");

        EnableEvolutions = Config.Bind(
            "3b. Evolutions",
            "Enable Lv.5 Evolutions",
            true,
            "Automatically assign each player a personal roguelike evolution when a weapon reaches Evolution Unlock Level.");

        EvolutionUnlockLevel = Config.Bind(
            "3b. Evolutions",
            "Evolution Unlock Level",
            5,
            new ConfigDescription("Weapon level required to unlock personal roguelike evolutions.", new AcceptableValueRange<int>(1, 20)));

        AscendedUnlockLevel = Config.Bind(
            "3b. Evolutions",
            "Ascended Dual Evolution Level",
            10,
            new ConfigDescription("Weapon level required to unlock Ascended Dual Evolutions (rolls 2 distinct random evolutions at once, any Normal/Cursed mix).", new AcceptableValueRange<int>(2, 20)));

        RerollEvolutionsEveryLevel = Config.Bind(
            "3b. Evolutions",
            "Reroll Evolutions Every Level",
            true,
            "If true, Lv.5+ weapons re-roll a fresh personal evolution every level (no back-to-back repeats). If false, evolutions stay locked for the whole run.");

        IncludeCursedEvolutions = Config.Bind(
            "3b. Evolutions",
            "Include Cursed Evolutions",
            true,
            "Include high-risk/high-reward cursed evolutions (Overheated, Cursed Trigger, Power Drain, Blood Pact, Brittle Giant, Gambler's Edge) in the Lv.5+ roll pool.");

        EnableCoopSynergy = Config.Bind(
            "3c. Synergy & Streaks",
            "Enable Co-op Weapon Synergy",
            true,
            "Trigger a Combo Shatter bonus when two different players hit the same monster with different weapon types within the combo window.");

        SynergyDamageBonus = Config.Bind(
            "3c. Synergy & Streaks",
            "Synergy Damage Bonus",
            0.20f,
            new ConfigDescription("Bonus damage multiplier on a Co-op Weapon Synergy combo hit (0.20 = +20% DMG).", new AcceptableValueRange<float>(0f, 1.0f)));

        SynergyWindowSeconds = Config.Bind(
            "3c. Synergy & Streaks",
            "Synergy Window Seconds",
            6.0f,
            new ConfigDescription("Time window (seconds) after a teammate hits a monster for your different weapon to trigger Co-op Synergy.", new AcceptableValueRange<float>(1f, 20f)));

        SynergyBonusXPPercent = Config.Bind(
            "3c. Synergy & Streaks",
            "Synergy Bonus XP Percent",
            0.15f,
            new ConfigDescription("Extra weapon XP granted on kills that involved a Co-op Weapon Synergy combo (0.15 = +15% XP).", new AcceptableValueRange<float>(0f, 1.0f)));

        EnableKillstreaks = Config.Bind(
            "3c. Synergy & Streaks",
            "Enable Killstreak Momentum",
            true,
            "Grant bonus weapon XP (+15% at 3+, +25% at 5+, +35% at 8+) and hype callouts when a player chains kills without dying.");

        KillstreakStartThreshold = Config.Bind(
            "3c. Synergy & Streaks",
            "Killstreak Start Threshold",
            3,
            new ConfigDescription("Consecutive kills without dying required to start Killstreak Momentum.", new AcceptableValueRange<int>(2, 10)));

        HudOffsetX = Config.Bind(
            "4. HUD",
            "HUD Offset X",
            0f,
            new ConfigDescription("Horizontal pixel offset from the top-left corner (positive moves right).", new AcceptableValueRange<float>(-400f, 1200f)));

        HudOffsetY = Config.Bind(
            "4. HUD",
            "HUD Offset Y",
            0f,
            new ConfigDescription("Vertical pixel offset from the top-left corner (positive moves down).", new AcceptableValueRange<float>(-200f, 800f)));

        HudScale = Config.Bind(
            "4. HUD",
            "HUD Scale",
            1.0f,
            new ConfigDescription("Scale multiplier for the local HUD panel.", new AcceptableValueRange<float>(0.6f, 2.0f)));
    }
}
