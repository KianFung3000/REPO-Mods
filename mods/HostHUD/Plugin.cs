using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace HostHUD;

public enum HudLanguage
{
    English,
    Chinese
}

public enum HudAnchor
{
    TopRight,
    TopLeft,
    TopCenter
}

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "local.hosthud";
    public const string PluginName = "HostHUD";
    public const string PluginVersion = "1.0.1";

    internal static ManualLogSource Log = null!;
    internal static Plugin Instance = null!;

    internal static ConfigEntry<bool> Enabled = null!;
    internal static ConfigEntry<bool> ShowOnStart = null!;
    internal static ConfigEntry<HudLanguage> Language = null!;
    internal static ConfigEntry<KeyCode> ToggleKey = null!;
    internal static ConfigEntry<KeyCode> PrevPageKey = null!;
    internal static ConfigEntry<KeyCode> NextPageKey = null!;

    internal static ConfigEntry<HudAnchor> Anchor = null!;
    internal static ConfigEntry<float> HudOffsetX = null!;
    internal static ConfigEntry<float> HudOffsetY = null!;
    internal static ConfigEntry<float> HudScale = null!;

    internal static bool IsVisible { get; private set; } = true;
    internal static int CurrentPageIndex { get; private set; }
    public const int TotalPages = 6;

    private static readonly AccessTools.FieldRef<ChatManager, bool> ChatActiveField =
        AccessTools.FieldRefAccess<ChatManager, bool>("chatActive");
    private static readonly AccessTools.FieldRef<MenuManager, MenuPage> CurrentMenuPageField =
        AccessTools.FieldRefAccess<MenuManager, MenuPage>("currentMenuPage");

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        BindConfig();
        IsVisible = ShowOnStart.Value;

        Log.LogInfo($"{PluginName} v{PluginVersion} loaded (100% host-only unified HUD: [{ToggleKey.Value}] Toggle, [{PrevPageKey.Value}] Prev, [{NextPageKey.Value}] Next).");
    }

    private void Update()
    {
        if (!Enabled.Value) return;
        if (!CanAcceptHotkeys()) return;

        if (ToggleKey.Value != KeyCode.None && UnityInput.Current.GetKeyDown(ToggleKey.Value))
        {
            IsVisible = !IsVisible;
        }
        else if (IsVisible)
        {
            if (PrevPageKey.Value != KeyCode.None && UnityInput.Current.GetKeyDown(PrevPageKey.Value))
            {
                CurrentPageIndex = WrapPage(CurrentPageIndex - 1, TotalPages);
            }
            else if (NextPageKey.Value != KeyCode.None && UnityInput.Current.GetKeyDown(NextPageKey.Value))
            {
                CurrentPageIndex = WrapPage(CurrentPageIndex + 1, TotalPages);
            }
        }
    }

    private void OnGUI()
    {
        if (!Enabled.Value || !IsVisible) return;
        UnifiedHud.Draw();
    }

    public static int WrapPage(int index, int total)
    {
        if (total <= 0) return 0;
        int m = index % total;
        return m < 0 ? m + total : m;
    }

    internal static bool ShouldShowHud()
    {
        try
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return false;
            if (!SemiFunc.RunIsLevel() && !SemiFunc.RunIsShop() && !SemiFunc.RunIsLobby()) return false;
            if (MenuManager.instance != null && CurrentMenuPageField(MenuManager.instance) != null) return false;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool CanAcceptHotkeys()
    {
        try
        {
            if (!ShouldShowHud()) return false;
            if (ChatManager.instance != null && ChatActiveField(ChatManager.instance)) return false;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void BindConfig()
    {
        Enabled = Config.Bind("1. General", "Enabled", true, "Enable or disable the unified HostHUD overlay.");
        ShowOnStart = Config.Bind("1. General", "Show On Start", true, "Whether HostHUD starts visible when entering a game.");
        Language = Config.Bind("1. General", "Language", HudLanguage.English, "Display language for HostHUD (English or Chinese).");

        ToggleKey = Config.Bind("2. Controls", "Toggle HUD Key", KeyCode.F9, "Hotkey to toggle HostHUD on/off (default F9).");
        PrevPageKey = Config.Bind("2. Controls", "Previous Page Key", KeyCode.LeftBracket, "Hotkey to flip to the previous page while HostHUD is open (default [).");
        NextPageKey = Config.Bind("2. Controls", "Next Page Key", KeyCode.RightBracket, "Hotkey to flip to the next page while HostHUD is open (default ]).");

        Anchor = Config.Bind("3. Layout", "HUD Anchor", HudAnchor.TopRight, "Screen corner/edge anchor for HostHUD (TopRight, TopLeft, TopCenter).");
        HudOffsetX = Config.Bind("3. Layout", "HUD Offset X", 0f, new ConfigDescription("Horizontal pixel offset from anchor.", new AcceptableValueRange<float>(-1200f, 1200f)));
        HudOffsetY = Config.Bind("3. Layout", "HUD Offset Y", 0f, new ConfigDescription("Vertical pixel offset from anchor.", new AcceptableValueRange<float>(-200f, 800f)));
        HudScale = Config.Bind("3. Layout", "HUD Scale", 1.0f, new ConfigDescription("Scale multiplier for HostHUD.", new AcceptableValueRange<float>(0.6f, 2.0f)));
    }
}
