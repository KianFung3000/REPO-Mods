using UnityEngine;

namespace SoloSecondWind;

internal static class LastManHud
{
    private static GUIStyle? _titleStyle;
    private static GUIStyle? _subStyle;
    private static Texture2D? _bgTex;
    private static Texture2D? _borderTex;

    public static void Draw()
    {
        if (Event.current == null || Event.current.type != EventType.Repaint) return;
        if (!LastManManager.IsActive) return;

        EnsureStyles();

        float w = 270f;
        float h = 48f;
        float x = (Screen.width - w) * 0.5f;
        float y = 26f;

        GUI.DrawTexture(new Rect(x, y, w, h), _bgTex!);
        GUI.DrawTexture(new Rect(x, y, w, 2f), _borderTex!);
        GUI.DrawTexture(new Rect(x, y + h - 2f, w, 2f), _borderTex!);

        GUI.Label(new Rect(x, y + 5f, w, 22f), "LAST MAN STANDING", _titleStyle!);

        int drPct = Mathf.RoundToInt(Plugin.LastManDamageReduction.Value * 100f);
        string sub = $"{LastManManager.SurvivorName}  •  -{drPct}% DMG  •  Regen Active";
        GUI.Label(new Rect(x, y + 25f, w, 18f), sub, _subStyle!);
    }

    private static void EnsureStyles()
    {
        if (_titleStyle != null) return;

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14,
            fontStyle = FontStyle.Bold
        };
        _titleStyle.normal.textColor = new Color(1.0f, 0.84f, 0.28f);

        _subStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 11
        };
        _subStyle.normal.textColor = new Color(0.92f, 0.94f, 0.98f);

        _bgTex = MakeTex(new Color(0.08f, 0.08f, 0.12f, 0.78f));
        _borderTex = MakeTex(new Color(1.0f, 0.80f, 0.20f, 0.95f));
    }

    private static Texture2D MakeTex(Color c)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }
}
