using UnityEngine;

namespace RoundChaos;

internal static class EventHud
{
    private static Texture2D? _bgTex;
    private static Texture2D? _accentTex;
    private static Color _lastAccent;
    private static Font? _cjkFont;
    private static bool _cjkFontTried;

    private static GUIStyle? _titleStyle;
    private static GUIStyle? _worldTitleStyle;
    private static GUIStyle? _escapeTitleStyle;
    private static GUIStyle? _descStyle;
    private static GUIStyle? _hintStyle;
    private static bool _stylesReady;
    private static EventLanguage _stylesLang;

    private static Font? GetCjkFont()
    {
        if (_cjkFontTried) return _cjkFont;
        _cjkFontTried = true;

        try
        {
            string[] candidates = { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "PingFang SC", "Noto Sans CJK SC" };
            _cjkFont = Font.CreateDynamicFontFromOSFont(candidates, 14);
        }
        catch
        {
            _cjkFont = null;
        }

        return _cjkFont;
    }

    private static void EnsureStyles(bool zh, Color accent)
    {
        var desiredLang = zh ? EventLanguage.Chinese : EventLanguage.English;
        if (!_stylesReady || _bgTex == null || _stylesLang != desiredLang)
        {
            if (_bgTex == null)
                _bgTex = MakeTex(new Color(0.08f, 0.09f, 0.13f, 0.84f));

            Font? font = zh ? GetCjkFont() : null;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = font ?? GUI.skin.label.font,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = accent }
            };

