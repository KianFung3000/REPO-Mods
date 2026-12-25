using System.Collections.Generic;
using UnityEngine;

namespace RoundChaos;

public static class HudBridge
{
    public static string GetOverviewLine(bool zh)
    {
        if (!Plugin.Enabled.Value) return zh ? "回合乱斗: 已禁用" : "Chaos: Disabled";

        var parts = new List<string>(4);
        if (EventManager.CurrentEvent != LevelEventType.None)
        {
            var (n1, _, _) = EventManager.GetEventMeta(EventManager.CurrentEvent, zh);
            parts.Add(n1);
        }
        if (EventManager.CurrentWorldEvent != WorldEventType.None)
        {
            var (n2, _, _) = EventManager.GetWorldEventMeta(EventManager.CurrentWorldEvent, zh);
            parts.Add(n2);
        }
        if (EventManager.CurrentEscapePanic != EscapePanicType.None)
        {
            var (n3, _, _) = EventManager.GetEscapePanicMeta(EventManager.CurrentEscapePanic, zh);
            parts.Add($"[{(zh ? "撤离" : "ESC")}] {n3}");
        }

        string core = parts.Count > 0 ? string.Join(" + ", parts) : (zh ? "等待开局..." : "Standby...");
        if (Plugin.EnableMostWanted.Value && MostWantedManager.HasTarget)
        {
            string mark = MostWantedManager.BountyCompleted ? "✓" : $"{Plugin.MostWantedOrbMultiplier.Value:0.#}x";
            core += zh
                ? $"  |  通缉: {MostWantedManager.TargetEnemyName} ({mark})"
                : $"  |  Wanted: {MostWantedManager.TargetEnemyName} ({mark})";
        }
        return core;
    }

    public static string[] GetPageLines(bool zh)
    {
        var lines = new List<string>(10);
        if (!Plugin.Enabled.Value)
        {
            lines.Add(zh ? "RoundChaos 当前已禁用。" : "RoundChaos is currently disabled.");
            return lines.ToArray();
        }

        if (EventManager.CurrentEvent != LevelEventType.None)
        {
            var (n1, d1, _) = EventManager.GetEventMeta(EventManager.CurrentEvent, zh);
            lines.Add(zh ? $"[乱斗] {n1}" : $"[CHAOS] {n1}");
            lines.Add($"  {d1}");
        }

        if (EventManager.CurrentWorldEvent != WorldEventType.None)
        {
            var (n2, d2, _) = EventManager.GetWorldEventMeta(EventManager.CurrentWorldEvent, zh);
            string extra = "";
            if (EventManager.CurrentWorldEvent == WorldEventType.HotPotato && EventManager.IsHotPotatoActive)
            {
                int sec = Mathf.Max(1, Mathf.CeilToInt(EventManager.HotPotatoTimeLeft));
                extra = $"  [{EventManager.HotPotatoHolderName} • {sec}s!]";
            }
            lines.Add(zh ? $"[世界] {n2}{extra}" : $"[WORLD] {n2}{extra}");
            lines.Add($"  {d2}");
        }

        if (EventManager.CurrentEscapePanic != EscapePanicType.None)
        {
            var (n3, d3, _) = EventManager.GetEscapePanicMeta(EventManager.CurrentEscapePanic, zh);
            string extra = "";
            if (EventManager.CurrentEscapePanic == EscapePanicType.ExpressEscape && !EventManager.ExpressSucceeded && !EventManager.ExpressFailed)
            {
                extra = $"  ({Mathf.CeilToInt(EventManager.ExpressTimeLeft)}s!)";
            }
            lines.Add(zh ? $"[撤离] {n3}{extra}" : $"[ESCAPE] {n3}{extra}");
            lines.Add($"  {d3}");
        }

        if (Plugin.EnableMostWanted.Value && MostWantedManager.HasTarget)
        {
            string status = MostWantedManager.BountyCompleted
                ? (zh ? "✓ 已击杀" : "✓ CLAIMED")
                : $"{Plugin.MostWantedOrbMultiplier.Value:0.#}x Orb + {Plugin.MostWantedOrbProtectSec.Value:0}s Shield";
            lines.Add(zh
                ? $"[头号通缉] {MostWantedManager.TargetEnemyName} ({status})"
                : $"[MOST WANTED] {MostWantedManager.TargetEnemyName} ({status})");
        }

        if (lines.Count == 0)
        {
            lines.Add(zh ? "当前无激活事件（进入关卡后自动抽取）。" : "No active modifiers yet (rolls when level starts).");
        }

        return lines.ToArray();
    }
}
