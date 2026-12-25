using System.Collections.Generic;

namespace ShrinkCart;

public static class HudBridge
{
    public static string GetOverviewLine(bool zh)
    {
        if (!Plugin.Enabled.Value) return zh ? "缩车: 已禁用" : "ShrinkCart: Disabled";
        return zh
            ? $"缩放 {Plugin.ShrinkScale.Value:0.##}x • 车内缩小中: {ShrinkManager.ActiveShrunkCount} 件"
            : $"Scale {Plugin.ShrinkScale.Value:0.##}x • Shrunk in cart: {ShrinkManager.ActiveShrunkCount}";
    }

    public static string[] GetPageLines(bool zh)
    {
        var lines = new List<string>(4);
        if (!Plugin.Enabled.Value)
        {
            lines.Add(zh ? "[缩车] ShrinkCart 当前已禁用。" : "[SHRINKCART] Disabled.");
            return lines.ToArray();
        }

        lines.Add(zh
            ? $"[缩车] 缩放倍率: {Plugin.ShrinkScale.Value:0.##}x  |  出车缓冲: {Plugin.OutOfCartGraceSeconds.Value:0.#}s"
            : $"[SHRINKCART] Scale: {Plugin.ShrinkScale.Value:0.##}x  |  Out-of-Cart Grace: {Plugin.OutOfCartGraceSeconds.Value:0.#}s");
        lines.Add(zh
            ? $"  当前缩小物品: {ShrinkManager.ActiveShrunkCount} 件  |  防撞静音: {(Plugin.SilenceCartCollisionSounds.Value ? "开" : "关")}  |  冲刺同步: {(Plugin.EnableCartSprintSync.Value ? "开" : "关")}"
            : $"  Active Shrunk Items: {ShrinkManager.ActiveShrunkCount}  |  Silent Collisions: {(Plugin.SilenceCartCollisionSounds.Value ? "ON" : "OFF")}  |  SprintSync: {(Plugin.EnableCartSprintSync.Value ? "ON" : "OFF")}");
        return lines.ToArray();
    }
}
