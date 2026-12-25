using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace SquadBoard;

internal static class OverchargeManager
{
    private static readonly AccessTools.FieldRef<ExtractionPoint, int> HaulCurrentField =
        AccessTools.FieldRefAccess<ExtractionPoint, int>("haulCurrent");
    private static readonly AccessTools.FieldRef<ExtractionPoint, int> HaulGoalField =
        AccessTools.FieldRefAccess<ExtractionPoint, int>("haulGoal");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> PlayerDeadSetField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("deadSet");

    private static readonly HashSet<int> TriggeredPoints = new();
    public static int OverchargeCountThisLevel => TriggeredPoints.Count;

    public static void Reset()
    {
        TriggeredPoints.Clear();
    }

    public static int EvaluateAndApply(ExtractionPoint point, int baseSurplus)
    {
        if (!Plugin.Enabled.Value || !Plugin.EnableExtractionOvercharge.Value) return baseSurplus;
        if (point == null || baseSurplus <= 0) return baseSurplus;
        if (!SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel()) return baseSurplus;

        try
        {
            int goal = HaulGoalField(point);
            int current = HaulCurrentField(point);
            if (goal <= 0) return baseSurplus;

            float thresholdRatio = Mathf.Clamp(Plugin.OverchargeThresholdPercent.Value, 110f, 300f) / 100f;
            if (current < Mathf.CeilToInt(goal * thresholdRatio))
            {
                return baseSurplus;
            }

            float bonusFraction = Mathf.Clamp(Plugin.OverchargeSurplusBonusPercent.Value, 5f, 100f) / 100f;
            int bonusCash = Mathf.RoundToInt(baseSurplus * bonusFraction);
            if (bonusCash < 100) bonusCash = 100;
            int newSurplus = baseSurplus + bonusCash;

            // Fire heal + announcements once per extraction point instance
            int id = point.GetInstanceID();
            if (TriggeredPoints.Add(id))
            {
                int healHp = Mathf.Clamp(Plugin.OverchargeHealHP.Value, 0, 100);
                float radius = Mathf.Clamp(Plugin.OverchargeHealRadiusMeters.Value, 3f, 50f);
                int healedCount = HealNearbyPlayers(point.transform.position, radius, healHp);
                int pct = Mathf.RoundToInt((current / (float)goal) * 100f);

                AnnounceOvercharge(pct, bonusCash, healHp, healedCount);
                Plugin.Log.LogInfo($"Extraction Overcharge triggered ({pct}% quota)! Surplus ${baseSurplus} -> ${newSurplus} (+${bonusCash}), healed {healedCount} nearby players (+{healHp} HP).");
            }

            return newSurplus;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Extraction Overcharge error: {ex.Message}");
            return baseSurplus;
        }
    }

    private static int HealNearbyPlayers(Vector3 origin, float radius, int healHp)
    {
        if (healHp <= 0) return 0;
        var gd = GameDirector.instance;
        if (gd == null || gd.PlayerList == null) return 0;

        int healed = 0;
        for (int i = 0; i < gd.PlayerList.Count; i++)
        {
            var p = gd.PlayerList[i];
            if (p == null || PlayerDeadSetField(p) || p.playerHealth == null || p.playerTransform == null) continue;
            if (Vector3.Distance(p.playerTransform.position, origin) > radius) continue;

            try
            {
                p.playerHealth.HealOther(healHp, true);
                healed++;
            }
            catch { }
        }
        return healed;
    }

    private static void AnnounceOvercharge(int quotaPct, int bonusCash, int healHp, int healedCount)
    {
        bool zh = Plugin.Language.Value == ReportLanguage.Chinese;

        // 1. Native center-screen BigMessageUI banner for Host (silent, no TTS)
        try
        {
            if (BigMessageUI.instance != null)
            {
                string title = zh ? "提取点超载达成！" : "EXTRACTION OVERCHARGE!";
                string sub = zh
                    ? $"{quotaPct}% 配额 • +${bonusCash:N0} 奖金" + (healHp > 0 ? $" • +{healHp} HP" : "")
                    : $"{quotaPct}% QUOTA • +${bonusCash:N0} BONUS" + (healHp > 0 ? $" • +{healHp} HP" : "");
                BigMessageUI.instance.BigMessage(title, sub, 3.5f, new Color(0.25f, 0.95f, 0.55f), new Color(0.85f, 1f, 0.9f));
            }
        }
        catch { }

        // 2. Quiet Taxman Truck Screen announcement for all players (zero player-mouth TTS)
        if (Plugin.OverchargeAnnounceOnTruckScreen.Value)
        {
            try
            {
                var truck = TruckScreenText.instance;
                if (truck != null)
                {
                    string msg = zh
                        ? $"[提取超载] 达成 {quotaPct}% 配额！额外 +${bonusCash:N0} 盈余奖金" + (healedCount > 0 && healHp > 0 ? $"，已为附近 {healedCount} 名队友恢复 +{healHp} HP！" : "！")
                        : $"[OVERCHARGE] {quotaPct}% quota! +${bonusCash:N0} bonus surplus" + (healedCount > 0 && healHp > 0 ? $" & +{healHp} HP healed to {healedCount} nearby teammate(s)!" : "!");
                    truck.MessageSendCustom("", msg, 0);
                }
            }
            catch { }
        }
    }
}
