using UnityEngine;

namespace WeaponGrind;

internal static class WeaponHud
{
    private static Texture2D? _bgTex;
    private static Texture2D? _accentTex;
    private static Texture2D? _rowTex;
    private static Texture2D? _heldRowTex;
    private static Texture2D? _flashRowTex;
    private static Texture2D? _bannerTex;
    private static Texture2D? _synergyBannerTex;
    private static Texture2D? _barBgTex;
    private static Texture2D? _barFillTex;

    private static GUIStyle? _headerStyle;
    private static GUIStyle? _subHeaderStyle;
    private static GUIStyle? _streakStyle;
    private static GUIStyle? _bannerStyle;
    private static GUIStyle? _heldTitleStyle;
    private static GUIStyle? _evoLineStyle;
    private static GUIStyle? _ascendedLineStyle;
    private static GUIStyle? _nameStyle;
    private static GUIStyle? _detailStyle;
    private static GUIStyle? _rightStyle;
    private static bool _stylesReady;

    private const float LevelUpFlashDuration = 3.0f;
    private const float SynergyFlashDuration = 3.0f;

    private static void EnsureStyles()
    {
        if (_stylesReady && _bgTex != null) return;

        _bgTex = MakeTex(new Color(0.09f, 0.10f, 0.14f, 0.84f));
        _accentTex = MakeTex(new Color(1.0f, 0.77f, 0.24f, 0.95f)); // Gold accent
        _rowTex = MakeTex(new Color(1f, 1f, 1f, 0.05f));
        _heldRowTex = MakeTex(new Color(1.0f, 0.77f, 0.24f, 0.14f));
        _flashRowTex = MakeTex(new Color(1.0f, 0.82f, 0.25f, 0.32f));
        _bannerTex = MakeTex(new Color(1.0f, 0.72f, 0.12f, 0.92f));
        _synergyBannerTex = MakeTex(new Color(0.18f, 0.80f, 0.88f, 0.90f));
        _barBgTex = MakeTex(new Color(0f, 0f, 0f, 0.45f));
        _barFillTex = MakeTex(new Color(1.0f, 0.77f, 0.24f, 0.92f));

        _headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1.0f, 0.82f, 0.32f) }
        };

        _subHeaderStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleRight,
            normal = { textColor = new Color(0.72f, 0.74f, 0.80f) }
        };

        _streakStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1.0f, 0.56f, 0.22f) }
        };

        _bannerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.10f, 0.08f, 0.02f) }
        };

        _heldTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1.0f, 0.92f, 0.62f) }
        };

        _evoLineStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.74f, 0.88f, 1.0f) }
        };

        _ascendedLineStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.95f, 0.65f, 1.0f) }
        };

        _nameStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        _detailStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            normal = { textColor = new Color(0.84f, 0.86f, 0.92f) }
        };

        _rightStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleRight,
            normal = { textColor = new Color(0.90f, 0.90f, 0.95f) }
        };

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
        if (!WeaponXPManager.ShouldShowHud()) return;

        EnsureStyles();

        bool hasHeld = WeaponXPManager.TryGetHeldWeaponHudInfo(
            out string heldKey, out string heldName, out bool heldIsMelee, out WeaponProgress heldProg);

        var topList = WeaponXPManager.GetTopProgress(5);
        if (hasHeld)
        {
            topList.RemoveAll(x => string.Equals(x.Key, heldKey, System.StringComparison.OrdinalIgnoreCase));
            if (topList.Count > 4) topList.RemoveRange(4, topList.Count - 4);
        }

        float flashElapsed = Time.unscaledTime - WeaponXPManager.LastLevelUpTime;
        bool showLevelUpBanner = flashElapsed >= 0f && flashElapsed < LevelUpFlashDuration && !string.IsNullOrEmpty(WeaponXPManager.LastLevelUpWeaponName);

        float synergyElapsed = Time.unscaledTime - WeaponXPManager.LastSynergyTime;
        bool showSynergyBanner = !showLevelUpBanner && synergyElapsed >= 0f && synergyElapsed < SynergyFlashDuration && !string.IsNullOrEmpty(WeaponXPManager.LastSynergyText);

        int localStreak = WeaponXPManager.GetLocalPlayerStreak();
        bool showStreakLine = localStreak >= Plugin.KillstreakStartThreshold.Value;

        // Hide when nothing is held, no XP earned yet, no banners, and no streak active
        if (!hasHeld && topList.Count == 0 && !showLevelUpBanner && !showSynergyBanner && !showStreakLine) return;

        EvolutionPair heldEvos = default;
        if (hasHeld && heldProg.Level >= Plugin.EvolutionUnlockLevel.Value)
        {
            heldEvos = WeaponXPManager.GetOrRollEvolutions(heldKey, heldIsMelee, PlayerAvatar.instance, announceIfNew: true);
        }

        float scale = Mathf.Clamp(Plugin.HudScale.Value, 0.6f, 2.0f);
        float width = 336f;
        float padding = 10f;
        float headerHeight = showStreakLine ? 44f : 28f;
        float bannerHeight = (showLevelUpBanner || showSynergyBanner) ? 24f : 0f;
        float heldHeight = hasHeld ? (heldEvos.HasAny ? 72f : 56f) : 0f;
        float rowHeight = 34f;
        float height = headerHeight + padding * 2f
            + ((showLevelUpBanner || showSynergyBanner) ? bannerHeight + 6f : 0f)
            + (hasHeld ? heldHeight + 6f : 0f)
            + topList.Count * (rowHeight + 4f);

        float x = 18f + Plugin.HudOffsetX.Value;
        float y = 18f + Plugin.HudOffsetY.Value;

        var prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

        try
        {
            GUI.DrawTexture(new Rect(x, y, width, height), _bgTex);
            GUI.DrawTexture(new Rect(x, y, width, 3f), _accentTex);

            string hintText = $"[{Plugin.ReportKey.Value}] Chat  [{Plugin.ToggleHudKey.Value}] Hide";
            GUI.Label(new Rect(x + padding, y + 6f, width * 0.5f, 22f), "WEAPON XP", _headerStyle);
            GUI.Label(new Rect(x + padding, y + 6f, width - padding * 2f, 22f), hintText, _subHeaderStyle);

            if (showStreakLine)
            {
                int bonusPct = Mathf.RoundToInt((WeaponXPManager.GetStreakXPMultiplier(localStreak) - 1f) * 100f);
                string tier = WeaponXPManager.GetStreakTierLabel(localStreak);
                GUI.Label(new Rect(x + padding, y + 26f, width - padding * 2f, 18f),
                    $"{tier}! {localStreak}x Kill Streak (+{bonusPct}% XP)", _streakStyle);
            }

            float curY = y + headerHeight + 6f;

            if (showLevelUpBanner)
            {
                var bannerRect = new Rect(x + padding, curY, width - padding * 2f, bannerHeight);
                GUI.DrawTexture(bannerRect, _bannerTex);
                string bannerText = $"LEVEL UP! {WeaponXPManager.LastLevelUpWeaponName} -> Lv.{WeaponXPManager.LastLevelUpLevel}";
                GUI.Label(bannerRect, bannerText, _bannerStyle);
                curY += bannerHeight + 6f;
            }
            else if (showSynergyBanner)
            {
                var bannerRect = new Rect(x + padding, curY, width - padding * 2f, bannerHeight);
                GUI.DrawTexture(bannerRect, _synergyBannerTex);
                GUI.Label(bannerRect, WeaponXPManager.LastSynergyText, _bannerStyle);
                curY += bannerHeight + 6f;
            }

            if (hasHeld)
            {
                bool isFlashing = showLevelUpBanner && string.Equals(heldKey, WeaponXPManager.LastLevelUpWeaponKey, System.StringComparison.OrdinalIgnoreCase);
                var heldRect = new Rect(x + padding, curY, width - padding * 2f, heldHeight);
                GUI.DrawTexture(heldRect, isFlashing ? _flashRowTex : _heldRowTex);

                int maxLevel = Plugin.MaxLevel.Value;
                bool isMax = maxLevel > 0 && heldProg.Level >= maxLevel;
                int needed = WeaponXPManager.GetXPForNextLevel(heldProg.Level);
                float fill = isMax ? 1f : Mathf.Clamp01((float)heldProg.CurrentXP / Mathf.Max(1, needed));

                string xpLabel = isMax ? "MAX" : $"{heldProg.CurrentXP}/{needed} XP";
                string titlePrefix = heldEvos.IsAscended ? "★ [ASC] " : "★ ";
                GUI.Label(new Rect(heldRect.x + 8f, heldRect.y + 3f, heldRect.width - 96f, 18f), $"{titlePrefix}{heldName} Lv.{heldProg.Level}", _heldTitleStyle);
                GUI.Label(new Rect(heldRect.x + 8f, heldRect.y + 3f, heldRect.width - 16f, 18f), xpLabel, _rightStyle);

                float barY = heldRect.y + 24f;
                if (heldEvos.HasAny)
                {
                    string evoLine = heldEvos.IsAscended
                        ? $"{WeaponXPManager.GetCompactEvolutionName(heldEvos.Primary)}  +  {WeaponXPManager.GetCompactEvolutionName(heldEvos.Secondary)}"
                        : WeaponXPManager.GetEvolutionName(heldEvos.Primary);
                    GUI.Label(new Rect(heldRect.x + 8f, heldRect.y + 21f, heldRect.width - 16f, 17f),
                        evoLine, heldEvos.IsAscended ? _ascendedLineStyle : _evoLineStyle);
                    barY = heldRect.y + 40f;
                }

                var barRect = new Rect(heldRect.x + 8f, barY, heldRect.width - 16f, 8f);
                GUI.DrawTexture(barRect, _barBgTex);
                if (fill > 0f)
                    GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * fill, barRect.height), _barFillTex);

                int dmgPct = Mathf.RoundToInt(heldProg.Level * Plugin.DamageBonusPerLevel.Value * 100f);
                int batPct = Mathf.RoundToInt(WeaponXPManager.GetBatteryReduction(heldKey) * 100f);
                string meleeExtra = heldIsMelee && Plugin.MeleeHealOnKillPerLevel.Value > 0
                    ? $"  |  +{heldProg.Level * Plugin.MeleeHealOnKillPerLevel.Value}HP/kill"
                    : "";
                string bonusLine = $"+{dmgPct}% DMG  |  -{batPct}% Drain{meleeExtra}";
                GUI.Label(new Rect(heldRect.x + 8f, barY + 11f, heldRect.width - 16f, 18f), bonusLine, _detailStyle);

                curY += heldHeight + 6f;
            }

            foreach (var (key, prog) in topList)
            {
                bool isFlashing = showLevelUpBanner && string.Equals(key, WeaponXPManager.LastLevelUpWeaponKey, System.StringComparison.OrdinalIgnoreCase);
                var rowRect = new Rect(x + padding, curY, width - padding * 2f, rowHeight);
                GUI.DrawTexture(rowRect, isFlashing ? _flashRowTex : _rowTex);

                int maxLevel = Plugin.MaxLevel.Value;
                bool isMax = maxLevel > 0 && prog.Level >= maxLevel;
                int needed = WeaponXPManager.GetXPForNextLevel(prog.Level);
                float fill = isMax ? 1f : Mathf.Clamp01((float)prog.CurrentXP / Mathf.Max(1, needed));

                var rowEvos = WeaponXPManager.GetLocalPlayerEvolutions(key);
                string rowEvoTag = "";
                if (rowEvos.IsAscended)
                    rowEvoTag = $" [{WeaponXPManager.GetCompactEvolutionName(rowEvos.Primary)}+{WeaponXPManager.GetCompactEvolutionName(rowEvos.Secondary)}]";
                else if (rowEvos.Primary != WeaponEvolution.None)
                    rowEvoTag = $" [{WeaponXPManager.GetCompactEvolutionName(rowEvos.Primary)}]";

                string xpLabel = isMax ? "MAX" : $"{prog.CurrentXP}/{needed}";
                GUI.Label(new Rect(rowRect.x + 8f, rowRect.y + 2f, rowRect.width - 80f, 18f), $"{prog.DisplayName} Lv.{prog.Level}{rowEvoTag}", _nameStyle);
                GUI.Label(new Rect(rowRect.x + 8f, rowRect.y + 2f, rowRect.width - 16f, 18f), xpLabel, _rightStyle);

                var barRect = new Rect(rowRect.x + 8f, rowRect.y + 22f, rowRect.width - 16f, 6f);
                GUI.DrawTexture(barRect, _barBgTex);
                if (fill > 0f)
                    GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * fill, barRect.height), _barFillTex);

                curY += rowHeight + 4f;
            }
        }
        finally
        {
            GUI.matrix = prevMatrix;
        }
    }
}
