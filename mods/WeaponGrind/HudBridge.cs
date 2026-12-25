using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponGrind;

public static class HudBridge
{
    public static string GetOverviewLine(bool zh)
    {
        if (!Plugin.Enabled.Value) return zh ? "武器成长: 已禁用" : "Weapons: Disabled";

        bool hasHeld = WeaponXPManager.TryGetHeldWeaponHudInfo(
            out string heldKey, out string heldName, out bool heldIsMelee, out WeaponProgress heldProg);

        int streak = WeaponXPManager.GetLocalPlayerStreak();
        string streakTag = streak >= Plugin.KillstreakStartThreshold.Value
            ? $"  |  {streak} {(zh ? "连杀" : "streak")}"
            : "";

        if (hasHeld)
        {
            string evoTag = "";
            if (heldProg.Level >= Plugin.EvolutionUnlockLevel.Value)
            {
                var evos = WeaponXPManager.GetOrRollEvolutions(heldKey, heldIsMelee, PlayerAvatar.instance, announceIfNew: false);
                if (evos.HasAny)
                {
                    evoTag = evos.IsAscended
                        ? $" [{WeaponXPManager.GetCompactEvolutionName(evos.Primary)} + {WeaponXPManager.GetCompactEvolutionName(evos.Secondary)}]"
                        : $" [{WeaponXPManager.GetEvolutionName(evos.Primary)}]";
                }
            }
            int req = WeaponXPManager.GetXPForNextLevel(heldProg.Level);
            string xpText = (Plugin.MaxLevel.Value > 0 && heldProg.Level >= Plugin.MaxLevel.Value)
                ? "MAX"
                : $"{heldProg.CurrentXP}/{req}";
            return $"{heldName} Lv.{heldProg.Level} ({xpText}){evoTag}{streakTag}";
        }

        var top = WeaponXPManager.GetTopProgress(1);
        if (top.Count > 0)
        {
            var (_, prog) = top[0];
            return zh
                ? $"最高: {prog.DisplayName} Lv.{prog.Level}{streakTag}"
                : $"Top: {prog.DisplayName} Lv.{prog.Level}{streakTag}";
        }

        return zh ? "暂无武器经验" : "No weapon XP earned yet";
    }

    public static string[] GetPageLines(bool zh)
    {
        var lines = new List<string>(10);
        if (!Plugin.Enabled.Value)
        {
            lines.Add(zh ? "WeaponGrind 当前已禁用。" : "WeaponGrind is currently disabled.");
            return lines.ToArray();
        }

        int streak = WeaponXPManager.GetLocalPlayerStreak();
        if (streak >= Plugin.KillstreakStartThreshold.Value)
        {
            lines.Add(zh ? $"[连杀] 当前 {streak} 连杀加速中!" : $"[STREAK] {streak} Kill Streak Active!");
        }

        bool hasHeld = WeaponXPManager.TryGetHeldWeaponHudInfo(
            out string heldKey, out string heldName, out bool heldIsMelee, out WeaponProgress heldProg);

        if (hasHeld)
        {
            int req = WeaponXPManager.GetXPForNextLevel(heldProg.Level);
            bool isMax = Plugin.MaxLevel.Value > 0 && heldProg.Level >= Plugin.MaxLevel.Value;
            int dmgPct = Mathf.RoundToInt(heldProg.Level * Plugin.DamageBonusPerLevel.Value * 100f);
            int batPct = Mathf.RoundToInt(WeaponXPManager.GetBatteryReduction(heldKey) * 100f);
            string healText = heldIsMelee && Plugin.MeleeHealOnKillPerLevel.Value > 0
                ? $", +{heldProg.Level * Plugin.MeleeHealOnKillPerLevel.Value} HP/kill"
                : "";
            lines.Add(zh
                ? $"[手持] {heldName}  Lv.{heldProg.Level}  ({(isMax ? "MAX" : $"{heldProg.CurrentXP}/{req} XP")})"
                : $"[HELD] {heldName}  Lv.{heldProg.Level}  ({(isMax ? "MAX" : $"{heldProg.CurrentXP}/{req} XP")})");
            lines.Add($"  +{dmgPct}% DMG, -{batPct}% Drain{healText}");

            if (heldProg.Level >= Plugin.EvolutionUnlockLevel.Value)
            {
                var evos = WeaponXPManager.GetOrRollEvolutions(heldKey, heldIsMelee, PlayerAvatar.instance, announceIfNew: false);
                if (evos.IsAscended)
                {
                    lines.Add($"  [ASCENDED] {WeaponXPManager.GetCompactEvolutionName(evos.Primary)} + {WeaponXPManager.GetCompactEvolutionName(evos.Secondary)}");
                }
                else if (evos.HasAny)
                {
                    lines.Add($"  [EVO] {WeaponXPManager.GetEvolutionName(evos.Primary)} — {WeaponXPManager.GetEvolutionShortDesc(evos.Primary)}");
                }
            }
        }

        var topList = WeaponXPManager.GetTopProgress(5);
        if (hasHeld)
        {
            topList.RemoveAll(x => string.Equals(x.Key, heldKey, StringComparison.OrdinalIgnoreCase));
        }

        if (topList.Count > 0)
        {
            lines.Add(zh ? "[本局武器排行]" : "[TOP WEAPONS]");
            int cap = Math.Min(4, topList.Count);
            for (int i = 0; i < cap; i++)
            {
                var (_, w) = topList[i];
                int req = WeaponXPManager.GetXPForNextLevel(w.Level);
                bool isMax = Plugin.MaxLevel.Value > 0 && w.Level >= Plugin.MaxLevel.Value;
                lines.Add($"  • {w.DisplayName}  Lv.{w.Level} ({(isMax ? "MAX" : $"{w.CurrentXP}/{req}")})");
            }
        }

        if (lines.Count == 0)
        {
            lines.Add(zh ? "使用枪械或近战击杀怪物即可获得经验。" : "Kill or assist against monsters with weapons to earn XP.");
        }

        return lines.ToArray();
    }
}
