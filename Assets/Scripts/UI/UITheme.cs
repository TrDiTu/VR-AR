using UnityEngine;

/// <summary>Shared palette and metrics for every screen (reference resolution 1080 x 1920, portrait).</summary>
public static class UITheme
{
    // Palette
    public static readonly Color Ink = Hex("0F172A");          // primary text on light surfaces
    public static readonly Color InkMuted = Hex("5B6478");     // secondary text
    public static readonly Color Surface = new Color(1f, 1f, 1f, 0.96f);
    public static readonly Color SurfaceSoft = Hex("EEF2FA");  // secondary buttons on white
    public static readonly Color Accent = Hex("F26419");       // matches the orange bobs in the 3D models
    public static readonly Color AccentPressed = Hex("D4520D");
    public static readonly Color AccentSoft = new Color(0.949f, 0.392f, 0.098f, 0.16f);
    public static readonly Color Navy = Hex("0B1F4B");
    public static readonly Color OnDark = Color.white;
    public static readonly Color OnDarkMuted = new Color(1f, 1f, 1f, 0.72f);
    public static readonly Color Scrim = new Color(0.04f, 0.07f, 0.16f, 0.72f);
    public static readonly Color Shadow = new Color(0.04f, 0.07f, 0.16f, 0.28f);

    // Metrics (canvas units)
    public const float ReferenceWidth = 1080f;
    public const float ReferenceHeight = 1920f;
    public const float ScreenMargin = 48f;
    public const float IconButtonSize = 128f;
    public const float ButtonHeight = 136f;
    public const float CardRadius = 48f;

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }
}
