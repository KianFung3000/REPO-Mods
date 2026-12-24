using UnityEngine;

namespace SquadBoard;

internal static class StepHud
{
    private static Texture2D? _bgTex;
    private static Texture2D? _accentTex;
    private static Texture2D? _rowTex;
    private static Font? _cjkFont;
    private static bool _cjkFontTried;

    private static GUIStyle? _headerStyle;
    private static GUIStyle? _subHeaderStyle;
    private static GUIStyle? _streakStyle;
    private static GUIStyle? _nameStyle;
    private static GUIStyle? _detailStyle;
    private static GUIStyle? _titleBadgeStyle;
    private static GUIStyle? _shameBadgeStyle;
    private static bool _stylesReady;
    private static ReportLanguage _stylesLang;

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

    private static void EnsureStyles(bool zh)
    {
        var desiredLang = zh ? ReportLanguage.Chinese : ReportLanguage.English;
        if (_stylesReady && _bgTex != null && _stylesLang == desiredLang) return;

        if (_bgTex == null)
        {
            _bgTex = MakeTex(new Color(0.08f, 0.11f, 0.10f, 0.84f));
            _accentTex = MakeTex(new Color(0.03f, 0.76f, 0.38f, 0.95f)); // Emerald green accent
            _rowTex = MakeTex(new Color(1f, 1f, 1f, 0.06f));
        }

        Font? font = zh ? GetCjkFont() : null;

        _headerStyle = new GUIStyle(GUI.skin.label)
        {
            font = font ?? GUI.skin.label.font,
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.20f, 0.92f, 0.52f) }
        };

        _subHeaderStyle = new GUIStyle(GUI.skin.label)
        {
            font = font ?? GUI.skin.label.font,
            fontSize = 11,
            alignment = TextAnchor.MiddleRight,
            normal = { textColor = new Color(0.70f, 0.75f, 0.72f) }
        };

        _streakStyle = new GUIStyle(GUI.skin.label)
        {
            font = font ?? GUI.skin.label.font,
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1.0f, 0.78f, 0.28f) }
        };

        _nameStyle = new GUIStyle(GUI.skin.label)
        {
            font = font ?? GUI.skin.label.font,
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        _detailStyle = new GUIStyle(GUI.skin.label)
        {
            font = font ?? GUI.skin.label.font,
            fontSize = 11,
            normal = { textColor = new Color(0.82f, 0.88f, 0.85f) }
        };

        _titleBadgeStyle = new GUIStyle(GUI.skin.label)
        {
            font = font ?? GUI.skin.label.font,
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight,
            normal = { textColor = new Color(1.0f, 0.82f, 0.30f) }
        };

        _shameBadgeStyle = new GUIStyle(GUI.skin.label)
        {
            font = font ?? GUI.skin.label.font,
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1.0f, 0.48f, 0.54f) }
        };

        _stylesLang = desiredLang;
        _stylesReady = true;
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
        if (!StepTracker.ShouldShowHud()) return;

        bool zh = Plugin.Language.Value == ReportLanguage.Chinese;
        EnsureStyles(zh);

        var entries = StepTracker.GetRankedWithTitles();

        bool showStreak = Plugin.ShowRivalryStreaks.Value && StepTracker.CurrentStreakCount >= 2 && !string.IsNullOrEmpty(StepTracker.CurrentStreakHolderName);

        float scale = Mathf.Clamp(Plugin.HudScale.Value, 0.6f, 2.0f);
        float width = 368f;
        float headerHeight = showStreak ? 44f : 28f;
        float padding = 10f;
        float rowsTotalHeight = 0f;
        if (entries.Count == 0)
        {
            rowsTotalHeight = 46f;
        }
        else
        {
            foreach (var e in entries)
            {
                rowsTotalHeight += (!string.IsNullOrEmpty(e.ShameTitle) ? 58f : 42f) + 4f;
            }
        }
        float height = headerHeight + padding * 2f + rowsTotalHeight;

        float screenW = Screen.width / scale;
        float x = screenW - width - 18f + Plugin.HudOffsetX.Value;
        float y = 18f + Plugin.HudOffsetY.Value;

        var prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

        try
        {
            // Background card
            GUI.DrawTexture(new Rect(x, y, width, height), _bgTex);
            // Top accent bar
            GUI.DrawTexture(new Rect(x, y, width, 3f), _accentTex);

            // Header
            string headerText = zh ? "小队战绩榜" : "SQUAD BOARD";
            string hintText = $"[{Plugin.ReportKey.Value}] Chat  [{Plugin.ToggleHudKey.Value}] Hide";
            GUI.Label(new Rect(x + padding, y + 6f, width * 0.50f, 22f), headerText, _headerStyle);
            GUI.Label(new Rect(x + padding, y + 6f, width - padding * 2f, 22f), hintText, _subHeaderStyle);

            if (showStreak)
            {
                string crown = StepTracker.CurrentStreakIsHardCarry
                    ? (zh ? "绝世大腿" : "HARD CARRY")
                    : (zh ? "杀神" : "MVP");
                string streakText = zh
                    ? $"★ 连胜中: {StepTracker.CurrentStreakHolderName} ({StepTracker.CurrentStreakCount}连 {crown})"
                    : $"★ STREAK: {StepTracker.CurrentStreakHolderName} ({StepTracker.CurrentStreakCount}x {crown})";
                GUI.Label(new Rect(x + padding, y + 25f, width - padding * 2f, 18f), streakText, _streakStyle);
            }

            float curY = y + headerHeight + 6f;

            if (entries.Count == 0)
            {
                string emptyMsg = zh ? "等待玩家移动..." : "Waiting for player movement...";
                GUI.Label(new Rect(x + padding, curY + 8f, width - padding * 2f, 22f), emptyMsg, _detailStyle);
                return;
            }

            int rank = 1;
            foreach (var (s, title, shameTitle, totalBadges) in entries)
            {
                bool hasShame = !string.IsNullOrEmpty(shameTitle);
                float rowHeight = hasShame ? 58f : 42f;
                var rowRect = new Rect(x + padding, curY, width - padding * 2f, rowHeight);
                GUI.DrawTexture(rowRect, _rowTex);

                string badgeTotalStr = totalBadges > 0 ? $" ★{totalBadges}" : "";
                string topLine = $"#{rank} {s.PlayerName}{badgeTotalStr}  •  {(zh ? $"{s.Steps}步" : $"{s.Steps:N0} steps")}";
                GUI.Label(new Rect(rowRect.x + 8f, rowRect.y + 3f, rowRect.width - 135f, 19f), topLine, _nameStyle);

                if (!string.IsNullOrEmpty(title))
                {
                    GUI.Label(new Rect(rowRect.x + 8f, rowRect.y + 3f, rowRect.width - 16f, 19f), title, _titleBadgeStyle);
                }

                string runStr = StepTracker.FormatTimePublic(s.RunSeconds);
                string hideStr = StepTracker.FormatTimePublic(s.HideSeconds);
                string kdaStr = Plugin.ShowKDA.Value ? $"KDA {s.Kills}/{s.Deaths}/{s.Assists} | " : "";
                string deadPart = s.DeadSeconds >= 10f ? (zh ? $" | 躺 {StepTracker.FormatTimePublic(s.DeadSeconds)}" : $" | Dead {StepTracker.FormatTimePublic(s.DeadSeconds)}") : "";
                string savePart = (s.TeammatesRevived > 0 || s.TeammateHpHealed >= 10)
                    ? (zh ? $" | 救 {s.TeammatesRevived} / +{s.TeammateHpHealed}HP" : $" | Med {s.TeammatesRevived}/+{s.TeammateHpHealed}HP")
                    : "";
                string lootPart = s.LootDelivered >= 500
                    ? $" | ${(s.LootDelivered / 1000f):0.#}K"
                    : "";
                string subLine = zh
                    ? $"{kdaStr}跑 {runStr} | 躲 {hideStr}{deadPart}{savePart}{lootPart}"
                    : $"{kdaStr}Run {runStr} | Hide {hideStr}{deadPart}{savePart}{lootPart}";

                GUI.Label(new Rect(rowRect.x + 8f, rowRect.y + 21f, rowRect.width - 16f, 18f), subLine, _detailStyle);

                if (hasShame)
                {
                    GUI.Label(new Rect(rowRect.x + 8f, rowRect.y + 38f, rowRect.width - 16f, 17f), shameTitle, _shameBadgeStyle);
                }

                curY += rowHeight + 4f;
                rank++;
            }
        }
        finally
        {
            GUI.matrix = prevMatrix;
        }
    }
}
