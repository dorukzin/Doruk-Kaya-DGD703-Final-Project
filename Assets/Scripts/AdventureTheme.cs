using UnityEngine;

// ADVENTURE renk temalari: duz zemin + koyu teller duzeni hep ayni kalir (goz yormaz),
// sadece renkler magazada secili gitara uyar. Zeminler hep acik ve mat, teller hep koyu:
// siyah notalar ve pena her temada ayni netlikte okunur.
public struct AdventureTheme
{
    public Color Background;
    public Color Wound;
    public Color Plain;
    public Color Shade;

    private AdventureTheme(string background, string wound, string plain, Color shade)
    {
        Background = Hex(background);
        Wound = Hex(wound);
        Plain = Hex(plain);
        Shade = shade;
    }

    // Gitar adina gore tema (bilinmeyen ad = klasik bej MAPLE).
    public static AdventureTheme For(string guitarName)
    {
        switch (guitarName)
        {
            case "CAMPFIRE": return new AdventureTheme("#F2DCC4", "#6A3A22", "#4A2C1E", new Color(0.55f, 0.28f, 0.15f, 0.3f));
            case "SUNBURST": return new AdventureTheme("#F3DFB4", "#6B3E14", "#3E2410", new Color(0.6f, 0.32f, 0.08f, 0.3f));
            case "CHERRY": return new AdventureTheme("#F2DAD6", "#6E2430", "#4A1A22", new Color(0.5f, 0.14f, 0.2f, 0.3f));
            case "ARCTIC": return new AdventureTheme("#DEE6EE", "#3C4A5A", "#2C3642", new Color(0.2f, 0.3f, 0.42f, 0.3f));
            case "LATTE": return new AdventureTheme("#EADCC8", "#5A3E2A", "#3E2C20", new Color(0.4f, 0.27f, 0.18f, 0.3f));
            case "SUPERSTAR": return new AdventureTheme("#E7DFF2", "#4A2E72", "#33204F", new Color(0.3f, 0.16f, 0.5f, 0.3f));
            default: return new AdventureTheme("#EFE4CF", "#54402F", "#403833", new Color(0.45f, 0.3f, 0.2f, 0.3f));
        }
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }
}
