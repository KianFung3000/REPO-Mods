using System;
using System.Collections.Generic;
using System.Reflection;

namespace HostHUD;

internal static class ModBridgeClient
{
    private sealed class BridgeHandle
    {
        public Func<bool, string>? GetOverview;
        public Func<bool, string[]>? GetLines;
    }

    private static bool _initialized;
    private static readonly Dictionary<string, BridgeHandle> Handles = new(StringComparer.OrdinalIgnoreCase);

    private static readonly string[] ModNamespaces =
    {
        "RoundChaos",
        "WeaponGrind",
        "SquadBoard",
        "PrankLoot",
        "ShrinkCart",
        "SoloSecondWind"
    };

    private static void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        try
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var ns in ModNamespaces)
            {
                string typeName = $"{ns}.HudBridge";
                for (int i = 0; i < assemblies.Length; i++)
                {
                    Type? t = null;
                    try { t = assemblies[i].GetType(typeName, false); }
                    catch { }

                    if (t == null) continue;

                    var mOverview = t.GetMethod("GetOverviewLine", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(bool) }, null);
                    var mLines = t.GetMethod("GetPageLines", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(bool) }, null);

                    var handle = new BridgeHandle
                    {
                        GetOverview = mOverview != null ? (Func<bool, string>)Delegate.CreateDelegate(typeof(Func<bool, string>), mOverview) : null,
                        GetLines = mLines != null ? (Func<bool, string[]>)Delegate.CreateDelegate(typeof(Func<bool, string[]>), mLines) : null
                    };
                    Handles[ns] = handle;
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"HostHUD bridge discovery warning: {ex.Message}");
        }
    }

    public static string GetOverview(string modNamespace, bool zh)
    {
        EnsureInitialized();
        if (!Handles.TryGetValue(modNamespace, out var h) || h.GetOverview == null)
        {
            return zh ? "未安装 / 未启用" : "Not installed";
        }

        try
        {
            return h.GetOverview(zh) ?? "";
        }
        catch
        {
            return zh ? "读取中..." : "Loading...";
        }
    }

    public static string[] GetLines(string modNamespace, bool zh)
    {
        EnsureInitialized();
        if (!Handles.TryGetValue(modNamespace, out var h) || h.GetLines == null)
        {
            return new[] { zh ? $"{modNamespace} 未安装或版本过旧。" : $"{modNamespace} is not installed." };
        }

        try
        {
            return h.GetLines(zh) ?? Array.Empty<string>();
        }
        catch
        {
            return new[] { zh ? "读取状态中..." : "Reading state..." };
        }
    }
}
