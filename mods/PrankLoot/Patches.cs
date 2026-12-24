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

        // Completely protect the prank valuable from losing value or shattering during the bonk & return
        if (PrankManager.IsProtected(__instance))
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
    }
}
