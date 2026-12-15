using System;
using UnityEngine;

// Tahtanin sekline gore cizilen tek parca cerceve: oynanan hucrelerin birlesimi koyu, yari saydam zemin
// (arka plandaki mekan gorunur kalir), etrafinda altin kenar, koyu dis cizgi ve yumusak golge. Bos hucreler seffaf kalir, kenar onlarin
// etrafindan da dolanir. Mesafe = pikselin en yakin oynanan hucreye uzakligi (hucre biriminde).
public static class BoardShapeArt
{
    public static readonly Color32 Panel = new Color32(26, 12, 8, 120);
    public static readonly Color32 PanelAlt = new Color32(26, 12, 8, 120);
    public static readonly Color32 Gap = new Color32(255, 226, 180, 70); // satir/sutun cizgisi: hafif soluk
    public static readonly Color32 InnerLine = new Color32(120, 70, 30, 255);
    public static readonly Color32 Border = new Color32(214, 158, 72, 255);
    public static readonly Color32 BorderLight = new Color32(246, 206, 128, 255);
    public static readonly Color32 Outline = new Color32(110, 52, 18, 255);

    private const float InnerLineEnd = 0.035f;
    private const float BorderEnd = 0.12f;
    private const float OutlineEnd = 0.165f;
    private const float ShadowEnd = 0.33f;
    private const float Margin = 0.34f;

    public static int MarginPixels(int cellPixels) => Mathf.CeilToInt(Margin * cellPixels);

    public static Color32[] Draw(int width, int height, Func<int, int, bool> active, int cellPixels, out int texWidth, out int texHeight)
    {
        int m = MarginPixels(cellPixels);
        texWidth = width * cellPixels + 2 * m;
        texHeight = height * cellPixels + 2 * m;
        var px = new Color32[texWidth * texHeight];
        float aa = 1.2f / cellPixels;

        for (int j = 0; j < texHeight; j++)
            for (int i = 0; i < texWidth; i++)
            {
                float u = (i + 0.5f - m) / cellPixels;
                float v = (j + 0.5f - m) / cellPixels;
                int cx = Mathf.FloorToInt(u), cy = Mathf.FloorToInt(v);
                bool inside = cx >= 0 && cy >= 0 && cx < width && cy < height && active(cx, cy);
                float d = inside ? 0f : Distance(u, v, cx, cy, width, height, active);
                px[j * texWidth + i] = inside ? Cell(u - cx, v - cy, cx, cy, aa) : Shade(d, cx, cy, aa);
            }
        return px;
    }

    // Komsu 5x5 hucre icinde en yakin oynanan hucre dikdortgenine uzaklik.
    private static float Distance(float u, float v, int cx, int cy, int width, int height, Func<int, int, bool> active)
    {
        float best = float.MaxValue;
        for (int y = cy - 2; y <= cy + 2; y++)
            for (int x = cx - 2; x <= cx + 2; x++)
            {
                if (x < 0 || y < 0 || x >= width || y >= height || !active(x, y)) continue;
                float dx = Mathf.Max(x - u, 0f, u - (x + 1));
                float dy = Mathf.Max(y - v, 0f, v - (y + 1));
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
            }
        return best;
    }

    // Hucre ici: koyu yari saydam zemin; kenarlarda soluk ince cizgi (satir/sutun izgarasi).
    private static Color32 Cell(float fu, float fv, int cx, int cy, float aa)
    {
        Color32 baseColor = (cx + cy) % 2 == 0 ? Panel : PanelAlt;
        float e = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
        return Blend(Gap, baseColor, Smooth(GapWidth - aa, GapWidth + aa, e));
    }

    private const float GapWidth = 0.014f;

    private static Color32 Shade(float d, int cx, int cy, float aa)
    {
        if (d <= InnerLineEnd) return Blend(InnerLine, BorderAt(d), Smooth(InnerLineEnd - aa, InnerLineEnd, d));
        if (d <= BorderEnd) return Blend(BorderAt(d), Outline, Smooth(BorderEnd - aa, BorderEnd, d));
        if (d <= OutlineEnd)
        {
            var shadow = new Color32(40, 14, 6, 110);
            return Blend(Outline, shadow, Smooth(OutlineEnd - aa, OutlineEnd, d));
        }
        if (d >= ShadowEnd) return new Color32(0, 0, 0, 0);
        float t = (d - OutlineEnd) / (ShadowEnd - OutlineEnd);
        return new Color32(40, 14, 6, (byte)(110 * (1f - t) * (1f - t)));
    }

    // Altin kenar: ic tarafta acik, dista koyu (hafif kabartma).
    private static Color32 BorderAt(float d)
    {
        float t = Mathf.Clamp01((d - InnerLineEnd) / (BorderEnd - InnerLineEnd));
        return Blend(BorderLight, Border, Mathf.Clamp01(t * 1.6f));
    }

    private static float Smooth(float a, float b, float x) => Mathf.Clamp01((x - a) / (b - a));

    private static Color32 Blend(Color32 a, Color32 b, float t) => new Color32(
        (byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t),
        (byte)(a.b + (b.b - a.b) * t), (byte)(a.a + (b.a - a.a) * t));
}
