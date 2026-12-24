using HarmonyLib;

namespace PrankLoot;

internal static class Patches
{
    [HarmonyPatch(typeof(PhysGrabObjectImpactDetector), "Break")]
    [HarmonyPrefix]
    private static bool ImpactDetector_Break_Prefix(PhysGrabObjectImpactDetector __instance)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return true;
        if (__instance == null) return true;

        // Completely protect prank valuables and Runaway Cart cargo from losing value or shattering
        if (PrankManager.IsProtected(__instance) || RunawayCartManager.IsProtected(__instance))
        {
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(PhysGrabObject), "DeathPitEffectCreate")]
    [HarmonyPrefix]
    private static bool PhysGrabObject_DeathPitEffectCreate_Prefix(PhysGrabObject __instance)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return true;
        if (__instance == null) return true;

        // Intercept pit destruction for an active Runaway Cart (or its cargo) and teleport it to another-room player!
        if (RunawayCartManager.TryInterceptPitFall(__instance))
        {
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.StuffNeedingResetAtTheEndOfAScene))]
    [HarmonyPostfix]
    private static void StatsManager_SceneReset_Postfix()
    {
        PrankManager.Reset();
        RunawayCartManager.Reset();
    }
}
