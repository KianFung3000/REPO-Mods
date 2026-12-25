using System.Collections.Generic;
using UnityEngine;

namespace HostHUD;

internal static class UnifiedHud
{
    private static Texture2D? _bgTex;
    private static Texture2D? _dividerTex;
    private static Texture2D? _accentTex;
    private static Color _lastAccent;

    private static Font? _cjkFont;
    private static bool _cjkFontTried;

    private static GUIStyle? _titleStyle;
    private static GUIStyle? _dotsStyle;
    private static GUIStyle? _sectionStyle;
    private static GUIStyle? _bodyStyle;
    private static GUIStyle? _footerStyle;
    private static bool _stylesReady;
    private static HudLanguage _stylesLang;

    private static readonly Color[] PageAccents =
    {
        new Color(1.00f, 0.80f, 0.25f), // 0: Overview (Gold)
        new Color(1.00f, 0.52f, 0.24f), // 1: RoundChaos (Orange)
        new Color(0.32f, 0.86f, 1.00f), // 2: WeaponGrind (Cyan)
        new Color(0.32f, 0.92f, 0.56f), // 3: SquadBoard (Green)
        new Color(0.80f, 0.48f, 1.00f), // 4: PrankLoot & ShrinkCart (Purple)
        new Color(1.00f, 0.38f, 0.42f)  // 5: Survival / SoloSecondWind (Crimson)
    };

    private static Font? GetCjkFont()
    {
        if (_cjkFontTried) return _cjkFont;
        _cjkFontTried = true;

        try
        {
            string[] candidates = { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "PingFang SC", "Noto Sans CJK SC" };
            _cjkFont = Font.CreateDynamicFontFromOSFont(candidates, 13);
        }
        catch
        {
            _cjkFont = null;
        }
        return _cjkFont;
    }

    private static void EnsureStyles(bool zh, Color accent)
    {
        var desiredLang = zh ? HudLanguage.Chinese : HudLanguage.English;
        if (!_stylesReady || _bgTex == null || _dividerTex == null || _stylesLang != desiredLang)
        {
            if (_bgTex == null) _bgTex = MakeTex(new Color(0.07f, 0.08f, 0.12f, 0.88f));
            if (_dividerTex == null) _dividerTex = MakeTex(new Color(1f, 1f, 1f, 0.12f));

            Font? font = zh ? GetCjkFont() : null;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = font ?? GUI.skin.label.font,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = accent }
            };

