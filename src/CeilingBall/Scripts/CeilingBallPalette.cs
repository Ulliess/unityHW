using UnityEngine;

public static class CeilingBallPalette
{
    public static readonly Color ChamberBg      = FromHex("#0B1021");
    public static readonly Color BackWall       = FromHex("#121A33");
    public static readonly Color SidePillar     = FromHex("#1B2647");
    public static readonly Color PillarTick     = FromHex("#2E4073");
    public static readonly Color FloorHazard    = FromHex("#E63946");
    public static readonly Color CeilingBody    = FromHex("#243258");
    public static readonly Color CeilingHazard  = FromHex("#FF6B35");
    public static readonly Color BallPrimary    = FromHex("#1EE3FF");
    public static readonly Color HudScrim       = new Color(0.04f, 0.06f, 0.13f, 0.82f);
    public static readonly Color ModalScrim     = new Color(0.03f, 0.05f, 0.11f, 0.92f);
    public static readonly Color TextPrimary    = FromHex("#F1F5F9");
    public static readonly Color TextMuted      = FromHex("#94A3B8");
    public static readonly Color AccentGold     = FromHex("#FACC15");
    public static readonly Color ButtonCyan     = FromHex("#0EA5E9");

    private static Color FromHex(string hex)
    {
        return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
    }
}
