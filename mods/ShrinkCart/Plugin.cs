using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ShrinkCart;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "local.shrinkcart";
    public const string PluginName = "ShrinkCart";
    public const string PluginVersion = "1.2.0";

    internal static ManualLogSource Log = null!;
    internal static Plugin Instance = null!;

    // 1. General
    internal static ConfigEntry<bool> Enabled = null!;
    internal static ConfigEntry<float> ShrinkScale = null!;
    internal static ConfigEntry<float> SmoothSpeed = null!;
    internal static ConfigEntry<float> OutOfCartGraceSeconds = null!;
    internal static ConfigEntry<bool> SilenceCartCollisionSounds = null!;
    internal static ConfigEntry<bool> ShrinkInSmallCarts = null!;

    // 2. Filter Rules
    internal static ConfigEntry<bool> ShrinkValuables = null!;
    internal static ConfigEntry<bool> ShrinkOtherItems = null!;
    internal static ConfigEntry<bool> ExcludeAllWeapons = null!;
    internal static ConfigEntry<bool> RestoreWhenGrabbed = null!;

    // 3. Cart Sprint Sync
    internal static ConfigEntry<bool> EnableCartSprintSync = null!;
    internal static ConfigEntry<float> CartSprintCatchupMultiplier = null!;
    internal static ConfigEntry<float> CartSprintMaxSpeed = null!;

    private Harmony? _harmony;

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        BindConfig();

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll(typeof(Patches));

        Log.LogInfo($"{PluginName} v{PluginVersion} loaded (100% host-only, null-safe cart shrinker + CartSprintSync).");
    }

    private void Update()
    {
        ShrinkManager.Tick(Time.deltaTime);
    }

    private void OnDestroy()
    {
        ShrinkManager.RestoreAllAndClear();
        _harmony?.UnpatchSelf();
    }

    private void BindConfig()
    {
        Enabled = Config.Bind(
            "1. General",
            "Enabled",
            true,
            "Enable or disable ShrinkCart (automatically restores any shrunk items when turned off).");

        ShrinkScale = Config.Bind(
            "1. General",
            "Cart Scale Multiplier",
            0.35f,
            new ConfigDescription("Scale applied to eligible items inside a cart (0.35 = 35% of original size).", new AcceptableValueRange<float>(0.15f, 0.85f)));

        SmoothSpeed = Config.Bind(
            "1. General",
            "Transition Speed",
            10.0f,
            new ConfigDescription("How fast items smoothly shrink and restore (higher = faster, 0 = instant).", new AcceptableValueRange<float>(0f, 30f)));

        OutOfCartGraceSeconds = Config.Bind(
            "1. General",
            "Out-Of-Cart Grace (Seconds)",
            2.5f,
            new ConfigDescription("Seconds an item stays shrunk after leaving the cart so accidental bumps/slips don't immediately make it balloon back up.", new AcceptableValueRange<float>(0.5f, 10.0f)));

        SilenceCartCollisionSounds = Config.Bind(
            "1. General",
            "Silence Cart Collision Sounds",
            true,
            "Suppresses phantom collision/clinking sounds on shrunk items in carts and prevents resize jitter from chipping valuable durability.");

        ShrinkInSmallCarts = Config.Bind(
            "1. General",
            "Shrink In Pocket Carts",
            true,
            "Also shrink eligible items placed inside Small / Pocket Carts.");

        ShrinkValuables = Config.Bind(
            "2. Filters",
            "Shrink Valuables",
            true,
            "Shrink valuables placed inside carts (always excludes monsters, players, death heads, carts, lasers, and cannons).");

        ShrinkOtherItems = Config.Bind(
            "2. Filters",
            "Shrink Non-Valuable Items",
            true,
            "Also shrink utility items (health packs, upgrades, grenades, crystals, etc.) inside carts.");

        ExcludeAllWeapons = Config.Bind(
            "2. Filters",
            "Exclude All Weapons (Guns & Melee)",
            false,
            "If true, keeps all guns and melee weapons at full size inside carts (lasers and cannons are always excluded).");

        RestoreWhenGrabbed = Config.Bind(
            "2. Filters",
            "Restore Size While Held",
            false,
            "If true, items immediately grow back to full size the moment a player grabs them out of the cart.");

        EnableCartSprintSync = Config.Bind(
            "3. Cart Sprint Sync",
            "Enable Cart Sprint Sync",
            true,
            "Raises the cart's hardcoded vanilla 5.0 m/s speed cap while a sprinting player pulls it so the cart keeps up with Sprint Speed upgrades and stops snapping out of your grab.");

        CartSprintCatchupMultiplier = Config.Bind(
            "3. Cart Sprint Sync",
            "Sprint Catch-Up Multiplier",
            1.08f,
            new ConfigDescription("Cart target speed multiplier relative to the sprinting player's horizontal speed (1.08 = 8% catch-up headroom).", new AcceptableValueRange<float>(1.00f, 1.40f)));

        CartSprintMaxSpeed = Config.Bind(
            "3. Cart Sprint Sync",
            "Max Cart Sprint Speed",
            14.0f,
            new ConfigDescription("Safety speed ceiling (m/s) for sprint-synced carts so extreme speed upgrade stacks stay controllable.", new AcceptableValueRange<float>(6.0f, 25.0f)));
    }
}
