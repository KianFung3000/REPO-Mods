using System.Collections.Generic;
using UnityEngine;

namespace PrankLoot;

public static class HudBridge
{
    public static string GetOverviewLine(bool zh)
    {
        if (!Plugin.Enabled.Value) return zh ? "整活宝物: 已禁用" : "Pranks: Disabled";

        var pranks = PrankManager.GetPrankStatusSnapshot();
        var mimics = PrankManager.GetActiveMimicTimers();

        int armed = 0;
        for (int i = 0; i < pranks.Count; i++)
        {
            if (pranks[i].Status == "Armed") armed++;
        }

        string cartState = RunawayCartManager.IsBolting
            ? (zh ? $"推车暴走 {Mathf.CeilToInt(RunawayCartManager.BoltTimeRemaining)}s!" : $"Cart Bolting {Mathf.CeilToInt(RunawayCartManager.BoltTimeRemaining)}s!")
            : RunawayCartManager.IsArmedForLevel
                ? (zh ? "叛逆推车: 待命" : "Runaway Cart: Armed")
                : (zh ? "叛逆推车: 无" : "Runaway Cart: Idle");

        string mimicTag = mimics.Count > 0
            ? (zh ? $"  |  宝箱怪 {Mathf.CeilToInt(mimics[0])}s!" : $"  |  MIMIC {Mathf.CeilToInt(mimics[0])}s!")
            : "";

        return zh
            ? $"剩余整活: {armed}/{pranks.Count}  |  {cartState}{mimicTag}"
            : $"Armed: {armed}/{pranks.Count}  |  {cartState}{mimicTag}";
    }

    public static string[] GetPageLines(bool zh)
    {
        var lines = new List<string>(10);
        if (!Plugin.Enabled.Value)
        {
            lines.Add(zh ? "PrankLoot 当前已禁用。" : "PrankLoot is currently disabled.");
            return lines.ToArray();
        }

        var pranks = PrankManager.GetPrankStatusSnapshot();
        if (pranks.Count == 0)
        {
            lines.Add(zh ? "[整活宝物] 本关尚未布置（进入关卡 2.5s 后自动武装）。" : "[PRANK VALUABLES] None armed yet (arms ~2.5s into level).");
        }
        else
        {
            lines.Add(zh ? $"[整活宝物] 本关共 {pranks.Count} 件（完整类型）：" : $"[PRANK VALUABLES] {pranks.Count} rolled this level:");
            for (int i = 0; i < pranks.Count; i++)
            {
                string typeName = FormatPrankName(pranks[i].Type, zh);
                string status = pranks[i].Status;
                lines.Add($"  • {typeName}  [{status}]");
            }
        }

        var mimics = PrankManager.GetActiveMimicTimers();
        for (int i = 0; i < mimics.Count; i++)
        {
            lines.Add(zh
                ? $"[宝箱怪追猎中] 剩余 {Mathf.CeilToInt(mimics[i])} 秒后消失!"
                : $"[ACTIVE MIMIC HUNT] {Mathf.CeilToInt(mimics[i])}s remaining before despawn!");
        }

        string cartLine;
        if (!Plugin.EnableRunawayCart.Value)
            cartLine = zh ? "[叛逆推车] 已关闭" : "[RUNAWAY CART] Disabled";
        else if (RunawayCartManager.IsBolting)
            cartLine = zh ? $"[叛逆推车] 飙车暴走中! 剩余 {RunawayCartManager.BoltTimeRemaining:0.0}s" : $"[RUNAWAY CART] BOLTING! {RunawayCartManager.BoltTimeRemaining:0.0}s left";
        else if (RunawayCartManager.IsArmedForLevel)
            cartLine = zh ? "[叛逆推车] 本关已潜伏（拉装货推车时随时暴走 5s）" : "[RUNAWAY CART] Armed this level (5s bolt + pit teleport)";
        else if (RunawayCartManager.HasTriggeredThisLevel)
            cartLine = zh ? "[叛逆推车] 本关已触发完毕" : "[RUNAWAY CART] Already triggered this level";
        else
            cartLine = zh ? "[叛逆推车] 本关未抽中（安全）" : "[RUNAWAY CART] Not rolled this level (safe)";

        lines.Add(cartLine);
        return lines.ToArray();
    }

    private static string FormatPrankName(PrankType type, bool zh)
    {
        return type switch
        {
            PrankType.AmbushBonk => zh ? "贴脸撞飞 (Ambush Bonk)" : "Ambush Bonk (0 HP)",
            PrankType.LeadBrick => zh ? "突然变铅球 (Lead Brick)" : "Lead Brick (10x Mass)",
            PrankType.RunawayHopper => zh ? "长腿逃跑 (Runaway Hopper)" : "Runaway Hopper (4s)",
            PrankType.BeybladeSpin => zh ? "电钻陀螺 (Beyblade Spin)" : "Beyblade Spin (3s)",
            PrankType.DelayedAmbush => zh ? "延迟回马枪 (Delayed Ambush)" : "Delayed Ambush (5-8s)",
            PrankType.ArmedValuable => zh ? "武装宝物 (Armed Valuable)" : "Armed Valuable (10 HP Gun)",
            PrankType.MimicMonster => zh ? "宝箱怪 (Mimic Monster)" : "Mimic Monster (60s Hunt)",
            PrankType.LootVortex => zh ? "黑洞磁铁 (Loot Vortex)" : "Loot Vortex (4s Clump)",
            _ => type.ToString()
        };
    }
}
