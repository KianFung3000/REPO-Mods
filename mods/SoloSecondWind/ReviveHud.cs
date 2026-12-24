using UnityEngine;

namespace SoloSecondWind;

internal static class ReviveHud
{
    private static Texture2D? _bgTex;
    private static Texture2D? _accentTex;
    private static Texture2D? _barBgTex;
    private static Texture2D? _barFillTex;

    private static GUIStyle? _titleStyle;
    private static GUIStyle? _countdownStyle;
    private static GUIStyle? _subStyle;
    private static bool _stylesReady;

    private static void EnsureStyles()
    {
        if (_stylesReady && _bgTex != null) return;

        _bgTex = MakeTex(new Color(0.07f, 0.10f, 0.14f, 0.88f));
        _accentTex = MakeTex(new Color(0.24f, 0.90f, 0.68f, 0.96f));
        _barBgTex = MakeTex(new Color(0f, 0f, 0f, 0.50f));
        _barFillTex = MakeTex(new Color(0.24f, 0.90f, 0.68f, 0.95f));

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.32f, 0.96f, 0.74f) }
        };

        _countdownStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 21,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };

        _subStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.78f, 0.84f, 0.88f) }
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
        if (!SoloReviveManager.ShouldShowHud()) return;
        EnsureStyles();

        if (SoloReviveManager.IsCountdownActive)
        {
            float width = 330f;
            float height = 96f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height * 0.22f;

            GUI.DrawTexture(new Rect(x, y, width, height), _bgTex);
            GUI.DrawTexture(new Rect(x, y, width, 3f), _accentTex);

            GUI.Label(new Rect(x + 10f, y + 8f, width - 20f, 20f), "SOLO SECOND WIND", _titleStyle);

            string mainLine = SoloReviveManager.WaitingForFloor
                ? "Waiting to land on floor..."
                : $"Reviving in {Mathf.Max(1, Mathf.CeilToInt(SoloReviveManager.CountdownRemaining))}s...";
            GUI.Label(new Rect(x + 10f, y + 28f, width - 20f, 30f), mainLine, _countdownStyle);

            float progress = SoloReviveManager.CountdownTotal > 0f
                ? 1f - Mathf.Clamp01(SoloReviveManager.CountdownRemaining / SoloReviveManager.CountdownTotal)
                : 1f;
            var barRect = new Rect(x + 18f, y + 62f, width - 36f, 8f);
            GUI.DrawTexture(barRect, _barBgTex);
            if (progress > 0f)
                GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * progress, barRect.height), _barFillTex);

            GUI.Label(
                new Rect(x + 10f, y + 73f, width - 20f, 18f),
                $"Full Max HP • {Plugin.PostReviveInvincibleSec.Value:0.#}s Safe • Unlimited",
                _subStyle);
        }
        else if (Time.unscaledTime - SoloReviveManager.LastReviveToastTime <= 2.5f)
        {
            float width = 280f;
            float height = 46f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height * 0.16f;

            GUI.DrawTexture(new Rect(x, y, width, height), _bgTex);
            GUI.DrawTexture(new Rect(x, y, width, 3f), _accentTex);

            GUI.Label(new Rect(x + 10f, y + 6f, width - 20f, 20f), "SECOND WIND ACTIVATED!", _titleStyle);
            GUI.Label(
                new Rect(x + 10f, y + 24f, width - 20f, 18f),
                $"Full Max HP • Invincible {Plugin.PostReviveInvincibleSec.Value:0.#}s",
                _subStyle);
        }
    }
}
