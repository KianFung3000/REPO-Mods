using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ShrinkCart;

internal static class Patches
{
    private static readonly AccessTools.FieldRef<PhysGrabCart, List<PhysGrabObject>> CartItemsInCartField =
        AccessTools.FieldRefAccess<PhysGrabCart, List<PhysGrabObject>>("itemsInCart");
    private static readonly AccessTools.FieldRef<PhysGrabCart, Rigidbody> CartRbField =
        AccessTools.FieldRefAccess<PhysGrabCart, Rigidbody>("rb");
    private static readonly AccessTools.FieldRef<PhysGrabCart, bool> CartBeingPulledField =
        AccessTools.FieldRefAccess<PhysGrabCart, bool>("cartBeingPulled");
    private static readonly AccessTools.FieldRef<PhysGrabCart, PhysGrabObjectGrabArea> CartGrabAreaField =
        AccessTools.FieldRefAccess<PhysGrabCart, PhysGrabObjectGrabArea>("physGrabObjectGrabArea");

    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> AvatarIsSprintingField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isSprinting");
    private static readonly AccessTools.FieldRef<PlayerAvatar, Vector3> AvatarVelocityRawField =
        AccessTools.FieldRefAccess<PlayerAvatar, Vector3>("rbVelocityRaw");

    [HarmonyPatch(typeof(PhysGrabCart), "ObjectsInCart")]
    [HarmonyPostfix]
    private static void PhysGrabCart_ObjectsInCart_Postfix(PhysGrabCart __instance)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null) return;
        if (__instance.isSmallCart && !Plugin.ShrinkInSmallCarts.Value) return;

        var items = CartItemsInCartField(__instance);
        if (items == null || items.Count == 0) return;

        ShrinkManager.MarkCartItems(items);
    }

    [HarmonyPatch(typeof(PhysGrabCart), "CartSteer")]
    [HarmonyPostfix]
    private static void PhysGrabCart_CartSteer_Postfix(PhysGrabCart __instance)
    {
        if (!Plugin.Enabled.Value || !Plugin.EnableCartSprintSync.Value) return;
        if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null || !CartBeingPulledField(__instance)) return;

        var rb = CartRbField(__instance);
        if (rb == null || rb.isKinematic) return;

        var grabArea = CartGrabAreaField(__instance);
        if (grabArea == null || grabArea.listOfAllGrabbers == null || grabArea.listOfAllGrabbers.Count == 0) return;

        float fastestSprinterSpeed = 0f;
        var grabbers = grabArea.listOfAllGrabbers;
        for (int i = 0; i < grabbers.Count; i++)
        {
            var g = grabbers[i];
            if (g == null || g.playerAvatar == null) continue;
            if (!AvatarIsSprintingField(g.playerAvatar)) continue;

            Vector3 pVel;
            if (g.isLocal && PlayerController.instance != null && PlayerController.instance.rb != null)
            {
                pVel = PlayerController.instance.rb.linearVelocity;
            }
            else
            {
                pVel = AvatarVelocityRawField(g.playerAvatar);
            }

            float horizSpeed = Mathf.Sqrt(pVel.x * pVel.x + pVel.z * pVel.z);
            if (horizSpeed > fastestSprinterSpeed)
            {
                fastestSprinterSpeed = horizSpeed;
            }
        }

        if (fastestSprinterSpeed <= ShrinkManager.VanillaCartSpeedCap) return;

        Vector3 vel = rb.linearVelocity;
        Vector3 horizVel = new Vector3(vel.x, 0f, vel.z);
        float cartHorizSpeed = horizVel.magnitude;

        float targetSpeed = ShrinkManager.ComputeSprintCartTargetSpeed(
            fastestSprinterSpeed,
            cartHorizSpeed,
            Plugin.CartSprintCatchupMultiplier.Value,
            Plugin.CartSprintMaxSpeed.Value);

        if (targetSpeed <= ShrinkManager.VanillaCartSpeedCap || cartHorizSpeed < 0.01f) return;

        Vector3 desiredHoriz = (horizVel / cartHorizSpeed) * targetSpeed;
        Vector3 nextHoriz = Vector3.MoveTowards(horizVel, desiredHoriz, 2.5f);
        rb.linearVelocity = new Vector3(nextHoriz.x, vel.y, nextHoriz.z);
    }

    [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.StuffNeedingResetAtTheEndOfAScene))]
    [HarmonyPostfix]
    private static void StatsManager_SceneReset_Postfix()
    {
        ShrinkManager.RestoreAllAndClear();
    }
}
