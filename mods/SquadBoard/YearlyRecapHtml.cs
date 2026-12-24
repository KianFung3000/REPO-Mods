using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;

namespace SquadBoard;

internal static class YearlyRecapHtml
{
    public static string Generate(int year, Dictionary<string, YearlyPlayerRecord> records, bool zh)
    {
        var players = records.Values
            .OrderByDescending(r => r.TotalBadges)
            .ThenByDescending(r => r.TotalSteps)
            .ToList();

        long squadSteps = players.Sum(p => p.TotalSteps);
        double squadKm = squadSteps / (Math.Max(0.5, Plugin.StepsPerMeter.Value) * 1000.0);
        double marathons = squadKm / 42.195;
        int squadKills = players.Sum(p => p.TotalKills);
        int squadDeaths = players.Sum(p => p.TotalDeaths);
        double squadDeadSec = players.Sum(p => p.TotalDeadSeconds);
        int squadSaves = players.Sum(p => p.TotalTeammatesRevived);
        long squadLoot = players.Sum(p => p.TotalLootDelivered);
        long squadBroken = players.Sum(p => p.TotalMoneyBroken);
        int maxLevels = players.Count > 0 ? players.Max(p => p.LevelsPlayed) : 0;

        string title = zh ? $"R.E.P.O. {year} 年度总结 • SquadBoard" : $"R.E.P.O. {year} Wrapped • SquadBoard";
        string subtitle = zh
            ? $"生成时间：{DateTime.Now:yyyy-MM-dd HH:mm} • 共 {players.Count} 名队员 • 约 {squadKm:0.00} 公里 ({marathons:0.00}x 马拉松)"
            : $"Generated {DateTime.Now:yyyy-MM-dd HH:mm} • {players.Count} Players • {squadKm:0.00} km walked ({marathons:0.00}x Marathon)";

        var sb = new StringBuilder(4096);
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine($"<html lang=\"{(zh ? "zh-CN" : "en")}\"><head><meta charset=\"UTF-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
        sb.AppendLine($"<title>{WebUtility.HtmlEncode(title)}</title>");
        sb.AppendLine("<style>");
        sb.AppendLine(":root{--bg:#0b1015;--card:#131b23;--border:#233140;--mint:#2ee68a;--gold:#f7c948;--coral:#ff6b78;--text:#eaf2f8;--muted:#8fa3b5;}");
        sb.AppendLine("*{box-sizing:border-box;margin:0;padding:0;}body{font-family:'Segoe UI','Microsoft YaHei',sans-serif;background:radial-gradient(circle at top,#14242b 0%,#0b1015 60%);color:var(--text);padding:32px 18px;min-height:100vh;}");
        sb.AppendLine(".wrap{max-width:1080px;margin:0 auto;}.hero{text-align:center;margin-bottom:28px;}.hero h1{font-size:2.3rem;letter-spacing:.03em;background:linear-gradient(90deg,var(--mint),var(--gold));-webkit-background-clip:text;-webkit-text-fill-color:transparent;}");
        sb.AppendLine(".hero p{color:var(--muted);margin-top:8px;font-size:.98rem;}");
        sb.AppendLine(".summary{display:grid;grid-template-columns:repeat(auto-fit,minmax(150px,1fr));gap:12px;margin-bottom:28px;}");
        sb.AppendLine(".stat-box{background:var(--card);border:1px solid var(--border);border-radius:14px;padding:16px;text-align:center;}");
        sb.AppendLine(".stat-val{font-size:1.55rem;font-weight:800;color:var(--mint);}.stat-lbl{font-size:.82rem;color:var(--muted);margin-top:4px;}");
        sb.AppendLine(".grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(310px,1fr));gap:18px;}");
        sb.AppendLine(".card{background:var(--card);border:1px solid var(--border);border-radius:16px;padding:20px;position:relative;overflow:hidden;}");
        sb.AppendLine(".card.mvp{border-color:var(--gold);box-shadow:0 0 24px rgba(247,201,72,.14);}");
        sb.AppendLine(".card-head{display:flex;justify-content:space-between;align-items:center;margin-bottom:14px;}");
        sb.AppendLine(".pname{font-size:1.3rem;font-weight:800;}.rank{font-size:.82rem;font-weight:700;padding:4px 10px;border-radius:999px;background:rgba(46,230,138,.14);color:var(--mint);}");
        sb.AppendLine(".card.mvp .rank{background:rgba(247,201,72,.18);color:var(--gold);}");
        sb.AppendLine(".kv-grid{display:grid;grid-template-columns:1fr 1fr;gap:8px 14px;font-size:.9rem;margin-bottom:14px;}");
        sb.AppendLine(".kv{background:rgba(255,255,255,.03);border-radius:10px;padding:8px 10px;}.kv span{display:block;color:var(--muted);font-size:.75rem;}.kv strong{font-size:1rem;}");
        sb.AppendLine(".pills{display:flex;flex-wrap:wrap;gap:6px;margin-top:8px;}.pill{font-size:.78rem;font-weight:700;padding:4px 9px;border-radius:999px;background:rgba(247,201,72,.14);color:var(--gold);border:1px solid rgba(247,201,72,.35);}");
        sb.AppendLine(".pill.shame{background:rgba(255,107,120,.14);color:var(--coral);border-color:rgba(255,107,120,.35);}");
        sb.AppendLine(".sec-lbl{font-size:.75rem;color:var(--muted);margin-top:10px;text-transform:uppercase;letter-spacing:.05em;}");
        sb.AppendLine(".footer{text-align:center;color:var(--muted);font-size:.8rem;margin-top:28px;}");
        sb.AppendLine("</style></head><body><div class=\"wrap\">");

        sb.AppendLine($"<div class=\"hero\"><h1>{WebUtility.HtmlEncode(title)}</h1><p>{WebUtility.HtmlEncode(subtitle)}</p></div>");

        sb.AppendLine("<div class=\"summary\">");
        AppendSummaryBox(sb, squadSteps.ToString("N0"), zh ? "团队总步数" : "Total Squad Steps");
        AppendSummaryBox(sb, maxLevels.ToString("N0"), zh ? "已完成关卡" : "Levels Completed");
        AppendSummaryBox(sb, squadKills.ToString("N0"), zh ? "总击杀怪物" : "Monsters Slain");
        AppendSummaryBox(sb, squadDeaths.ToString("N0"), zh ? "总死亡次数" : "Total Deaths");
        AppendSummaryBox(sb, FormatDuration(squadDeadSec), zh ? "总躺尸时长" : "Total Dead Time");
        AppendSummaryBox(sb, squadSaves.ToString("N0"), zh ? "总救队友次数" : "Teammates Revived");
        AppendSummaryBox(sb, $"${squadLoot:N0}", zh ? "搬运总价值" : "Total Loot Hauled");
        AppendSummaryBox(sb, $"-${squadBroken:N0}", zh ? "损坏总价值" : "Total Loot Broken");
        sb.AppendLine("</div>");

        sb.AppendLine("<div class=\"grid\">");
        int rank = 1;
        foreach (var p in players)
        {
            string mvpClass = rank == 1 ? " mvp" : "";
            string rankTag = rank == 1
                ? (zh ? $"#1 年度MVP • ★{p.TotalBadges}" : $"#1 OF {year} • ★{p.TotalBadges}")
                : $"#{rank} • ★{p.TotalBadges}";
            double kd = p.TotalDeaths > 0 ? (double)p.TotalKills / p.TotalDeaths : p.TotalKills;

            sb.AppendLine($"<div class=\"card{mvpClass}\">");
            sb.AppendLine($"<div class=\"card-head\"><div class=\"pname\">{WebUtility.HtmlEncode(p.PlayerName)}</div><div class=\"rank\">{WebUtility.HtmlEncode(rankTag)}</div></div>");

            sb.AppendLine("<div class=\"kv-grid\">");
            AppendKv(sb, zh ? "总步数" : "Total Steps", p.TotalSteps.ToString("N0"));
            AppendKv(sb, zh ? "单关最高步数" : "Best Single-Level", p.BestSingleLevelSteps.ToString("N0"));
            AppendKv(sb, "K / D / A", $"{p.TotalKills} / {p.TotalDeaths} / {p.TotalAssists} ({kd:0.00} K/D)");
            AppendKv(sb, zh ? "最高连胜" : "Best MVP Streak", p.BestMvpStreak > 0 ? $"{p.BestMvpStreak}x" : "-");
            AppendKv(sb, zh ? "奔跑 / 躲藏" : "Run / Hide Time", $"{FormatDuration(p.TotalRunSeconds)} / {FormatDuration(p.TotalHideSeconds)}");
            AppendKv(sb, zh ? "总躺尸时长" : "Time Spent Dead", FormatDuration(p.TotalDeadSeconds));
            AppendKv(sb, zh ? "被复活次数" : "Times Revived", p.TotalTimesRevived.ToString("N0"));
            AppendKv(sb, zh ? "救人 / 奶队友" : "Saves / Team Heal", $"{p.TotalTeammatesRevived} / +{p.TotalTeammateHpHealed} HP");
            AppendKv(sb, zh ? "搬运总价值" : "Loot Hauled", $"${p.TotalLootDelivered:N0}");
            AppendKv(sb, zh ? "损坏 / 总承伤" : "Broken / DMG Taken", $"-${p.TotalMoneyBroken:N0} / {p.TotalDamageTaken} HP");
            sb.AppendLine("</div>");

            if (p.BadgeCounts != null && p.BadgeCounts.Count > 0)
            {
                sb.AppendLine($"<div class=\"sec-lbl\">{(zh ? "荣耀徽章" : "Skill Badges")}</div><div class=\"pills\">");
                foreach (var kv in p.BadgeCounts.OrderByDescending(x => x.Value))
                {
                    string lbl = StepTracker.GetBadgeLabelFromKey(kv.Key, zh);
                    sb.AppendLine($"<span class=\"pill\">{kv.Value}x {WebUtility.HtmlEncode(lbl)}</span>");
                }
                sb.AppendLine("</div>");
            }

            if (p.ShameBadgeCounts != null && p.ShameBadgeCounts.Count > 0)
            {
                sb.AppendLine($"<div class=\"sec-lbl\">{(zh ? "整活趣味徽章" : "Shame Badges")}</div><div class=\"pills\">");
                foreach (var kv in p.ShameBadgeCounts.OrderByDescending(x => x.Value))
                {
                    string lbl = StepTracker.GetShameLabelFromKey(kv.Key, zh);
                    sb.AppendLine($"<span class=\"pill shame\">{kv.Value}x {WebUtility.HtmlEncode(lbl)}</span>");
                }
                sb.AppendLine("</div>");
            }

            sb.AppendLine("</div>");
            rank++;
        }
        sb.AppendLine("</div>");

        sb.AppendLine("<div class=\"footer\">SquadBoard v2.1.1 • Created by KianFung3000</div>");
        sb.AppendLine("</div></body></html>");
        return sb.ToString();
    }

    private static void AppendSummaryBox(StringBuilder sb, string value, string label)
    {
        sb.AppendLine($"<div class=\"stat-box\"><div class=\"stat-val\">{WebUtility.HtmlEncode(value)}</div><div class=\"stat-lbl\">{WebUtility.HtmlEncode(label)}</div></div>");
    }

    private static void AppendKv(StringBuilder sb, string label, string value)
    {
        sb.AppendLine($"<div class=\"kv\"><span>{WebUtility.HtmlEncode(label)}</span><strong>{WebUtility.HtmlEncode(value)}</strong></div>");
    }

    private static string FormatDuration(double seconds)
    {
        int total = (int)Math.Round(Math.Max(0, seconds));
        if (total < 60) return $"{total}s";
        int hours = total / 3600;
        int mins = (total % 3600) / 60;
        int secs = total % 60;
        return hours > 0 ? $"{hours}h {mins:00}m" : $"{mins}m {secs:00}s";
    }
}