            _worldTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = font ?? GUI.skin.label.font,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.45f, 0.78f, 1.0f) }
            };

            _escapeTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = font ?? GUI.skin.label.font,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1.0f, 0.36f, 0.38f) }
            };

            _descStyle = new GUIStyle(GUI.skin.label)
            {
                font = font ?? GUI.skin.label.font,
                fontSize = 12,
                normal = { textColor = new Color(0.88f, 0.90f, 0.94f) }
            };

            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                font = font ?? GUI.skin.label.font,
                fontSize = 11,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = new Color(0.68f, 0.72f, 0.78f) }
            };

            _stylesLang = desiredLang;
            _stylesReady = true;
        }

        if (_accentTex == null || _lastAccent != accent)
        {
            _accentTex = MakeTex(accent);
            _lastAccent = accent;
            if (_titleStyle != null)
                _titleStyle.normal.textColor = accent;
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
        if (!EventManager.ShouldShowHud()) return;

        bool zh = Plugin.Language.Value == EventLanguage.Chinese;
        var evt = EventManager.CurrentEvent;
        var worldEvt = EventManager.CurrentWorldEvent;
        var escapeEvt = EventManager.CurrentEscapePanic;
        bool hasSlot1 = evt != LevelEventType.None;
        bool hasSlot2 = worldEvt != WorldEventType.None;
        bool hasSlot3 = escapeEvt != EscapePanicType.None;

        var (name1, desc1, accent1) = EventManager.GetEventMeta(evt, zh);
        var (name2, desc2, accent2) = EventManager.GetWorldEventMeta(worldEvt, zh);
        var (name3, desc3, accent3) = EventManager.GetEscapePanicMeta(escapeEvt, zh);
        Color primaryAccent = hasSlot3 ? accent3 : (hasSlot1 ? accent1 : accent2);
        EnsureStyles(zh, primaryAccent);
        if (_worldTitleStyle != null)
            _worldTitleStyle.normal.textColor = accent2;
        if (_escapeTitleStyle != null)
            _escapeTitleStyle.normal.textColor = accent3;

        string extraStatus = "";
        if (evt == LevelEventType.CleanRunBonus)
        {
            extraStatus = EventManager.AnyPlayerDiedThisLevel
                ? (zh ? " (已失效)" : " (FAILED)")
                : (zh ? " (0死亡保持中)" : " (0 deaths so far)");
        }
        else if ((evt == LevelEventType.BountyHunt || evt == LevelEventType.TitanBounty) && EventManager.TotalBountyEarnedK > 0)
        {
            extraStatus = zh
                ? $" (已赚 +${EventManager.TotalBountyEarnedK}K)"
                : $" (Earned +${EventManager.TotalBountyEarnedK}K)";
        }

        string worldStatus = "";
        if (worldEvt == WorldEventType.HotPotato && EventManager.IsHotPotatoActive)
        {
            int sec = Mathf.Max(1, Mathf.CeilToInt(EventManager.HotPotatoTimeLeft));
            worldStatus = zh
                ? $"  [{EventManager.HotPotatoHolderName} • {sec}秒!]"
                : $"  [{EventManager.HotPotatoHolderName} • {sec}s!]";
        }

        string escapeStatus = "";
        if (escapeEvt == EscapePanicType.ExpressEscape)
        {
            if (EventManager.ExpressSucceeded)
                escapeStatus = zh ? $" (成功 +${Plugin.ExpressEscapeBonusK.Value}K!)" : $" (SUCCESS +${Plugin.ExpressEscapeBonusK.Value}K!)";
            else if (EventManager.ExpressFailed)
                escapeStatus = zh ? " (已超时)" : " (EXPIRED)";
            else
                escapeStatus = zh ? $" ({Mathf.CeilToInt(EventManager.ExpressTimeLeft)}秒!)" : $" ({Mathf.CeilToInt(EventManager.ExpressTimeLeft)}s left!)";
        }
        else if (escapeEvt == EscapePanicType.AdrenalineEscape && EventManager.TotalEscapeBonusK > 0)
        {
            escapeStatus = zh ? $" (已赚 +${EventManager.TotalEscapeBonusK}K)" : $" (Earned +${EventManager.TotalEscapeBonusK}K)";
        }

        bool hasBounty = Plugin.EnableMostWanted.Value && MostWantedManager.HasTarget;
        int slotCount = (hasSlot1 ? 1 : 0) + (hasSlot2 ? 1 : 0) + (hasSlot3 ? 1 : 0);
        float scale = Mathf.Clamp(Plugin.HudScale.Value, 0.6f, 2.0f);
        float width = 460f;
        float height = 10f + slotCount * 42f + (hasBounty ? 24f : 0f);
        float padding = 10f;

        float screenW = Screen.width / scale;
        float x = (screenW - width) * 0.5f + Plugin.HudOffsetX.Value;
        float y = 16f + Plugin.HudOffsetY.Value;

        var prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

        try
        {
            GUI.DrawTexture(new Rect(x, y, width, height), _bgTex);
            GUI.DrawTexture(new Rect(x, y, width, 3f), _accentTex);

            string hint = $"[{Plugin.ToggleHudKey.Value}] Hide";
            GUI.Label(new Rect(x + padding, y + 6f, width - padding * 2f, 20f), hint, _hintStyle);

            float curY = y + 6f;
            if (hasSlot1)
            {
                string tag1 = zh ? $"乱斗 • {name1}{extraStatus}" : $"CHAOS • {name1}{extraStatus}";
                GUI.Label(new Rect(x + padding, curY, width - 85f, 20f), tag1, _titleStyle);
                GUI.Label(new Rect(x + padding, curY + 20f, width - padding * 2f, 20f), desc1, _descStyle);
                curY += 42f;
            }

            if (hasSlot2)
            {
                string tag2 = zh ? $"世界 • {name2}{worldStatus}" : $"WORLD • {name2}{worldStatus}";
                GUI.Label(new Rect(x + padding, curY, width - 85f, 20f), tag2, _worldTitleStyle);
                GUI.Label(new Rect(x + padding, curY + 20f, width - padding * 2f, 20f), desc2, _descStyle);
                curY += 42f;
            }

            if (hasSlot3)
            {
                string tag3 = zh ? $"撤离 • {name3}{escapeStatus}" : $"ESCAPE • {name3}{escapeStatus}";
                GUI.Label(new Rect(x + padding, curY, width - 85f, 20f), tag3, _escapeTitleStyle);
                GUI.Label(new Rect(x + padding, curY + 20f, width - padding * 2f, 20f), desc3, _descStyle);
                curY += 42f;
            }

            if (hasBounty)
            {
                string status = MostWantedManager.BountyCompleted
                    ? (zh ? "✓ 已击杀" : "✓ CLAIMED")
                    : $"{Plugin.MostWantedOrbMultiplier.Value:0.#}x";
                string bountyText = zh
                    ? $"通缉 • {MostWantedManager.TargetEnemyName} ({status})"
                    : $"WANTED • {MostWantedManager.TargetEnemyName} ({status})";
                GUI.Label(new Rect(x + padding, curY + 2f, width - padding * 2f, 20f), bountyText, _descStyle);
            }
        }
        finally
        {
            GUI.matrix = prevMatrix;
        }
    }
}
