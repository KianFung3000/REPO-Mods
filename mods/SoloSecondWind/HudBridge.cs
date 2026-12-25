using System.Collections.Generic;
using UnityEngine;

namespace SoloSecondWind;

public static class HudBridge
{
    public static string GetOverviewLine(bool zh)
    {
        if (!Plugin.Enabled.Value) return zh ? "存活保障: 已禁用" : "Survival: Disabled";

        if (LastManManager.IsActive)
        {
            int dmgPct = Mathf.RoundToInt(Plugin.LastManDamageReduction.Value * 100f);
            return zh
                ? $"孤胆英雄激活! ({LastManManager.SurvivorName} • -{dmgPct}% 伤害)"
                : $"LAST MAN STANDING! ({LastManManager.SurvivorName} • -{dmgPct}% DMG)";
        }

        if (SoloReviveManager.IsCountdownActive)
        {
            return zh
                ? $"单人复活倒计时: {Mathf.CeilToInt(SoloReviveManager.CountdownRemaining)}s"
                : $"Solo Revive Countdown: {Mathf.CeilToInt(SoloReviveManager.CountdownRemaining)}s";
        }

        int players = SoloReviveManager.GetActivePlayerCount();
        return players <= 1
            ? (zh ? $"单人自动复活: 待命 ({Plugin.ReviveDelaySeconds.Value}s)" : $"Solo Auto-Revive: Ready ({Plugin.ReviveDelaySeconds.Value}s)")
            : (zh ? $"联机模式 ({players}人) • 孤胆英雄: 待命" : $"Co-op ({players}p) • Last Man Standing: Standby");
    }

    public static string[] GetPageLines(bool zh)
    {
        var lines = new List<string>(8);
        if (!Plugin.Enabled.Value)
        {
            lines.Add(zh ? "SoloSecondWind 当前已禁用。" : "SoloSecondWind is currently disabled.");
            return lines.ToArray();
        }

        int players = SoloReviveManager.GetActivePlayerCount();
        if (players <= 1)
        {
            lines.Add(zh
                ? $"[单人模式] 自动复活倒计时: {Plugin.ReviveDelaySeconds.Value}s  |  复活无敌: {Plugin.PostReviveInvincibleSec.Value:0.#}s"
                : $"[SOLO MODE] Auto-Revive: {Plugin.ReviveDelaySeconds.Value}s  |  Post-Revive Shield: {Plugin.PostReviveInvincibleSec.Value:0.#}s");
            lines.Add(zh
                ? $"  本关已自动复活次数: {SoloReviveManager.RevivesUsedThisLevel}"
                : $"  Solo Revives Used This Level: {SoloReviveManager.RevivesUsedThisLevel}");
        }
        else
        {
            int dmgPct = Mathf.RoundToInt(Plugin.LastManDamageReduction.Value * 100f);
            int spdPct = Mathf.RoundToInt((Plugin.LastManHostSpeedMultiplier.Value - 1f) * 100f);
            lines.Add(zh
                ? $"[联机孤胆英雄] 状态: {(LastManManager.IsActive ? $"已激活 ({LastManManager.SurvivorName}!)" : "待命（仅剩 1 人存活时自动触发）")}"
                : $"[CO-OP LAST MAN STANDING] Status: {(LastManManager.IsActive ? $"ACTIVE ({LastManManager.SurvivorName}!)" : "Standby (triggers when 1 survivor remains)")}");
            lines.Add(zh
                ? $"  增益: 瞬间 +{Plugin.LastManHealHP.Value} HP | -{dmgPct}% 受伤 | +{Plugin.LastManRegenHP.Value} HP/{Plugin.LastManRegenIntervalSec.Value:0.#}s | 房主 +{spdPct}% 移速"
                : $"  Buffs: +{Plugin.LastManHealHP.Value} HP burst | -{dmgPct}% DMG | +{Plugin.LastManRegenHP.Value} HP/{Plugin.LastManRegenIntervalSec.Value:0.#}s | +{spdPct}% Host Speed");
        }

        return lines.ToArray();
    }
}
