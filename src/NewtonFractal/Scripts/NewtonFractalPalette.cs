using UnityEngine;

public static class NewtonFractalPalette
{
    public static readonly Color SpaceBg     = FromHex("#080C18");
    public static readonly Color FrameDark   = FromHex("#1A2440");
    public static readonly Color Backdrop    = FromHex("#0F172A");
    public static readonly Color HudScrim    = new Color(0.05f, 0.08f, 0.16f, 0.85f);
    public static readonly Color TextPrimary = FromHex("#F1F5F9");
    public static readonly Color TextMuted   = FromHex("#94A3B8");
    public static readonly Color AccentCyan  = FromHex("#38BDF8");
    public static readonly Color ButtonBg    = FromHex("#1E293B");

    public static readonly Color Root0Cyan    = FromHex("#00E5FF");
    public static readonly Color Root1Magenta = FromHex("#FF3377");
    public static readonly Color Root2Gold    = FromHex("#FFB800");
    public static readonly Color RidgeDeep    = FromHex("#060814");

    private static Color FromHex(string hex)
    {
        return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
    }
}
