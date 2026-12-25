using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SoloSecondWind;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "local.solosecondwind";
    public const string PluginName = "SoloSecondWind";
    public const string PluginVersion = "2.1.0";

    internal static ManualLogSource Log = null!;
    internal static Plugin Instance = null!;

    // 1. Solo Second Wind
    internal static ConfigEntry<bool> Enabled = null!;
    internal static ConfigEntry<int> ReviveDelaySeconds = null!;
    internal static ConfigEntry<float> PostReviveInvincibleSec = null!;

    // 2. Co-op Last Man Standing
    internal static ConfigEntry<bool> EnableLastManStanding = null!;
    internal static ConfigEntry<bool> ShowLastManHud = null!;
    internal static ConfigEntry<int> LastManHealHP = null!;
    internal static ConfigEntry<float> LastManShieldSeconds = null!;
    internal static ConfigEntry<float> LastManDamageReduction = null!;
    internal static ConfigEntry<int> LastManRegenHP = null!;
    internal static ConfigEntry<float> LastManRegenIntervalSec = null!;
    internal static ConfigEntry<float> LastManHostSpeedMultiplier = null!;
    internal static ConfigEntry<float> LastManHostStaminaRegenPerSec = null!;

    private Harmony? _harmony;

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        BindConfig();

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll(typeof(Patches));

        Log.LogInfo($"{PluginName} v{PluginVersion} loaded (host-only Solo Second Wind + Co-op Last Man Standing).");
    }

    private void Update()
    {
        if (!Enabled.Value)
        {
            SoloReviveManager.CancelCountdown();
            LastManManager.Reset();
            return;
        }

        SoloReviveManager.Tick(Time.unscaledDeltaTime);
        LastManManager.Tick(Time.deltaTime);
    }

    private void OnGUI()
    {
        if (!Enabled.Value) return;
        ReviveHud.Draw();
        if (EnableLastManStanding.Value && ShowLastManHud.Value)
        {
            LastManHud.Draw();
        }
    }

    private void OnDestroy()
    {
        LastManManager.Reset();
        _harmony?.UnpatchSelf();
    }

    private void BindConfig()
    {
        Enabled = Config.Bind(
            "1. General",
            "Enabled",
            true,
            "Master on/off switch for SoloSecondWind (Solo auto-revive when PlayerCount <= 1, plus Co-op Last Man Standing when 1 survivor remains in multiplayer).");

        ReviveDelaySeconds = Config.Bind(
            "1. General",
            "Revive Delay (Seconds)",
            10,
            new ConfigDescription("Seconds to wait after dying solo before reviving once your head lands on the floor.", new AcceptableValueRange<int>(1, 300)));

        PostReviveInvincibleSec = Config.Bind(
            "1. General",
            "Post-Revive Invincibility (Seconds)",
            5.0f,
            new ConfigDescription("Seconds of invincibility and enemy stealth granted after reviving solo.", new AcceptableValueRange<float>(1.0f, 15.0f)));

        // 2. Co-op Last Man Standing
        EnableLastManStanding = Config.Bind(
            "2. Last Man Standing (Co-op)",
            "Enable Last Man Standing",
            true,
            "In multiplayer (2+ players), automatically empowers the sole remaining survivor until a teammate is revived or the level ends.");

        ShowLastManHud = Config.Bind(
            "2. Last Man Standing (Co-op)",
            "Show Last Man Standing HUD",
            false,
            "Show the legacy standalone LAST MAN STANDING banner (off by default when using unified HostHUD).");

        LastManHealHP = Config.Bind(
            "2. Last Man Standing (Co-op)",
            "Instant Clutch Heal (HP)",
            35,
            new ConfigDescription("Instant HP healed when you become the Last Man Standing (synced to vanilla teammates).", new AcceptableValueRange<int>(0, 100)));

        LastManShieldSeconds = Config.Bind(
            "2. Last Man Standing (Co-op)",
            "Activation Shield (Seconds)",
            2.0f,
            new ConfigDescription("Brief invincibility seconds right when Last Man Standing triggers.", new AcceptableValueRange<float>(0f, 8f)));

        LastManDamageReduction = Config.Bind(
            "2. Last Man Standing (Co-op)",
            "Damage Reduction",
            0.35f,
            new ConfigDescription("Fraction of incoming damage reduced while Last Man Standing (0.35 = 35% less damage; synced to vanilla teammates).", new AcceptableValueRange<float>(0f, 0.75f)));

        LastManRegenHP = Config.Bind(
            "2. Last Man Standing (Co-op)",
            "Ongoing Regen (HP)",
            2,
            new ConfigDescription("Quiet HP regeneration per tick while Last Man Standing (0 to disable).", new AcceptableValueRange<int>(0, 20)));

        LastManRegenIntervalSec = Config.Bind(
            "2. Last Man Standing (Co-op)",
            "Ongoing Regen Interval (Seconds)",
            3.0f,
            new ConfigDescription("Seconds between ongoing regen ticks while Last Man Standing.", new AcceptableValueRange<float>(1f, 15f)));

        LastManHostSpeedMultiplier = Config.Bind(
            "2. Last Man Standing (Co-op)",
            "Host Speed Multiplier",
            1.25f,
            new ConfigDescription("Move & sprint speed multiplier when the host is the Last Man Standing (1.25 = +25% speed).", new AcceptableValueRange<float>(1.0f, 1.75f)));

        LastManHostStaminaRegenPerSec = Config.Bind(
            "2. Last Man Standing (Co-op)",
            "Host Bonus Stamina Regen/Sec",
            12.0f,
            new ConfigDescription("Extra stamina regenerated per second when the host is the Last Man Standing.", new AcceptableValueRange<float>(0f, 40f)));
    }
}
