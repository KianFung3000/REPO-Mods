using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SquadBoard;

public enum ReportLanguage
{
    English,
    Chinese
}

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "local.squadboard";
    public const string PluginName = "SquadBoard";
    public const string PluginVersion = "2.1.1";

    internal static ManualLogSource Log = null!;
    internal static Plugin Instance = null!;

    // General
    internal static ConfigEntry<bool> Enabled = null!;
    internal static ConfigEntry<ReportLanguage> Language = null!;
    internal static ConfigEntry<KeyCode> ReportKey = null!;
    internal static ConfigEntry<bool> ShowHud = null!;
    internal static ConfigEntry<KeyCode> ToggleHudKey = null!;
    internal static ConfigEntry<bool> AutoReportInShop = null!;
    internal static ConfigEntry<bool> ResetEachLevel = null!;
    internal static ConfigEntry<bool> ShowKDA = null!;
    internal static ConfigEntry<bool> ShowFunTitles = null!;
    internal static ConfigEntry<bool> ShowShameBadges = null!;
    internal static ConfigEntry<bool> ShowRivalryStreaks = null!;
    internal static ConfigEntry<bool> ShowBadgeRecap = null!;
    internal static ConfigEntry<bool> SaveYearlyHistory = null!;
    internal static ConfigEntry<bool> GenerateYearlyRecapHtml = null!;
    internal static ConfigEntry<bool> MirrorRecapToDocuments = null!;

    // Tracking Tuning
    internal static ConfigEntry<float> StepsPerMeter = null!;
    internal static ConfigEntry<float> SprintSpeedThreshold = null!;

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

    private void OnDestroy()
    {
        _harmony?.UnpatchSelf();
    }

    private void Update()
    {
        if (!Enabled.Value) return;

        StepTracker.Tick(Time.deltaTime);

        if (ToggleHudKey.Value != KeyCode.None && UnityInput.Current.GetKeyDown(ToggleHudKey.Value))
        {
            if (StepTracker.CanTriggerHotkeyReport())
            {
                ShowHud.Value = !ShowHud.Value;
            }
        }

        if (ReportKey.Value != KeyCode.None && Time.unscaledTime - _lastReportTime >= 2.0f)
        {
            if (UnityInput.Current.GetKeyDown(ReportKey.Value) && StepTracker.CanTriggerHotkeyReport())
            {
                _lastReportTime = Time.unscaledTime;
                StepTracker.BroadcastLeaderboard();
            }
        }
    }

    private void OnGUI()
    {
        if (!Enabled.Value || !ShowHud.Value) return;
        StepHud.Draw();
    }

    private void BindConfig()
    {
        Enabled = Config.Bind(
            "1. General",
            "Enabled",
            true,
            "Enable or disable SquadBoard.");

        Language = Config.Bind(
            "1. General",
            "Language",
            ReportLanguage.English,
            "Language used for chat leaderboard announcements (English or Chinese).");

        ReportKey = Config.Bind(
            "1. General",
            "Report Key",
            KeyCode.J,
            "Hotkey for the host to post the live steps/run/hide leaderboard to team chat (None to disable).");

        ShowHud = Config.Bind(
            "1. General",
            "Show Local HUD",
            true,
            "Show the live Steps & KDA HUD overlay on your own screen (host-only, invisible to vanilla teammates).");

        ToggleHudKey = Config.Bind(
            "1. General",
            "Toggle HUD Key",
            KeyCode.F6,
            "Hotkey to toggle the local Steps & KDA HUD overlay on/off (None to disable).");

        AutoReportInShop = Config.Bind(
            "1. General",
            "Auto Report In Shop",
            true,
            "Automatically post the Steps & KDA leaderboard to team chat when entering the shop after a level.");

        ResetEachLevel = Config.Bind(
            "1. General",
            "Reset Stats Each Level",
            true,
            "If true, step/run/hide counters reset at the start of each new level. If false, counters accumulate across the whole run.");

        ShowKDA = Config.Bind(
            "1. General",
            "Show KDA",
            true,
            "Show Kills / Deaths / Assists (K/D/A) for each player on the leaderboard.");

        ShowFunTitles = Config.Bind(
            "1. General",
            "Show Fun Titles",
            true,
            "Show skill badges (Step King, MVP, Sprinter, Hide Master, Field Medic, Loot King, Wingman, Immortal, and HARD CARRY sweep) on the scoreboard.");

        ShowShameBadges = Config.Bind(
            "1. General",
            "Show Shame Badges",
            true,
            "Co-op (2+ players) only: show funny shame badges (Cardio Fraud, Pro Spectator, Pacifist, Butterfingers, Punching Bag) separately from skill badges.");

        ShowRivalryStreaks = Config.Bind(
            "1. General",
            "Show Rivalry Streaks",
            true,
            "Track consecutive MVP / HARD CARRY level streaks and announce rivalries when streaks grow or get broken.");

        ShowBadgeRecap = Config.Bind(
            "1. General",
            "Show Badge Recap",
            true,
            "Post a run-wide earned title recap line for each player after the leaderboard.");

        SaveYearlyHistory = Config.Bind(
            "1. General",
            "Save Yearly History",
            true,
            "Save cumulative yearly steps, KDA, dead time, revives, and earned badges to BepInEx/config/SquadBoard_History/yearly_<YYYY>.json.");

        GenerateYearlyRecapHtml = Config.Bind(
            "1. General",
            "Generate Yearly Recap HTML",
            true,
            "Automatically generate a Wrapped-style dark-mode HTML recap page (Recap_<YYYY>.html) after every completed level.");

        MirrorRecapToDocuments = Config.Bind(
            "1. General",
            "Mirror Recap To Documents",
            true,
            "Also save an easy-to-find copy of Recap_<YYYY>.html inside your Windows Documents\\REPO_SquadBoard\\ folder.");

        StepsPerMeter = Config.Bind(
            "2. Tracking",
            "Steps Per Meter",
            1.35f,
            new ConfigDescription("How many steps equal 1 meter of horizontal movement.", new AcceptableValueRange<float>(0.5f, 5.0f)));

        SprintSpeedThreshold = Config.Bind(
            "2. Tracking",
            "Sprint Speed Threshold",
            3.8f,
            new ConfigDescription("Fallback horizontal speed (m/s) counted as running if sprint flag is not set.", new AcceptableValueRange<float>(1.5f, 10.0f)));

        HudOffsetX = Config.Bind(
            "3. HUD",
            "HUD Offset X",
            0f,
            new ConfigDescription("Horizontal pixel offset from the top-right corner (negative moves left).", new AcceptableValueRange<float>(-1200f, 400f)));

        HudOffsetY = Config.Bind(
            "3. HUD",
            "HUD Offset Y",
            0f,
            new ConfigDescription("Vertical pixel offset from the top-right corner (positive moves down).", new AcceptableValueRange<float>(-200f, 800f)));

        HudScale = Config.Bind(
            "3. HUD",
            "HUD Scale",
            1.0f,
            new ConfigDescription("Scale multiplier for the local HUD panel.", new AcceptableValueRange<float>(0.6f, 2.0f)));
    }
}
