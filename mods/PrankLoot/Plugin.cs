using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace PrankLoot;

public enum PrankType
{
    AmbushBonk,
    LeadBrick,
    RunawayHopper,
    BeybladeSpin,
    DelayedAmbush,
    ArmedValuable
}

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "local.prankloot";
    public const string PluginName = "PrankLoot";
    public const string PluginVersion = "1.0.0";

    internal static ManualLogSource Log = null!;
    internal static Plugin Instance = null!;

    // 1. General
    internal static ConfigEntry<bool> Enabled = null!;
    internal static ConfigEntry<int> MinPranksPerLevel = null!;
    internal static ConfigEntry<int> MaxPranksPerLevel = null!;

    // 2. Prank Types
    internal static ConfigEntry<bool> EnableAmbushBonk = null!;
    internal static ConfigEntry<bool> EnableLeadBrick = null!;
    internal static ConfigEntry<bool> EnableRunawayHopper = null!;
    internal static ConfigEntry<bool> EnableBeybladeSpin = null!;
    internal static ConfigEntry<bool> EnableDelayedAmbush = null!;
    internal static ConfigEntry<bool> EnableArmedValuable = null!;

    // 3. Physics & Tuning
    internal static ConfigEntry<float> MinLaunchForce = null!;
    internal static ConfigEntry<float> MaxLaunchForce = null!;
    internal static ConfigEntry<float> MinTumbleSeconds = null!;
    internal static ConfigEntry<float> MaxTumbleSeconds = null!;
    internal static ConfigEntry<float> ReturnDurationSeconds = null!;
    internal static ConfigEntry<int> ArmedValuableDamage = null!;
    internal static ConfigEntry<float> LeadBrickMultiplier = null!;
    internal static ConfigEntry<float> LeadBrickDurationSeconds = null!;
    internal static ConfigEntry<float> RunawayDurationSeconds = null!;
    internal static ConfigEntry<float> BeybladeDurationSeconds = null!;
    internal static ConfigEntry<float> DelayedMinSeconds = null!;
    internal static ConfigEntry<float> DelayedMaxSeconds = null!;

    private Harmony? _harmony;

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        BindConfig();

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll(typeof(Patches));

        Log.LogInfo($"{PluginName} v{PluginVersion} loaded (100% host-only, 6 prank valuable types).");
    }

    private void Update()
    {
        PrankManager.Tick(Time.deltaTime);
    }

    private void OnDestroy()
    {
        PrankManager.Reset();
        _harmony?.UnpatchSelf();
    }

    private void BindConfig()
    {
        Enabled = Config.Bind(
            "1. General",
            "Enabled",
            true,
            "Enable or disable PrankLoot.");

        MinPranksPerLevel = Config.Bind(
            "1. General",
            "Min Prank Valuables Per Level",
            1,
            new ConfigDescription("Minimum number of randomly chosen prank valuables hidden in each level (capped at half the valuables in the map).", new AcceptableValueRange<int>(0, 10)));

        MaxPranksPerLevel = Config.Bind(
            "1. General",
            "Max Prank Valuables Per Level",
            2,
            new ConfigDescription("Maximum number of randomly chosen prank valuables hidden in each level (capped at half the valuables in the map).", new AcceptableValueRange<int>(1, 15)));

        // 2. Prank Types
        EnableAmbushBonk = Config.Bind(
            "2. Prank Types",
            "Ambush Bonk (0 HP)",
            true,
            "On first lift, visibly lunges into the player, launches them in a random direction with random force (0 HP), and glides back to its original spot.");

        EnableLeadBrick = Config.Bind(
            "2. Prank Types",
            "Lead Brick (0 HP)",
            true,
            "On first lift, suddenly turns 10x heavier for 3 seconds like a solid lead brick, then snaps back to normal weight.");

        EnableRunawayHopper = Config.Bind(
            "2. Prank Types",
            "Runaway Hopper (0 HP)",
            true,
            "On first lift, breaks free and hops frantically away from you around the room for 4 seconds (break-protected), then calms down.");

        EnableBeybladeSpin = Config.Bind(
            "2. Prank Types",
            "Beyblade Spin (0 HP)",
            true,
            "On first lift, spins wildly like a power drill in your grip for 3 seconds (break-protected), then calmly stops.");

        EnableDelayedAmbush = Config.Bind(
            "2. Prank Types",
            "Delayed Ambush (0 HP)",
            true,
            "Acts 100% normal on first lift so you relax, then 5-8 seconds later suddenly bonks and launches you!");

        EnableArmedValuable = Config.Bind(
            "2. Prank Types",
            "Armed Valuable Gunshot (10 HP)",
            true,
            "On first lift, briefly locks onto you like the Blind Huntsman and fires a surprise gunshot (default 10 HP damage + knockback + recoil + alerts nearby monsters), then glides back to its spot.");

        // 3. Physics & Tuning
        MinLaunchForce = Config.Bind(
            "3. Physics & Tuning",
            "Min Random Launch Force",
            10.0f,
            new ConfigDescription("Minimum random impulse strength for Ambush Bonk & Delayed Ambush (0 HP damage).", new AcceptableValueRange<float>(4.0f, 30.0f)));

        MaxLaunchForce = Config.Bind(
            "3. Physics & Tuning",
            "Max Random Launch Force",
            24.0f,
            new ConfigDescription("Maximum random impulse strength for Ambush Bonk & Delayed Ambush (0 HP damage).", new AcceptableValueRange<float>(6.0f, 45.0f)));

        MinTumbleSeconds = Config.Bind(
            "3. Physics & Tuning",
            "Min Ragdoll Duration (Seconds)",
            1.5f,
            new ConfigDescription("Minimum ragdoll tumble duration after getting launched.", new AcceptableValueRange<float>(0.5f, 5.0f)));

        MaxTumbleSeconds = Config.Bind(
            "3. Physics & Tuning",
            "Max Ragdoll Duration (Seconds)",
            2.8f,
            new ConfigDescription("Maximum ragdoll tumble duration after getting launched.", new AcceptableValueRange<float>(0.8f, 6.0f)));

        ReturnDurationSeconds = Config.Bind(
            "3. Physics & Tuning",
            "Item Return Duration (Seconds)",
            0.55f,
            new ConfigDescription("How long a bonk/gunshot prank valuable takes to glide back to its original spot.", new AcceptableValueRange<float>(0.15f, 2.0f)));

        ArmedValuableDamage = Config.Bind(
            "3. Physics & Tuning",
            "Armed Valuable Gunshot Damage (HP)",
            10,
            new ConfigDescription("HP damage dealt by an Armed Valuable surprise gunshot (default 10 HP).", new AcceptableValueRange<int>(0, 50)));

        LeadBrickMultiplier = Config.Bind(
            "3. Physics & Tuning",
            "Lead Brick Mass Multiplier",
            10.0f,
            new ConfigDescription("Mass multiplier during Lead Brick prank (10 = 10x heavier).", new AcceptableValueRange<float>(3.0f, 25.0f)));

        LeadBrickDurationSeconds = Config.Bind(
            "3. Physics & Tuning",
            "Lead Brick Duration (Seconds)",
            3.0f,
            new ConfigDescription("How many seconds Lead Brick stays ultra-heavy.", new AcceptableValueRange<float>(1.0f, 8.0f)));

        RunawayDurationSeconds = Config.Bind(
            "3. Physics & Tuning",
            "Runaway Hopper Duration (Seconds)",
            4.0f,
            new ConfigDescription("How many seconds Runaway Hopper bounces away before calming down.", new AcceptableValueRange<float>(1.5f, 10.0f)));

        BeybladeDurationSeconds = Config.Bind(
            "3. Physics & Tuning",
            "Beyblade Spin Duration (Seconds)",
            3.0f,
            new ConfigDescription("How many seconds Beyblade Spin thrashes wildly in your grip.", new AcceptableValueRange<float>(1.0f, 8.0f)));

        DelayedMinSeconds = Config.Bind(
            "3. Physics & Tuning",
            "Delayed Ambush Min Fuse (Seconds)",
            5.0f,
            new ConfigDescription("Minimum delay after first lift before Delayed Ambush strikes.", new AcceptableValueRange<float>(2.0f, 15.0f)));

        DelayedMaxSeconds = Config.Bind(
            "3. Physics & Tuning",
            "Delayed Ambush Max Fuse (Seconds)",
            8.0f,
            new ConfigDescription("Maximum delay after first lift before Delayed Ambush strikes.", new AcceptableValueRange<float>(3.0f, 20.0f)));
    }
}
