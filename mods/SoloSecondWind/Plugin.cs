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
    public const string PluginVersion = "2.0.1";

    internal static ManualLogSource Log = null!;
    internal static Plugin Instance = null!;

    // 1. General
    internal static ConfigEntry<bool> Enabled = null!;
    internal static ConfigEntry<int> ReviveDelaySeconds = null!;
    internal static ConfigEntry<float> PostReviveInvincibleSec = null!;

    private Harmony? _harmony;

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        BindConfig();

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll(typeof(Patches));

        Log.LogInfo($"{PluginName} v{PluginVersion} loaded (100% standalone host-only solo auto-revive).");
    }

    private void Update()
    {
        if (!Enabled.Value)
        {
            SoloReviveManager.CancelCountdown();
            return;
        }

        SoloReviveManager.Tick(Time.unscaledDeltaTime);
    }

    private void OnGUI()
    {
        if (!Enabled.Value) return;
        ReviveHud.Draw();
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
            "Enable standalone solo auto-revive countdown (unlimited revives, full Max HP). Automatically activates only when you are alone (PlayerCount <= 1, including solo on a multiplayer lobby) and turns off when friends join.");

        ReviveDelaySeconds = Config.Bind(
            "1. General",
            "Revive Delay (Seconds)",
            10,
            new ConfigDescription("Seconds to wait after dying solo before reviving once your head lands on the floor.", new AcceptableValueRange<int>(1, 300)));

        PostReviveInvincibleSec = Config.Bind(
            "1. General",
            "Post-Revive Invincibility (Seconds)",
            5.0f,
            new ConfigDescription("Seconds of invincibility and enemy stealth granted after reviving so monsters do not immediately insta-kill you.", new AcceptableValueRange<float>(1.0f, 15.0f)));
    }
}
