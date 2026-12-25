using System;
using System.Collections.Generic;

namespace SquadBoard;

public static class HudBridge
{
    public static string GetOverviewLine(bool zh)
    {
        if (!Plugin.Enabled.Value) return zh ? "小队战绩: 已禁用" : "Squad: Disabled";

        var entries = StepTracker.GetRankedWithTitles();
        int oc = OverchargeManager.OverchargeCountThisLevel;
        string ocTag = oc > 0
            ? (zh ? $"  |  超载: {oc}次" : $"  |  Overcharge: {oc}x")
            : "";

        if (entries.Count == 0)
        {
            return (zh ? "等待本局战绩..." : "Waiting for squad stats...") + ocTag;
        }

        var top = entries[0].Stats;
        return zh
            ? $"领先: {top.PlayerName} ({top.Steps}步, {top.Kills}/{top.Deaths}/{top.Assists}){ocTag}"
            : $"Lead: {top.PlayerName} ({top.Steps} steps, {top.Kills}/{top.Deaths}/{top.Assists}){ocTag}";
    }

    public static string[] GetPageLines(bool zh)
    {
        var lines = new List<string>(12);
        if (!Plugin.Enabled.Value)
        {
            lines.Add(zh ? "SquadBoard 当前已禁用。" : "SquadBoard is currently disabled.");
            return lines.ToArray();
        }

        if (Plugin.ShowRivalryStreaks.Value && StepTracker.CurrentStreakCount >= 2 && !string.IsNullOrEmpty(StepTracker.CurrentStreakHolderName))
        {
            lines.Add(zh
                ? $"[连胜] {StepTracker.CurrentStreakHolderName} 已连续 {StepTracker.CurrentStreakCount} 关 MVP!"
                : $"[STREAK] {StepTracker.CurrentStreakHolderName} — {StepTracker.CurrentStreakCount}x MVP Streak!");
        }

        if (Plugin.EnableExtractionOvercharge.Value)
        {
            lines.Add(zh
                ? $"[提取超载] 门槛 {Plugin.OverchargeThresholdPercent.Value:0}% (+{Plugin.OverchargeSurplusBonusPercent.Value:0}% 盈余, +{Plugin.OverchargeHealHP.Value} HP) • 本关触发: {OverchargeManager.OverchargeCountThisLevel} 次"
                : $"[OVERCHARGE] {Plugin.OverchargeThresholdPercent.Value:0}% quota (+{Plugin.OverchargeSurplusBonusPercent.Value:0}% surplus, +{Plugin.OverchargeHealHP.Value} HP) • Triggered: {OverchargeManager.OverchargeCountThisLevel}x");
        }

        var entries = StepTracker.GetRankedWithTitles();
        if (entries.Count == 0)
        {
            lines.Add(zh ? "暂无玩家数据（进入关卡后开始记录）。" : "No player stats yet (tracks automatically in levels).");
        }
        else
        {
            int cap = Math.Min(6, entries.Count);
            for (int i = 0; i < cap; i++)
            {
                var (s, rawTitle, _, _) = entries[i];
                string title = !string.IsNullOrEmpty(rawTitle) ? $" [{rawTitle}]" : "";
                string broken = s.MoneyBroken > 0 ? $"  -${s.MoneyBroken:N0}" : "";
                lines.Add($"#{i + 1} {s.PlayerName}{title}");
                lines.Add($"  {s.Steps} steps | KDA {s.Kills}/{s.Deaths}/{s.Assists} | +${s.LootDelivered:N0}{broken}");
            }
        }

        return lines.ToArray();
    }
}
