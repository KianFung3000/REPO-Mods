using System.Collections.Generic;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace SquadBoard;

internal static class Patches
{
    private static readonly AccessTools.FieldRef<HurtCollider, PlayerAvatar> HurtPlayerCausingField =
        AccessTools.FieldRefAccess<HurtCollider, PlayerAvatar>("playerCausingHurt");
    private static readonly AccessTools.FieldRef<HurtCollider, PhysGrabObject> HurtParentPhysGrabField =
        AccessTools.FieldRefAccess<HurtCollider, PhysGrabObject>("parentPhysGrabObject");

    private static readonly AccessTools.FieldRef<ItemMelee, PlayerAvatar> MeleePlayerAvatarField =
        AccessTools.FieldRefAccess<ItemMelee, PlayerAvatar>("playerAvatar");
    private static readonly AccessTools.FieldRef<ItemMelee, PhysGrabObject> MeleePhysGrabField =
        AccessTools.FieldRefAccess<ItemMelee, PhysGrabObject>("physGrabObject");

    private static readonly AccessTools.FieldRef<PhysGrabObject, PlayerAvatar> PhysGrabLastPlayerField =
        AccessTools.FieldRefAccess<PhysGrabObject, PlayerAvatar>("lastPlayerGrabbing");

    private static readonly AccessTools.FieldRef<Enemy, bool> EnemyHasHealthField =
        AccessTools.FieldRefAccess<Enemy, bool>("HasHealth");
    private static readonly AccessTools.FieldRef<EnemyHealth, Enemy> EnemyHealthEnemyField =
        AccessTools.FieldRefAccess<EnemyHealth, Enemy>("enemy");
    private static readonly AccessTools.FieldRef<EnemyHealth, bool> EnemyHealthDeadField =
        AccessTools.FieldRefAccess<EnemyHealth, bool>("dead");

    private static readonly AccessTools.FieldRef<PlayerAvatar, PlayerDeathHead> PlayerDeathHeadField =
        AccessTools.FieldRefAccess<PlayerAvatar, PlayerDeathHead>("playerDeathHead");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> PlayerAvatarIsLocalField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isLocal");
    private static readonly AccessTools.FieldRef<PlayerDeathHead, PhysGrabObject> DeathHeadPhysGrabField =
        AccessTools.FieldRefAccess<PlayerDeathHead, PhysGrabObject>("physGrabObject");

    private static readonly AccessTools.FieldRef<PlayerHealth, PlayerAvatar> PlayerHealthAvatarField =
        AccessTools.FieldRefAccess<PlayerHealth, PlayerAvatar>("playerAvatar");
    private static readonly AccessTools.FieldRef<PlayerHealth, int> PlayerHealthCurrentField =
        AccessTools.FieldRefAccess<PlayerHealth, int>("health");
    private static readonly AccessTools.FieldRef<PlayerHealth, int> PlayerHealthMaxField =
        AccessTools.FieldRefAccess<PlayerHealth, int>("maxHealth");

    private static readonly AccessTools.FieldRef<PhysGrabObjectImpactDetector, PhysGrabObject> ImpactPhysGrabField =
        AccessTools.FieldRefAccess<PhysGrabObjectImpactDetector, PhysGrabObject>("physGrabObject");
    private static readonly AccessTools.FieldRef<ValuableObject, float> DollarCurrentField =
        AccessTools.FieldRefAccess<ValuableObject, float>("dollarValueCurrent");
    private static readonly AccessTools.FieldRef<ItemHealthPack, PhysGrabObject> HealthPackPhysGrabField =
        AccessTools.FieldRefAccess<ItemHealthPack, PhysGrabObject>("physGrabObject");

