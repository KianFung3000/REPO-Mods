using HarmonyLib;
using UnityEngine;

namespace RoundChaos;

internal static class Patches
{
    private static readonly AccessTools.FieldRef<ValuableObject, float> DollarCurrentField =
        AccessTools.FieldRefAccess<ValuableObject, float>("dollarValueCurrent");
    private static readonly AccessTools.FieldRef<ValuableObject, float> DollarOriginalField =
        AccessTools.FieldRefAccess<ValuableObject, float>("dollarValueOriginal");

    private static readonly AccessTools.FieldRef<ItemGun, ItemBattery> GunBatteryField =
        AccessTools.FieldRefAccess<ItemGun, ItemBattery>("itemBattery");
    private static readonly AccessTools.FieldRef<ItemMelee, ItemBattery> MeleeBatteryField =
        AccessTools.FieldRefAccess<ItemMelee, ItemBattery>("itemBattery");
    private static readonly AccessTools.FieldRef<ItemMelee, PlayerAvatar> MeleePlayerAvatarField =
        AccessTools.FieldRefAccess<ItemMelee, PlayerAvatar>("playerAvatar");
    private static readonly AccessTools.FieldRef<ItemMelee, PhysGrabObject> MeleePhysGrabField =
        AccessTools.FieldRefAccess<ItemMelee, PhysGrabObject>("physGrabObject");

    private static readonly AccessTools.FieldRef<HurtCollider, PlayerAvatar> HurtPlayerCausingField =
        AccessTools.FieldRefAccess<HurtCollider, PlayerAvatar>("playerCausingHurt");
    private static readonly AccessTools.FieldRef<HurtCollider, PhysGrabObject> HurtParentPhysGrabField =
        AccessTools.FieldRefAccess<HurtCollider, PhysGrabObject>("parentPhysGrabObject");
    private static readonly AccessTools.FieldRef<PhysGrabObject, PlayerAvatar> PhysGrabLastPlayerField =
        AccessTools.FieldRefAccess<PhysGrabObject, PlayerAvatar>("lastPlayerGrabbing");

    private static readonly AccessTools.FieldRef<Enemy, bool> EnemyHasHealthField =
        AccessTools.FieldRefAccess<Enemy, bool>("HasHealth");
    private static readonly AccessTools.FieldRef<EnemyHealth, Enemy> EnemyHealthEnemyField =
        AccessTools.FieldRefAccess<EnemyHealth, Enemy>("enemy");
    private static readonly AccessTools.FieldRef<EnemyHealth, bool> EnemyHealthDeadField =
        AccessTools.FieldRefAccess<EnemyHealth, bool>("dead");
    private static readonly AccessTools.FieldRef<EnemyHealth, int> EnemyHealthCurrentField =
        AccessTools.FieldRefAccess<EnemyHealth, int>("healthCurrent");

    private static readonly AccessTools.FieldRef<PhysGrabCart, Rigidbody> CartRbField =
        AccessTools.FieldRefAccess<PhysGrabCart, Rigidbody>("rb");
    private static readonly AccessTools.FieldRef<PhysGrabCart, bool> CartBeingPulledField =
        AccessTools.FieldRefAccess<PhysGrabCart, bool>("cartBeingPulled");
    private static readonly AccessTools.FieldRef<PhysGrabCart, System.Collections.Generic.List<PhysGrabObject>> CartItemsField =
        AccessTools.FieldRefAccess<PhysGrabCart, System.Collections.Generic.List<PhysGrabObject>>("itemsInCart");

