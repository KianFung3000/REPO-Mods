using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace RoundChaos;

public enum EventLanguage
{
    English,
    Chinese
}

public enum LevelEventType
{
    None,
    GoldRush,
    IroncladLoot,
    BountyHunt,
    OverchargedGear,
    Bloodlust,
    HighStakes,
    TitanBounty,
    Featherweight,
    JackpotValuable,
    CleanRunBonus,
    StunFestival,
    KnockbackChaos
}

public enum WorldEventType
{
    None,
    LowGravity,
    HeavyGravity,
    Poltergeist,
    Loudmouth,
    CampEject,
    HotPotato,
    RegenAura,
    FragileMonsters
}

public enum EscapePanicType
{
    None,
    AdrenalineEscape,
    CollapseTremors,
    ExpressEscape,
    ShockwaveBreak,
    ZeroGEscape
}

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "local.roundchaos";
    public const string PluginName = "RoundChaos";
    public const string PluginVersion = "1.3.1";

    internal static ManualLogSource Log = null!;
    internal static Plugin Instance = null!;

    // 1. General
    internal static ConfigEntry<bool> Enabled = null!;
    internal static ConfigEntry<EventLanguage> Language = null!;
    internal static ConfigEntry<bool> AnnounceInChat = null!;
    internal static ConfigEntry<bool> AnnounceOnTruckScreen = null!;
    internal static ConfigEntry<bool> ShowHud = null!;
    internal static ConfigEntry<KeyCode> ToggleHudKey = null!;

    // 2. Event Toggles (all 12)
    internal static ConfigEntry<bool> EnableGoldRush = null!;
    internal static ConfigEntry<bool> EnableIroncladLoot = null!;
    internal static ConfigEntry<bool> EnableBountyHunt = null!;
    internal static ConfigEntry<bool> EnableOverchargedGear = null!;
    internal static ConfigEntry<bool> EnableBloodlust = null!;
    internal static ConfigEntry<bool> EnableHighStakes = null!;
    internal static ConfigEntry<bool> EnableTitanBounty = null!;
    internal static ConfigEntry<bool> EnableFeatherweight = null!;
    internal static ConfigEntry<bool> EnableJackpotValuable = null!;
    internal static ConfigEntry<bool> EnableCleanRunBonus = null!;
    internal static ConfigEntry<bool> EnableStunFestival = null!;
    internal static ConfigEntry<bool> EnableKnockbackChaos = null!;

    // 2b. Simultaneous World/Map Event Toggles (Slot 2)
    internal static ConfigEntry<bool> EnableWorldEvents = null!;
    internal static ConfigEntry<bool> EnableLowGravity = null!;
    internal static ConfigEntry<bool> EnableHeavyGravity = null!;
    internal static ConfigEntry<bool> EnablePoltergeist = null!;
    internal static ConfigEntry<bool> EnableLoudmouth = null!;
    internal static ConfigEntry<bool> EnableCampEject = null!;
    internal static ConfigEntry<bool> EnableHotPotato = null!;
    internal static ConfigEntry<bool> EnableRegenAura = null!;
    internal static ConfigEntry<bool> EnableFragileMonsters = null!;

    // 2c. Final Extraction Panic Toggles (Slot 3)
    internal static ConfigEntry<bool> EnableEscapePanic = null!;
    internal static ConfigEntry<bool> EnableAdrenalineEscape = null!;
    internal static ConfigEntry<bool> EnableCollapseTremors = null!;
    internal static ConfigEntry<bool> EnableExpressEscape = null!;
    internal static ConfigEntry<bool> EnableShockwaveBreak = null!;
    internal static ConfigEntry<bool> EnableZeroGEscape = null!;

    // 2d. Most Wanted Bounty
    internal static ConfigEntry<bool> EnableMostWanted = null!;
    internal static ConfigEntry<float> MostWantedOrbMultiplier = null!;
    internal static ConfigEntry<float> MostWantedOrbProtectSec = null!;

    // 3. Tuning
    internal static ConfigEntry<float> GoldRushMultiplier = null!;
    internal static ConfigEntry<float> HighStakesValueMultiplier = null!;
    internal static ConfigEntry<float> HighStakesDamageMultiplier = null!;
    internal static ConfigEntry<int> BountySmallK = null!;
    internal static ConfigEntry<int> BountyMediumK = null!;
    internal static ConfigEntry<int> BountyHeavyK = null!;
    internal static ConfigEntry<float> TitanHpMultiplier = null!;
    internal static ConfigEntry<float> OverchargedDrainReduction = null!;
    internal static ConfigEntry<int> BloodlustHealHP = null!;
    internal static ConfigEntry<float> FeatherweightMassMultiplier = null!;
    internal static ConfigEntry<float> JackpotMultiplier = null!;
    internal static ConfigEntry<int> CleanRunBonusK = null!;
    internal static ConfigEntry<float> StunFestivalMultiplier = null!;
    internal static ConfigEntry<float> KnockbackChaosMultiplier = null!;
    internal static ConfigEntry<float> LowGravityMultiplier = null!;
    internal static ConfigEntry<float> HeavyGravityMultiplier = null!;
    internal static ConfigEntry<bool> StabilizeCartsInHeavyGravity = null!;
    internal static ConfigEntry<float> PoltergeistIntervalSec = null!;
    internal static ConfigEntry<float> LoudmouthIntervalSec = null!;
    internal static ConfigEntry<float> CampEjectSeconds = null!;
    internal static ConfigEntry<float> CampEjectForce = null!;
    internal static ConfigEntry<float> HotPotatoIntervalSec = null!;
    internal static ConfigEntry<float> HotPotatoFuseSec = null!;
    internal static ConfigEntry<int> RegenAuraHealHP = null!;
    internal static ConfigEntry<float> RegenAuraIntervalSec = null!;
    internal static ConfigEntry<float> FragileMonstersHpMultiplier = null!;
    internal static ConfigEntry<int> AdrenalineEscapeHealHP = null!;
    internal static ConfigEntry<int> AdrenalineEscapeKillBonusK = null!;
    internal static ConfigEntry<float> ExpressEscapeTimeLimitSec = null!;
    internal static ConfigEntry<int> ExpressEscapeBonusK = null!;
    internal static ConfigEntry<float> CollapseTremorIntervalSec = null!;
    internal static ConfigEntry<float> ShockwaveBreakStunSec = null!;
    internal static ConfigEntry<float> ZeroGEscapeGravityMultiplier = null!;

    // 4. HUD
    internal static ConfigEntry<float> HudOffsetX = null!;
    internal static ConfigEntry<float> HudOffsetY = null!;
    internal static ConfigEntry<float> HudScale = null!;

    private Harmony? _harmony;

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        BindConfig();

        _harmony = new Harmony(PluginGuid);
        _harmony.PatchAll(typeof(Patches));

        Log.LogInfo($"{PluginName} v{PluginVersion} loaded (100% host-only, 12 Chaos + 8 World + 5 Escape Panic + Most Wanted Bounty).");
    }

    private void OnDestroy()
    {
        MostWantedManager.Reset();
        _harmony?.UnpatchSelf();
    }

    private void Update()
    {
        if (!Enabled.Value) return;

        float dt = Time.deltaTime;
        EventManager.Tick(dt);
        MostWantedManager.Tick(dt);

        if (ToggleHudKey.Value != KeyCode.None && UnityInput.Current.GetKeyDown(ToggleHudKey.Value))
        {
            if (EventManager.CanToggleHud())
            {
                ShowHud.Value = !ShowHud.Value;
            }
        }
    }

    private void OnGUI()
    {
        if (!Enabled.Value || !ShowHud.Value) return;
        EventHud.Draw();
    }

    private void BindConfig()
    {
        Enabled = Config.Bind("1. General", "Enabled", true, "Enable or disable RoundChaos.");
        Language = Config.Bind("1. General", "Language", EventLanguage.English, "Language for chat announcements and local HUD (English or Chinese).");
        AnnounceInChat = Config.Bind("1. General", "Announce In Chat", false, "Also announce active events in vanilla chat (robot TTS). Off by default since Taxman Truck Screen already displays them quietly.");
        AnnounceOnTruckScreen = Config.Bind("1. General", "Announce On Truck Screen", true, "Also post active Slot 1 + Slot 2 modifiers onto the Truck TV screen as the Taxman at level start.");
        ShowHud = Config.Bind("1. General", "Show Local HUD", false, "Show the legacy standalone event banner (off by default when using unified HostHUD).");
        ToggleHudKey = Config.Bind("1. General", "Toggle HUD Key", KeyCode.F8, "Hotkey to toggle the local event banner on/off (None to disable).");

        EnableGoldRush = Config.Bind("2. Chaos Events", "Payday Frenzy", true, "Valuables are worth 1.5x more money.");
        EnableIroncladLoot = Config.Bind("2. Chaos Events", "Unbreakable Cargo", true, "Valuables take 0 impact damage.");
        EnableBountyHunt = Config.Bind("2. Chaos Events", "Headhunter", true, "Killing monsters pays bonus cash ($K) directly to team currency.");
        EnableOverchargedGear = Config.Bind("2. Chaos Events", "Turbo Battery", true, "Weapons & gear drain 50% less battery.");
        EnableBloodlust = Config.Bind("2. Chaos Events", "Vampire Mode", true, "Killing any monster heals +15 HP.");
        EnableHighStakes = Config.Bind("2. Chaos Events", "Double or Nothing", true, "Valuables are worth 2x, but take 1.5x impact damage.");
        EnableTitanBounty = Config.Bind("2. Chaos Events", "Boss Bounties", true, "Monsters have 1.5x HP, but pay 2x Headhunter cash.");
        EnableFeatherweight = Config.Bind("2. Chaos Events", "Feather Cargo", true, "Valuables are 50% lighter to carry.");
        EnableJackpotValuable = Config.Bind("2. Chaos Events", "Mega Jackpot", true, "One random valuable on the map is worth 5x its normal value.");
        EnableCleanRunBonus = Config.Bind("2. Chaos Events", "Flawless Bonus", true, "Finish the level with 0 team deaths for a bonus cash payout in the shop.");
        EnableStunFestival = Config.Bind("2. Chaos Events", "Stun Lock", true, "Weapon & impact stuns on monsters last 2x longer.");
        EnableKnockbackChaos = Config.Bind("2. Chaos Events", "Yeet Force", true, "Weapons launch monsters with 2x knockback force.");

        EnableWorldEvents = Config.Bind("2b. World Modifiers (Slot 2)", "Enable World Modifier Slot", true, "Roll a second simultaneous World/Map modifier every level alongside the main Chaos event.");
        EnableLowGravity = Config.Bind("2b. World Modifiers (Slot 2)", "Moon Gravity", true, "Reduces world physics gravity (default 60%), making objects, monsters, and tumbled players float.");
        EnableHeavyGravity = Config.Bind("2b. World Modifiers (Slot 2)", "Heavy Gravity", true, "Increases world physics gravity (default 140%), making objects slam down faster and feel heavy.");
        EnablePoltergeist = Config.Bind("2b. World Modifiers (Slot 2)", "Poltergeist", true, "Every ~20s, doors near players randomly swing/slam on their own or broken doors spookily snap back onto their hinges and fix themselves!");
        EnableLoudmouth = Config.Bind("2b. World Modifiers (Slot 2)", "Loudmouth", true, "Every 90s a random player shouts loudly in chat and alerts nearby monsters to their location.");
        EnableCampEject = Config.Bind("2b. World Modifiers (Slot 2)", "Camp Eject (Ragdoll Yeet)", true, "Staying in the same room for more than 300s (5 minutes) launches the camper into a ragdoll yeet!");
        EnableHotPotato = Config.Bind("2b. World Modifiers (Slot 2)", "Hot Potato (Co-op TTS)", true, "Co-op only (2+ players): a random player's robot announces a 15s bomb in live TTS — touch a teammate or monster to pass it, or get 0 HP ragdoll-yeeted!");
        EnableRegenAura = Config.Bind("2b. World Modifiers (Slot 2)", "Healing Pulse", true, "All living players slowly regenerate HP every few seconds.");
        EnableFragileMonsters = Config.Bind("2b. World Modifiers (Slot 2)", "Paper Monsters", true, "All monsters spawn with 35% less HP this level (never pairs with Boss Bounties).");

        EnableEscapePanic = Config.Bind("2c. Extraction Panic (Slot 3)", "Enable Final Extraction Panic", true, "Trigger an escape twist automatically when the final extraction completes.");
        EnableAdrenalineEscape = Config.Bind("2c. Extraction Panic (Slot 3)", "Adrenaline Escape", true, "Instant +25 HP team heal + $2K bonus cash per monster killed during the escape.");
        EnableCollapseTremors = Config.Bind("2c. Extraction Panic (Slot 3)", "Collapse Tremors", true, "Physical tremors rattle loose valuables, slam doors, and jostle monsters every ~5.5s during the escape.");
        EnableExpressEscape = Config.Bind("2c. Extraction Panic (Slot 3)", "Express Escape", true, "Get all living players back to the truck within 45s for a +$3K bonus!");
        EnableShockwaveBreak = Config.Bind("2c. Extraction Panic (Slot 3)", "Shockwave Break", true, "Final extraction blast stuns & knocks back active monsters across the map for a head start.");
        EnableZeroGEscape = Config.Bind("2c. Extraction Panic (Slot 3)", "Zero-G Escape", true, "Flips gravity to 35% Moon Gravity for the float-sprint back to the truck (skipped if Moon Gravity is already active).");

        EnableMostWanted = Config.Bind("2d. Most Wanted Bounty", "Enable Most Wanted Bounty", true, "Each level, the Taxman puts a Most Wanted bounty on 1 monster type present in the map. Killing it boosts its Soul Orb value and protects it from shattering.");
        MostWantedOrbMultiplier = Config.Bind("2d. Most Wanted Bounty", "Soul Orb Value Multiplier", 2.0f, new ConfigDescription("Dollar value multiplier for the Most Wanted monster's Soul Orb (default 2.0x).", new AcceptableValueRange<float>(1.25f, 5.0f)));
        MostWantedOrbProtectSec = Config.Bind("2d. Most Wanted Bounty", "Soul Orb Shatter Shield (Seconds)", 5.0f, new ConfigDescription("Seconds of shatter-protection granted to the Most Wanted Soul Orb on spawn (default 5s).", new AcceptableValueRange<float>(1.0f, 15.0f)));

        GoldRushMultiplier = Config.Bind("3. Tuning", "Gold Rush Value Multiplier", 1.5f, new ConfigDescription("Value multiplier during Gold Rush.", new AcceptableValueRange<float>(1.1f, 5.0f)));
        HighStakesValueMultiplier = Config.Bind("3. Tuning", "High Stakes Value Multiplier", 2.0f, new ConfigDescription("Value multiplier during High Stakes.", new AcceptableValueRange<float>(1.1f, 5.0f)));
        HighStakesDamageMultiplier = Config.Bind("3. Tuning", "High Stakes Damage Multiplier", 1.5f, new ConfigDescription("Impact damage multiplier during High Stakes.", new AcceptableValueRange<float>(1.0f, 4.0f)));
        BountySmallK = Config.Bind("3. Tuning", "Bounty Small Enemy ($K)", 1, new ConfigDescription("Cash ($K) paid for Difficulty 1 enemy kill.", new AcceptableValueRange<int>(1, 20)));
        BountyMediumK = Config.Bind("3. Tuning", "Bounty Medium Enemy ($K)", 2, new ConfigDescription("Cash ($K) paid for Difficulty 2 enemy kill.", new AcceptableValueRange<int>(1, 50)));
        BountyHeavyK = Config.Bind("3. Tuning", "Bounty Heavy Enemy ($K)", 4, new ConfigDescription("Cash ($K) paid for Difficulty 3 enemy kill.", new AcceptableValueRange<int>(1, 100)));
        TitanHpMultiplier = Config.Bind("3. Tuning", "Titan Bounty Enemy HP Multiplier", 1.5f, new ConfigDescription("Enemy HP multiplier during Titan Bounty.", new AcceptableValueRange<float>(1.1f, 4.0f)));
        OverchargedDrainReduction = Config.Bind("3. Tuning", "Overcharged Battery Drain Reduction", 0.50f, new ConfigDescription("Fraction of battery drain refunded during Overcharged Gear (0.50 = 50% less drain).", new AcceptableValueRange<float>(0.1f, 0.95f)));
        BloodlustHealHP = Config.Bind("3. Tuning", "Bloodlust Heal On Kill (HP)", 15, new ConfigDescription("HP healed on monster kill during Bloodlust.", new AcceptableValueRange<int>(1, 100)));
        FeatherweightMassMultiplier = Config.Bind("3. Tuning", "Featherweight Mass Multiplier", 0.50f, new ConfigDescription("Valuable mass multiplier during Featherweight (0.50 = 50% lighter).", new AcceptableValueRange<float>(0.1f, 0.9f)));
        JackpotMultiplier = Config.Bind("3. Tuning", "Jackpot Valuable Multiplier", 5.0f, new ConfigDescription("Value multiplier for the single Jackpot valuable.", new AcceptableValueRange<float>(2.0f, 15.0f)));
        CleanRunBonusK = Config.Bind("3. Tuning", "Clean Run Bonus ($K)", 3, new ConfigDescription("Bonus cash ($K) awarded in the shop for finishing with 0 deaths.", new AcceptableValueRange<int>(1, 50)));
        StunFestivalMultiplier = Config.Bind("3. Tuning", "Stun Festival Multiplier", 2.0f, new ConfigDescription("Stun duration multiplier during Stun Festival.", new AcceptableValueRange<float>(1.1f, 5.0f)));
        KnockbackChaosMultiplier = Config.Bind("3. Tuning", "Knockback Chaos Multiplier", 2.0f, new ConfigDescription("Enemy knockback force multiplier during Knockback Chaos.", new AcceptableValueRange<float>(1.1f, 5.0f)));
        LowGravityMultiplier = Config.Bind("3. Tuning", "Moon Gravity Multiplier", 0.60f, new ConfigDescription("Physics.gravity multiplier during Moon Gravity (0.60 = 60% normal gravity).", new AcceptableValueRange<float>(0.15f, 0.85f)));
        HeavyGravityMultiplier = Config.Bind("3. Tuning", "Heavy Gravity Multiplier", 1.40f, new ConfigDescription("Physics.gravity multiplier during Heavy Gravity (1.40 = 140% normal gravity).", new AcceptableValueRange<float>(1.1f, 3.0f)));
        StabilizeCartsInHeavyGravity = Config.Bind("3. Tuning", "Stabilize Carts In Heavy Gravity", true, "Compensates extra downward gravity on actively pulled carts and their cargo during Heavy Gravity so sprinting stays smooth without snapping out of your grab.");
        PoltergeistIntervalSec = Config.Bind("3. Tuning", "Poltergeist Door Interval (Seconds)", 20.0f, new ConfigDescription("Average seconds between haunted door slams/repairs during Poltergeist.", new AcceptableValueRange<float>(2.0f, 60.0f)));
        LoudmouthIntervalSec = Config.Bind("3. Tuning", "Loudmouth Shout Interval (Seconds)", 90.0f, new ConfigDescription("Seconds between involuntary loud shouts during Loudmouth (default 90s).", new AcceptableValueRange<float>(10.0f, 300.0f)));
        CampEjectSeconds = Config.Bind("3. Tuning", "Camp Eject Time Limit (Seconds)", 300.0f, new ConfigDescription("Seconds allowed in the same room before getting ragdoll-yeeted during Camp Eject (default 300s = 5 minutes).", new AcceptableValueRange<float>(15.0f, 600.0f)));
        CampEjectForce = Config.Bind("3. Tuning", "Camp Eject Yeet Force", 14.0f, new ConfigDescription("Launch impulse applied when ragdoll-yeeting a camper.", new AcceptableValueRange<float>(5.0f, 35.0f)));
        HotPotatoIntervalSec = Config.Bind("3. Tuning", "Hot Potato Cooldown (Seconds)", 300.0f, new ConfigDescription("Seconds between Hot Potato rounds (default 300s = 5 minutes).", new AcceptableValueRange<float>(15.0f, 600.0f)));
        HotPotatoFuseSec = Config.Bind("3. Tuning", "Hot Potato Fuse (Seconds)", 15.0f, new ConfigDescription("Countdown seconds before Hot Potato triggers a 0 HP ragdoll yeet.", new AcceptableValueRange<float>(8.0f, 30.0f)));
        RegenAuraHealHP = Config.Bind("3. Tuning", "Regen Aura Heal (HP)", 2, new ConfigDescription("HP healed per tick for all living players during Regen Aura.", new AcceptableValueRange<int>(1, 20)));
        RegenAuraIntervalSec = Config.Bind("3. Tuning", "Regen Aura Interval (Seconds)", 3.0f, new ConfigDescription("Seconds between Regen Aura heal ticks.", new AcceptableValueRange<float>(1.0f, 15.0f)));
        FragileMonstersHpMultiplier = Config.Bind("3. Tuning", "Fragile Monsters HP Multiplier", 0.65f, new ConfigDescription("Enemy HP multiplier during Fragile Monsters (0.65 = 35% less HP).", new AcceptableValueRange<float>(0.25f, 0.9f)));
        AdrenalineEscapeHealHP = Config.Bind("3. Tuning", "Adrenaline Escape Heal (HP)", 25, new ConfigDescription("Instant team heal when Adrenaline Escape triggers.", new AcceptableValueRange<int>(5, 100)));
        AdrenalineEscapeKillBonusK = Config.Bind("3. Tuning", "Adrenaline Escape Kill Bonus ($K)", 2, new ConfigDescription("Bonus cash ($K) per monster kill during Adrenaline Escape.", new AcceptableValueRange<int>(1, 20)));
        ExpressEscapeTimeLimitSec = Config.Bind("3. Tuning", "Express Escape Time Limit (Seconds)", 45.0f, new ConfigDescription("Seconds after final extraction to reach the truck for the Express Escape bonus.", new AcceptableValueRange<float>(15.0f, 120.0f)));
        ExpressEscapeBonusK = Config.Bind("3. Tuning", "Express Escape Bonus ($K)", 3, new ConfigDescription("Bonus cash ($K) paid for beating the Express Escape timer.", new AcceptableValueRange<int>(1, 50)));
        CollapseTremorIntervalSec = Config.Bind("3. Tuning", "Collapse Tremor Interval (Seconds)", 5.5f, new ConfigDescription("Seconds between physical map tremors during Collapse Tremors.", new AcceptableValueRange<float>(2.5f, 15.0f)));
        ShockwaveBreakStunSec = Config.Bind("3. Tuning", "Shockwave Break Stun (Seconds)", 6.0f, new ConfigDescription("Stun duration applied to active monsters when Shockwave Break triggers.", new AcceptableValueRange<float>(2.0f, 15.0f)));
        ZeroGEscapeGravityMultiplier = Config.Bind("3. Tuning", "Zero-G Escape Gravity Multiplier", 0.35f, new ConfigDescription("Physics.gravity multiplier during Zero-G Escape (0.35 = 35% gravity).", new AcceptableValueRange<float>(0.15f, 0.75f)));

        HudOffsetX = Config.Bind("4. HUD", "HUD Offset X", 0f, new ConfigDescription("Horizontal pixel offset from top-center.", new AcceptableValueRange<float>(-1000f, 1000f)));
        HudOffsetY = Config.Bind("4. HUD", "HUD Offset Y", 0f, new ConfigDescription("Vertical pixel offset from top-center.", new AcceptableValueRange<float>(-200f, 800f)));
        HudScale = Config.Bind("4. HUD", "HUD Scale", 1.0f, new ConfigDescription("Scale multiplier for the local event banner.", new AcceptableValueRange<float>(0.6f, 2.0f)));
    }
}