            _dotsStyle = new GUIStyle(GUI.skin.label)
            {
                font = font ?? GUI.skin.label.font,
                fontSize = 12,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = new Color(0.75f, 0.78f, 0.86f) }
            };

            _sectionStyle = new GUIStyle(GUI.skin.label)
            {
                font = font ?? GUI.skin.label.font,
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                normal = { textColor = new Color(0.96f, 0.96f, 0.98f) }
            };

            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                font = font ?? GUI.skin.label.font,
                fontSize = 12,
                wordWrap = true,
                normal = { textColor = new Color(0.84f, 0.87f, 0.92f) }
            };

            _footerStyle = new GUIStyle(GUI.skin.label)
            {
                font = font ?? GUI.skin.label.font,
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.65f, 0.70f, 0.78f) }
            };

            _stylesLang = desiredLang;
            _stylesReady = true;
        }

        if (_accentTex == null || _lastAccent != accent)
        {
            _accentTex = MakeTex(accent);
            _lastAccent = accent;
            if (_titleStyle != null) _titleStyle.normal.textColor = accent;
        }
    }

    private static Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        tex.hideFlags = HideFlags.HideAndDontSave;
        return tex;
    }

    public static void Draw()
    {
        if (Event.current == null || Event.current.type != EventType.Repaint) return;
        if (!Plugin.ShouldShowHud()) return;

        bool zh = Plugin.Language.Value == HudLanguage.Chinese;
        int page = Plugin.WrapPage(Plugin.CurrentPageIndex, Plugin.TotalPages);
        Color accent = PageAccents[page];
        EnsureStyles(zh, accent);

        string pageTitle = GetPageTitle(page, zh);
        var lines = BuildPageLines(page, zh);

        float scale = Mathf.Clamp(Plugin.HudScale.Value, 0.6f, 2.0f);
        float width = 430f;
        float padding = 12f;
        float contentWidth = width - padding * 2f;

        // Calculate dynamic height cleanly for wrapped lines
        float bodyHeight = 0f;
        var lineHeights = new float[lines.Count];
        for (int i = 0; i < lines.Count; i++)
        {
            var style = lines[i].StartsWith("[") || lines[i].StartsWith("#") ? _sectionStyle! : _bodyStyle!;
            float h = Mathf.Max(18f, style.CalcHeight(new GUIContent(lines[i]), contentWidth));
            lineHeights[i] = h;
            bodyHeight += h + 3f;
        }

        float headerHeight = 26f;
        float footerHeight = 22f;
        float height = 3f + padding + headerHeight + 8f + bodyHeight + 8f + footerHeight + padding * 0.6f;

        float screenW = Screen.width / scale;
        float x = Plugin.Anchor.Value switch
        {
            HudAnchor.TopLeft => 16f + Plugin.HudOffsetX.Value,
            HudAnchor.TopCenter => (screenW - width) * 0.5f + Plugin.HudOffsetX.Value,
            _ => screenW - width - 16f + Plugin.HudOffsetX.Value
        };
        float y = 16f + Plugin.HudOffsetY.Value;

        var prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

        try
        {
            GUI.DrawTexture(new Rect(x, y, width, height), _bgTex);
            GUI.DrawTexture(new Rect(x, y, width, 3f), _accentTex);

            float curY = y + 3f + padding * 0.7f;
            GUI.Label(new Rect(x + padding, curY, width - 110f, headerHeight), $"HOST HUD  •  {page + 1}/{Plugin.TotalPages} {pageTitle}", _titleStyle);
            GUI.Label(new Rect(x + padding, curY, contentWidth, headerHeight), BuildPageDots(page, Plugin.TotalPages), _dotsStyle);

            curY += headerHeight + 3f;
            GUI.DrawTexture(new Rect(x + padding, curY, contentWidth, 1f), _dividerTex);
            curY += 6f;

            for (int i = 0; i < lines.Count; i++)
            {
                var style = lines[i].StartsWith("[") || lines[i].StartsWith("#") ? _sectionStyle! : _bodyStyle!;
                GUI.Label(new Rect(x + padding, curY, contentWidth, lineHeights[i]), lines[i], style);
                curY += lineHeights[i] + 3f;
            }

            curY += 3f;
            GUI.DrawTexture(new Rect(x + padding, curY, contentWidth, 1f), _dividerTex);
            curY += 4f;

            string kToggle = FormatKeyLabel(Plugin.ToggleKey.Value);
            string kPrev = FormatKeyLabel(Plugin.PrevPageKey.Value);
            string kNext = FormatKeyLabel(Plugin.NextPageKey.Value);
            string footer = zh
                ? $"[{kToggle}] 隐藏    [{kPrev}] ◀ 上一页  |  下一页 ▶ [{kNext}]"
                : $"[{kToggle}] Hide    [{kPrev}] ◀ Prev  |  Next ▶ [{kNext}]";
            GUI.Label(new Rect(x + padding, curY, contentWidth, footerHeight), footer, _footerStyle);
        }
        finally
        {
            GUI.matrix = prevMatrix;
        }
    }

    private static string FormatKeyLabel(KeyCode key)
    {
        return key switch
        {
            KeyCode.LeftBracket => "[",
            KeyCode.RightBracket => "]",
            KeyCode.LeftArrow => "←",
            KeyCode.RightArrow => "→",
            _ => key.ToString()
        };
    }

    private static string GetPageTitle(int page, bool zh)
    {
        return page switch
        {
            0 => zh ? "总览" : "Overview",
            1 => zh ? "回合乱斗 & 通缉" : "RoundChaos & Bounty",
            2 => zh ? "武器成长 & 进化" : "WeaponGrind",
            3 => zh ? "小队战绩 & 超载" : "SquadBoard",
            4 => zh ? "整活 & 缩车" : "PrankLoot & ShrinkCart",
            5 => zh ? "存活 & 绝境" : "Survival Clutch",
            _ => "Overview"
        };
    }

    private static List<string> BuildPageLines(int page, bool zh)
    {
        var list = new List<string>(14);
        switch (page)
        {
            case 0:
                list.Add((zh ? "[乱斗] " : "[CHAOS] ") + ModBridgeClient.GetOverview("RoundChaos", zh));
                list.Add((zh ? "[武器] " : "[WEAPON] ") + ModBridgeClient.GetOverview("WeaponGrind", zh));
                list.Add((zh ? "[小队] " : "[SQUAD] ") + ModBridgeClient.GetOverview("SquadBoard", zh));
                list.Add((zh ? "[整活] " : "[PRANK] ") + ModBridgeClient.GetOverview("PrankLoot", zh));
                list.Add((zh ? "[缩车] " : "[CART] ") + ModBridgeClient.GetOverview("ShrinkCart", zh));
                list.Add((zh ? "[存活] " : "[CLUTCH] ") + ModBridgeClient.GetOverview("SoloSecondWind", zh));
                break;

            case 1:
                list.AddRange(ModBridgeClient.GetLines("RoundChaos", zh));
                break;

            case 2:
                list.AddRange(ModBridgeClient.GetLines("WeaponGrind", zh));
                break;

            case 3:
                list.AddRange(ModBridgeClient.GetLines("SquadBoard", zh));
                break;

            case 4:
                list.AddRange(ModBridgeClient.GetLines("PrankLoot", zh));
                list.AddRange(ModBridgeClient.GetLines("ShrinkCart", zh));
                break;

            case 5:
                list.AddRange(ModBridgeClient.GetLines("SoloSecondWind", zh));
                break;
        }
        return list;
    }

    public static string BuildPageDots(int currentPage, int totalPages)
    {
        var chars = new char[totalPages];
        for (int i = 0; i < totalPages; i++)
        {
            chars[i] = i == currentPage ? '●' : '○';
        }
        return new string(chars);
    }
}
