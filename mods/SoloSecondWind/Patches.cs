using HarmonyLib;

namespace SoloSecondWind;

internal static class Patches
{
    private static readonly AccessTools.FieldRef<RunManager, bool> AllPlayersDeadCheckDisabledField =
        AccessTools.FieldRefAccess<RunManager, bool>("allPlayersDeadCheckDisabled");

    private struct GameOverBlockState
    {
        public bool Overrode;
        public bool PreviousValue;
    }

    [HarmonyPatch(typeof(RunManager), "Update")]
    [HarmonyPrefix]
    private static void RunManager_Update_Prefix(RunManager __instance, out GameOverBlockState __state)
    {
        __state = default;
        if (__instance == null || !SoloReviveManager.ShouldBlockGameOver()) return;

        __state.Overrode = true;
        __state.PreviousValue = AllPlayersDeadCheckDisabledField(__instance);
        AllPlayersDeadCheckDisabledField(__instance) = true;
    }

    [HarmonyPatch(typeof(RunManager), "Update")]
    [HarmonyPostfix]
    private static void RunManager_Update_Postfix(RunManager __instance, GameOverBlockState __state)
    {
        if (__instance != null && __state.Overrode)
        {
            AllPlayersDeadCheckDisabledField(__instance) = __state.PreviousValue;
        }
    }

    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.Hurt))]
    [HarmonyPrefix]
    private static void PlayerHealth_Hurt_Prefix(PlayerHealth __instance, ref int damage)
    {
        if (!Plugin.Enabled.Value || !Plugin.EnableLastManStanding.Value) return;
        if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (!LastManManager.IsLastSurvivorHealth(__instance)) return;

        damage = LastManManager.ApplyDamageReduction(damage, Plugin.LastManDamageReduction.Value);
    }

    [HarmonyPatch(typeof(PlayerHealth), nameof(PlayerHealth.HurtOther))]
    [HarmonyPrefix]
    private static void PlayerHealth_HurtOther_Prefix(PlayerHealth __instance, ref int damage)
    {
        if (!Plugin.Enabled.Value || !Plugin.EnableLastManStanding.Value) return;
        if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (!LastManManager.IsLastSurvivorHealth(__instance)) return;

        damage = LastManManager.ApplyDamageReduction(damage, Plugin.LastManDamageReduction.Value);
    }

    [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.StuffNeedingResetAtTheEndOfAScene))]
    [HarmonyPostfix]
    private static void StatsManager_SceneReset_Postfix()
    {
        LastManManager.Reset();
    }
}