    [HarmonyPatch(typeof(HurtCollider), "EnemyHurt")]
    [HarmonyPrefix]
    private static void HurtCollider_EnemyHurt_Prefix(HurtCollider __instance, Enemy _enemy)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null || _enemy == null || !EnemyHasHealthField(_enemy)) return;

        var attacker = ResolveAttacker(__instance);
        if (attacker != null)
        {
            StepTracker.RecordEnemyHit(_enemy, attacker);
        }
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
            StepTracker.RecordEnemyKill(enemy);
        }
    }

    [HarmonyPatch(typeof(PlayerAvatar), nameof(PlayerAvatar.Revive))]
    [HarmonyPrefix]
    private static void PlayerAvatar_Revive_Prefix(PlayerAvatar __instance, bool _revivedByTruck)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null) return;

        PlayerAvatar? savior = null;
        if (!_revivedByTruck)
        {
            try
            {
                var head = PlayerDeathHeadField(__instance);
                var pgo = head != null ? DeathHeadPhysGrabField(head) : null;
                if (pgo != null)
                {
                    savior = PhysGrabLastPlayerField(pgo);
                }
            }
            catch { }
        }

        StepTracker.RecordPlayerRevive(__instance, savior, _revivedByTruck);
    }

    // Track local host HP loss (both damage taken & neck-heal HP donated)
    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.Hurt))]
    [HarmonyPrefix]
    private static void PlayerHealth_Hurt_Prefix(PlayerHealth __instance, out int __state)
    {
        __state = -1;
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel()) return;
        if (__instance == null) return;

        var avatar = PlayerHealthAvatarField(__instance);
        if (avatar == null || !PlayerAvatarIsLocalField(avatar)) return;

        __state = PlayerHealthCurrentField(__instance);
    }

    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.Hurt))]
    [HarmonyPostfix]
    private static void PlayerHealth_Hurt_Postfix(PlayerHealth __instance, bool hurtByHeal, int __state)
    {
        if (__state < 0 || __instance == null) return;

        int afterHp = PlayerHealthCurrentField(__instance);
        int delta = __state - afterHp;
        if (delta <= 0) return;

        var avatar = PlayerHealthAvatarField(__instance);
        if (avatar == null) return;

        if (hurtByHeal)
            StepTracker.RecordTeammateHeal(avatar, delta);
        else
            StepTracker.RecordDamageTaken(avatar, delta);
    }

    // Track remote vanilla teammate HP loss (damage taken & neck-heal HP donated) without double-counting host
    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.UpdateHealthRPC))]
    [HarmonyPrefix]
    private static void PlayerHealth_UpdateHealthRPC_Prefix(PlayerHealth __instance, int healthNew, bool hurtByHeal)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel()) return;
        if (__instance == null) return;

        var avatar = PlayerHealthAvatarField(__instance);
        if (avatar == null || PlayerAvatarIsLocalField(avatar)) return;

        int prevHp = PlayerHealthCurrentField(__instance);
        int delta = prevHp - healthNew;
        if (delta <= 0) return;

        if (hurtByHeal)
            StepTracker.RecordTeammateHeal(avatar, delta);
        else
            StepTracker.RecordDamageTaken(avatar, delta);
    }

    // Track Health Pack usage when any other living teammate is injured (supports SharedHealthPacks & team heals)
    [HarmonyPatch(typeof(ItemHealthPack), "UsedRPC")]
    [HarmonyPrefix]
    private static void ItemHealthPack_UsedRPC_Prefix(ItemHealthPack __instance)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel()) return;
        if (__instance == null || __instance.healAmount <= 0) return;

        try
        {
            var pgo = HealthPackPhysGrabField(__instance);
            var user = pgo != null ? PhysGrabLastPlayerField(pgo) : null;
            if (user == null || GameDirector.instance == null || GameDirector.instance.PlayerList == null) return;

            int injuredTeammates = 0;
            foreach (var p in GameDirector.instance.PlayerList)
            {
                if (p == null || p == user || p.playerHealth == null) continue;
                int cur = PlayerHealthCurrentField(p.playerHealth);
                int max = PlayerHealthMaxField(p.playerHealth);
                if (cur > 0 && cur < max) injuredTeammates++;
            }

            if (injuredTeammates > 0)
            {
                StepTracker.RecordTeammateHeal(user, __instance.healAmount);
            }
        }
        catch { }
    }

    // Track valuable dollars broken/smashed by a player (Butterfingers / 败家之手)
    [HarmonyPatch(typeof(PhysGrabObjectImpactDetector), "Break")]
    [HarmonyPrefix]
    private static void ImpactDetector_Break_Prefix(PhysGrabObjectImpactDetector __instance, float valueLost)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel()) return;
        if (__instance == null || valueLost <= 0f) return;

        var val = __instance.GetComponent<ValuableObject>();
        if (val == null) return;

        float curVal = Mathf.Max(0f, DollarCurrentField(val));
        float actualLost = Mathf.Min(valueLost, curVal);
        if (actualLost < 1f) return;

        var pgo = ImpactPhysGrabField(__instance);
        var breaker = pgo != null ? PhysGrabLastPlayerField(pgo) : null;
        if (breaker != null)
        {
            StepTracker.RecordLootBroken(breaker, Mathf.RoundToInt(actualLost));
        }
    }

    // Track valuable dollars delivered/extracted per player (Loot King / 搬砖劳模)
    [HarmonyPatch(typeof(ExtractionPoint), "DestroyTheFirstPhysObjectsInHaulList")]
    [HarmonyPrefix]
    private static void ExtractionPoint_DestroyFirstHaul_Prefix()
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel()) return;
        StepTracker.CreditExtractedHaulList();
    }

    [HarmonyPatch(typeof(ExtractionPoint), "DestroyAllPhysObjectsInHaulList")]
    [HarmonyPrefix]
    private static void ExtractionPoint_DestroyAllHaul_Prefix()
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel()) return;
        StepTracker.CreditExtractedHaulList();
    }

    // Extraction Overcharge: boost surplus payout (+20%) & heal nearby squad (+15 HP) at 150%+ quota
    [HarmonyPatch(typeof(ExtractionPoint), "CalculateSurplus")]
    [HarmonyPostfix]
    private static void ExtractionPoint_CalculateSurplus_Postfix(ExtractionPoint __instance, ref int __result)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel()) return;
        __result = OverchargeManager.EvaluateAndApply(__instance, __result);
    }

    [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.StuffNeedingResetAtTheEndOfAScene))]
    [HarmonyPostfix]
    private static void StatsManager_SceneReset_Postfix()
    {
        OverchargeManager.Reset();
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
        if (parentPgo != null)
        {
            return PhysGrabLastPlayerField(parentPgo);
        }

        return null;
    }
}