    // ------------------------------------------------------------------
    // 1. Roll event right as host begins generating valuables for a level
    // ------------------------------------------------------------------
    [HarmonyPatch(typeof(ValuableDirector), "SetupHost")]
    [HarmonyPrefix]
    private static void ValuableDirector_SetupHost_Prefix()
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (SemiFunc.RunIsLevel())
        {
            EventManager.RollEventForNewLevel();
        }
    }

    // ------------------------------------------------------------------
    // 2. Gold Rush, High Stakes (value), and Featherweight (mass)
    // ------------------------------------------------------------------
    [HarmonyPatch(typeof(ValuableObject), "DollarValueSetLogic")]
    [HarmonyPostfix]
    private static void ValuableObject_DollarValueSetLogic_Postfix(ValuableObject __instance)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null) return;

        var evt = EventManager.CurrentEvent;
        if (evt == LevelEventType.GoldRush || evt == LevelEventType.HighStakes)
        {
            float mult = evt == LevelEventType.GoldRush
                ? Plugin.GoldRushMultiplier.Value
                : Plugin.HighStakesValueMultiplier.Value;

            float newVal = Mathf.Round((DollarOriginalField(__instance) * mult) / 100f) * 100f;
            if (newVal < 100f) newVal = 100f;
            DollarOriginalField(__instance) = newVal;
            DollarCurrentField(__instance) = newVal;
        }

        if (evt == LevelEventType.Featherweight)
        {
            var pgo = __instance.GetComponent<PhysGrabObject>();
            if (pgo != null)
            {
                pgo.massOriginal = Mathf.Max(0.1f, pgo.massOriginal * Plugin.FeatherweightMassMultiplier.Value);
                if (pgo.rb != null)
                {
                    pgo.rb.mass = pgo.massOriginal;
                }
            }
        }
    }

    // ------------------------------------------------------------------
    // 3. Ironclad Loot (0 damage) & High Stakes (1.5x impact damage)
    // ------------------------------------------------------------------
    [HarmonyPatch(typeof(PhysGrabObjectImpactDetector), "Break")]
    [HarmonyPrefix]
    private static bool ImpactDetector_Break_Prefix(PhysGrabObjectImpactDetector __instance, ref float valueLost)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return true;
        if (__instance == null) return true;

        // Protect Most Wanted Soul Orb during its spawn shatter-shield
        if (MostWantedManager.IsProtected(__instance))
        {
            return false;
        }

        // Only apply to valuables
        if (__instance.GetComponent<ValuableObject>() == null) return true;

        var evt = EventManager.CurrentEvent;
        if (evt == LevelEventType.IroncladLoot)
        {
            return false; // Completely prevent breaking & value loss
        }

        if (evt == LevelEventType.HighStakes)
        {
            valueLost *= Plugin.HighStakesDamageMultiplier.Value;
        }

        return true;
    }

    // ------------------------------------------------------------------
    // 4. Titan Bounty (1.5x Enemy HP) & Fragile Monsters (0.65x Enemy HP)
    // ------------------------------------------------------------------
    [HarmonyPatch(typeof(EnemyHealth), "Awake")]
    [HarmonyPostfix]
    private static void EnemyHealth_Awake_Postfix(EnemyHealth __instance)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null) return;

        float mult = 1f;
        if (EventManager.CurrentEvent == LevelEventType.TitanBounty)
            mult = Plugin.TitanHpMultiplier.Value;
        else if (EventManager.CurrentWorldEvent == WorldEventType.FragileMonsters)
            mult = Plugin.FragileMonstersHpMultiplier.Value;

        if (!Mathf.Approximately(mult, 1f))
        {
            int scaled = Mathf.Max(1, Mathf.RoundToInt(__instance.health * mult));
            __instance.health = scaled;
            EnemyHealthCurrentField(__instance) = scaled;
        }
    }

    // ------------------------------------------------------------------
    // 5. Overcharged Gear (-50% battery drain on guns, melee, & general gear)
    // ------------------------------------------------------------------
    [HarmonyPatch(typeof(ItemGun), nameof(ItemGun.ShootRPC))]
    [HarmonyPrefix]
    private static void ItemGun_ShootRPC_Prefix(ItemGun __instance, out float __state)
    {
        __state = -1f;
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (EventManager.CurrentEvent != LevelEventType.OverchargedGear) return;
        var bat = GunBatteryField(__instance);
        if (bat != null) __state = bat.batteryLife;
    }

    [HarmonyPatch(typeof(ItemGun), nameof(ItemGun.ShootRPC))]
    [HarmonyPostfix]
    private static void ItemGun_ShootRPC_Postfix(ItemGun __instance, float __state)
    {
        if (__state < 0f || EventManager.CurrentEvent != LevelEventType.OverchargedGear) return;
        var bat = GunBatteryField(__instance);
        if (bat != null) RefundOvercharged(bat, __state);
    }

    [HarmonyPatch(typeof(ItemMelee), nameof(ItemMelee.SwingHitRPC))]
    [HarmonyPrefix]
    private static void ItemMelee_SwingHitRPC_Prefix(ItemMelee __instance, out float __state)
    {
        __state = -1f;
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (EventManager.CurrentEvent != LevelEventType.OverchargedGear) return;
        var bat = MeleeBatteryField(__instance);
        if (bat != null) __state = bat.batteryLife;
    }

    [HarmonyPatch(typeof(ItemMelee), nameof(ItemMelee.SwingHitRPC))]
    [HarmonyPostfix]
    private static void ItemMelee_SwingHitRPC_Postfix(ItemMelee __instance, float __state)
    {
        if (__state < 0f || EventManager.CurrentEvent != LevelEventType.OverchargedGear) return;
        var bat = MeleeBatteryField(__instance);
        if (bat != null) RefundOvercharged(bat, __state);
    }

    [HarmonyPatch(typeof(ItemMelee), nameof(ItemMelee.EnemyOrPVPSwingHitRPC))]
    [HarmonyPrefix]
    private static void ItemMelee_EnemyOrPVP_Prefix(ItemMelee __instance, out float __state)
    {
        __state = -1f;
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (EventManager.CurrentEvent != LevelEventType.OverchargedGear) return;
        var bat = MeleeBatteryField(__instance);
        if (bat != null) __state = bat.batteryLife;
    }

    [HarmonyPatch(typeof(ItemMelee), nameof(ItemMelee.EnemyOrPVPSwingHitRPC))]
    [HarmonyPostfix]
    private static void ItemMelee_EnemyOrPVP_Postfix(ItemMelee __instance, float __state)
    {
        if (__state < 0f || EventManager.CurrentEvent != LevelEventType.OverchargedGear) return;
        var bat = MeleeBatteryField(__instance);
        if (bat != null) RefundOvercharged(bat, __state);
    }

    [HarmonyPatch(typeof(ItemBattery), nameof(ItemBattery.Drain))]
    [HarmonyPrefix]
    private static void ItemBattery_Drain_Prefix(ref float amount)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (EventManager.CurrentEvent != LevelEventType.OverchargedGear) return;
        amount *= (1f - Plugin.OverchargedDrainReduction.Value);
    }

    [HarmonyPatch(typeof(ItemBattery), "DrainContinuous")]
    [HarmonyPrefix]
    private static void ItemBattery_DrainContinuous_Prefix(ref float _rate)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (EventManager.CurrentEvent != LevelEventType.OverchargedGear) return;
        _rate *= (1f - Plugin.OverchargedDrainReduction.Value);
    }

    private static void RefundOvercharged(ItemBattery bat, float beforeLife)
    {
        float drained = beforeLife - bat.batteryLife;
        if (drained <= 0f) return;
        bat.batteryLife = Mathf.Clamp(bat.batteryLife + drained * Plugin.OverchargedDrainReduction.Value, 0f, 100f);
    }

    // ------------------------------------------------------------------
    // 6. Stun Festival, Knockback Chaos, & Killer Tracking (Bloodlust/Bounty)
    // ------------------------------------------------------------------
    private struct HurtModState
    {
        public bool StunModified;
        public float OrigStun;
        public bool ForceModified;
        public float OrigForce;
    }

    [HarmonyPatch(typeof(HurtCollider), "EnemyHurt")]
    [HarmonyPrefix]
    private static void HurtCollider_EnemyHurt_Prefix(HurtCollider __instance, Enemy _enemy, out HurtModState __state)
    {
        __state = default;
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null || _enemy == null || !EnemyHasHealthField(_enemy)) return;

        var attacker = ResolveAttacker(__instance);
        if (attacker != null)
        {
            EventManager.RecordEnemyHit(_enemy, attacker);
        }

        var evt = EventManager.CurrentEvent;
        if (evt == LevelEventType.StunFestival && __instance.enemyStun && __instance.enemyStunTime > 0f)
        {
            __state.StunModified = true;
            __state.OrigStun = __instance.enemyStunTime;
            __instance.enemyStunTime *= Plugin.StunFestivalMultiplier.Value;
        }
        else if (evt == LevelEventType.KnockbackChaos && __instance.enemyHitForce > 0f)
        {
            __state.ForceModified = true;
            __state.OrigForce = __instance.enemyHitForce;
            __instance.enemyHitForce *= Plugin.KnockbackChaosMultiplier.Value;
        }
    }

    [HarmonyPatch(typeof(HurtCollider), "EnemyHurt")]
    [HarmonyPostfix]
    private static void HurtCollider_EnemyHurt_Postfix(HurtCollider __instance, HurtModState __state)
    {
        if (__instance == null) return;
        if (__state.StunModified) __instance.enemyStunTime = __state.OrigStun;
        if (__state.ForceModified) __instance.enemyHitForce = __state.OrigForce;
    }

    [HarmonyPatch(typeof(EnemyHealth), "Death")]
    [HarmonyPrefix]
    private static void EnemyHealth_Death_Prefix(EnemyHealth __instance)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null || EnemyHealthDeadField(__instance)) return;

        var enemy = EnemyHealthEnemyField(__instance);
        if (enemy != null)
        {
            EventManager.OnEnemyKilled(enemy);
            MostWantedManager.OnEnemyKilled(enemy);
        }
    }

    // ------------------------------------------------------------------
    // 7. Heavy Gravity Cart Stabilization (host-only, zero-alloc)
    // ------------------------------------------------------------------
    [HarmonyPatch(typeof(PhysGrabHinge), "Awake")]
    [HarmonyPostfix]
    private static void PhysGrabHinge_Awake_Postfix(PhysGrabHinge __instance)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null) return;
        EventManager.RecordHingeSnapshot(__instance);
    }

    [HarmonyPatch(typeof(PhysGrabCart), "FixedUpdate")]
    [HarmonyPostfix]
    private static void PhysGrabCart_FixedUpdate_Postfix(PhysGrabCart __instance)
    {
        if (!Plugin.Enabled.Value || !Plugin.StabilizeCartsInHeavyGravity.Value) return;
        if (!EventManager.IsHeavyGravityActive) return;
        if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null || !CartBeingPulledField(__instance)) return;

        var compensation = EventManager.GetHeavyGravityCompensation();
        if (compensation.sqrMagnitude <= 0.0001f) return;

        var cartRb = CartRbField(__instance);
        if (cartRb != null && !cartRb.isKinematic && cartRb.useGravity)
        {
            cartRb.AddForce(compensation, ForceMode.Acceleration);
        }

        var items = CartItemsField(__instance);
        if (items != null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null) continue;
                var itemRb = item.rb;
                if (itemRb != null && !itemRb.isKinematic && itemRb.useGravity)
                {
                    itemRb.AddForce(compensation, ForceMode.Acceleration);
                }
            }
        }
    }

    private static PlayerAvatar? ResolveAttacker(HurtCollider hurtCollider)
    {
        var attacker = HurtPlayerCausingField(hurtCollider);
        if (attacker != null) return attacker;

        var melee = hurtCollider.GetComponentInParent<ItemMelee>();
        if (melee != null)
        {
            attacker = MeleePlayerAvatarField(melee);
            if (attacker != null) return attacker;
            var pgo = MeleePhysGrabField(melee);
            if (pgo != null)
            {
                attacker = PhysGrabLastPlayerField(pgo);
                if (attacker != null) return attacker;
            }
        }

        var parentPgo = HurtParentPhysGrabField(hurtCollider) ?? hurtCollider.GetComponentInParent<PhysGrabObject>();
        return parentPgo != null ? PhysGrabLastPlayerField(parentPgo) : null;
    }
}
