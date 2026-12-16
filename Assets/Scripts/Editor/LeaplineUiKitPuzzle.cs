using System;
using UnityEngine;

// Eslestirme (NORMAL mod) gorselleri: 6 renkli nota tasi, guclendirme isaretleri, hucre ve sahne perdesi.
// Her renk ayri sekilde (renk korlugu icin de okunur): kirmizi daire, mavi kare, yesil altigen,
// sari yildiz, mor elmas, turuncu ucgen; ustlerinde beyaz muzik isareti.
public static partial class LeaplineUiKit
{
    public static Sprite[] PieceColors = new Sprite[6];
    public static Color[] PieceTints = new Color[6];
    public static Sprite PieceSpeakerRow, PieceSpeakerColumn, PieceAmp, PiecePick;
    public static Sprite TileCell, TileCurtain1, TileCurtain2, FxBeam;

    private static readonly Style[] PieceStyles =
    {
        new Style("#FF8A80", "#E0344A", "#9A1F33"),
        new Style("#7DD0FF", "#2F7CE8", "#1B4FA0"),
        new Style("#A6F27E", "#3DBA4A", "#23782E"),
        new Style("#FFEC80", "#F5B21E", "#B07413"),
        new Style("#CFA6FF", "#8150E8", "#4E2BA3"),
        new Style("#FFBE78", "#F2711E", "#A8460F"),
    };

    private static void BuildPuzzleArt()
    {
        for (int i = 0; i < 6; i++)
        {
            PieceColors[i] = Save("UI_Piece_" + ColorName(i), DrawPiece(i), Vector4.zero);
            PieceTints[i] = PieceStyles[i].Bottom;
        }
        PieceSpeakerRow = Save("UI_Piece_SpeakerRow", DrawArrows(true), Vector4.zero);
        PieceSpeakerColumn = Save("UI_Piece_SpeakerColumn", DrawArrows(false), Vector4.zero);
        PieceAmp = Save("UI_Piece_Amp", DrawAmp(), Vector4.zero);
        PiecePick = Save("UI_Piece_Pick", DrawGoldPick(), Vector4.zero);
        TileCell = Save("UI_Tile_Cell", DrawCell(), Vector4.zero);
        TileCurtain1 = Save("UI_Tile_Curtain1", DrawCurtain(false), Vector4.zero);
        TileCurtain2 = Save("UI_Tile_Curtain2", DrawCurtain(true), Vector4.zero);
        FxBeam = Save("UI_Fx_Beam", DrawBeam(), Vector4.zero);
        BuildObstacleArt();
        BuildEconomyArt();
    }

    private static string ColorName(int i) => new[] { "Red", "Blue", "Green", "Yellow", "Purple", "Orange" }[i];

    private static Func<Vector2, float> PieceShape(int i)
    {
        Vector2 c = new Vector2(64f, 66f);
        switch (i)
        {
            case 0: return p => Circle(p, c, 50f);
            case 1: return p => RoundRect(p, c, new Vector2(46f, 46f), 16f);
            case 2:
            {
                var hex = new Vector2[6];
                for (int k = 0; k < 6; k++)
                {
                    float a = Mathf.PI / 6f + k * Mathf.PI / 3f;
                    hex[k] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 50f;
                }
                return p => Polygon(p, hex) - 6f;
            }
            case 3:
            {
                Vector2[] star = Star(c + new Vector2(0f, -2f), 60f, 32f);
                return p => Polygon(p, star) - 5f;
            }
            case 4:
            {
                Vector2[] dia = { c + new Vector2(0f, 54f), c + new Vector2(52f, 0f), c + new Vector2(0f, -54f), c + new Vector2(-52f, 0f) };
                return p => Polygon(p, dia) - 7f;
            }
            default:
            {
                Vector2[] tri = { new Vector2(64f, 112f), new Vector2(114f, 26f), new Vector2(14f, 26f) };
                return p => Polygon(p, tri) - 9f;
            }
        }
    }

    // Tas: kontur > dudak (alt golge) > degrade yuz > parlama > beyaz isaret.
    private static Canvas DrawPiece(int i)
    {
        var c = new Canvas(128, 128);
        Style style = PieceStyles[i];
        Func<Vector2, float> shape = PieceShape(i);
        Func<Vector2, float> lip = p => shape(p + new Vector2(0f, 6f));
        c.Fill(p => Mathf.Min(shape(p), lip(p)) - 5f, _ => Ink);
        c.Fill(lip, _ => style.Lip);
        c.Fill(shape, p => Vertical(p, style.Top, style.Bottom, 116f, 18f));
        c.Fill(p => Mathf.Max(shape(p) + 7f, -(p.y - 80f)), p => new Color(1f, 1f, 1f, 0.22f * Mathf.InverseLerp(80f, 110f, p.y)));

        Func<Vector2, float> glyph = Glyph(i);
        c.Fill(p => glyph(p) - 4f, _ => new Color(Ink.r, Ink.g, Ink.b, 0.55f));
        c.Fill(glyph, _ => new Color(1f, 1f, 1f, 0.96f));
        return c;
    }

    private static Func<Vector2, float> Ellipse(Vector2 center, float rx, float ry, float tiltDeg)
    {
        float t = tiltDeg * Mathf.Deg2Rad;
        return p =>
        {
            Vector2 d = p - center;
            float x = d.x * Mathf.Cos(t) + d.y * Mathf.Sin(t);
            float y = -d.x * Mathf.Sin(t) + d.y * Mathf.Cos(t);
            return (new Vector2(x / rx, y / ry).magnitude - 1f) * ry;
        };
    }

    private static Func<Vector2, float> Glyph(int i)
    {
        switch (i)
        {
            case 0: // sekizlik nota
            {
                var head = Ellipse(new Vector2(54f, 48f), 15f, 10.5f, -22f);
                Vector2[] flag = { new Vector2(68f, 96f), new Vector2(78f, 88f), new Vector2(84f, 78f), new Vector2(82f, 66f) };
                return p => Mathf.Min(head(p), Mathf.Min(Capsule(p, new Vector2(67f, 52f), new Vector2(67f, 96f), 3.6f), Polyline(p, flag) - 4f));
            }
            case 1: // bagli iki nota
            {
                var h1 = Ellipse(new Vector2(46f, 46f), 12f, 8.5f, -22f);
                var h2 = Ellipse(new Vector2(80f, 52f), 12f, 8.5f, -22f);
                return p => Mathf.Min(Mathf.Min(h1(p), h2(p)), Mathf.Min(
                    Mathf.Min(Capsule(p, new Vector2(56f, 49f), new Vector2(56f, 90f), 3.4f), Capsule(p, new Vector2(90f, 55f), new Vector2(90f, 96f), 3.4f)),
                    Capsule(p, new Vector2(56f, 88f), new Vector2(90f, 94f), 6f)));
            }
            case 2: // bemol
                return p => Mathf.Min(Capsule(p, new Vector2(54f, 40f), new Vector2(54f, 100f), 4f),
                    Mathf.Max(Ring(p, new Vector2(62f, 52f), 12f, 4.5f), -(p.x - 54f)));
            case 3: // dortluk nota
            {
                var head = Ellipse(new Vector2(58f, 50f), 13f, 9.5f, -22f);
                return p => Mathf.Min(head(p), Capsule(p, new Vector2(70f, 54f), new Vector2(70f, 92f), 3.6f));
            }
            case 4: // diyez
                return p => Mathf.Min(
                    Mathf.Min(Capsule(p, new Vector2(56f, 40f), new Vector2(56f, 94f), 3.6f), Capsule(p, new Vector2(72f, 38f), new Vector2(72f, 92f), 3.6f)),
                    Mathf.Min(Capsule(p, new Vector2(44f, 56f), new Vector2(84f, 62f), 4.4f), Capsule(p, new Vector2(44f, 74f), new Vector2(84f, 80f), 4.4f)));
            default: // zil
                return p => Mathf.Min(Ring(p, new Vector2(64f, 52f), 13f, 4f), Capsule(p, new Vector2(42f, 52f), new Vector2(86f, 52f), 3.5f));
        }
    }

    // Hoparlor isareti: tasin ustunde cift yonlu ok (yatay = satir, dikey = sutun) ve ses dalgalari.
    private static Canvas DrawArrows(bool horizontal)
    {
        var c = new Canvas(128, 128);
        Func<Vector2, Vector2> rot = horizontal ? (Func<Vector2, Vector2>)(p => p) : p => new Vector2(p.y, 128f - p.x);
        Vector2[] left = { new Vector2(10f, 64f), new Vector2(36f, 88f), new Vector2(36f, 40f) };
        Vector2[] right = { new Vector2(118f, 64f), new Vector2(92f, 88f), new Vector2(92f, 40f) };
        Func<Vector2, float> arrow = q =>
        {
            Vector2 p = rot(q);
            return Mathf.Min(Capsule(p, new Vector2(30f, 64f), new Vector2(98f, 64f), 8f),
                Mathf.Min(Polygon(p, left) - 3f, Polygon(p, right) - 3f));
        };
        c.Fill(p => arrow(p) - 6f, _ => Ink);
        c.Fill(arrow, p => Vertical(rot(p), Color.white, Hex("#FFF1B8"), 88f, 40f));
        return c;
    }

    // Amfi isareti: kucuk amfi kutusu, ortasinda altin hoparlor halkasi ve iki dugme.
    private static Canvas DrawAmp()
    {
        var c = new Canvas(128, 128);
        Func<Vector2, float> box = p => RoundRect(p, new Vector2(64f, 62f), new Vector2(40f, 34f), 10f);
        c.Fill(p => box(p) - 6f, _ => Ink);
        c.Fill(box, p => Vertical(p, Hex("#844D40"), Hex("#4D271D"), 96f, 28f));
        c.Fill(p => RoundRect(p, new Vector2(64f, 88f), new Vector2(34f, 5f), 4f), _ => Hex("#FFC94A"));
        c.Fill(p => Ring(p, new Vector2(64f, 56f), 17f, 5f), _ => Hex("#FFC94A"));
        c.Fill(p => Circle(p, new Vector2(64f, 56f), 7f), _ => Hex("#FFE9A0"));
        c.Fill(p => Circle(p, new Vector2(38f, 88f), 3.5f), _ => Ink);
        c.Fill(p => Circle(p, new Vector2(90f, 88f), 3.5f), _ => Ink);
        return c;
    }

    // Altin pena: tek basina tas (renksiz), parlak.
    private static Canvas DrawGoldPick()
    {
        var c = new Canvas(128, 128);
        Vector2[] tri = { new Vector2(30f, 100f), new Vector2(98f, 100f), new Vector2(64f, 36f) };
        Func<Vector2, float> pick = p => Polygon(p, tri) - 20f;
        Func<Vector2, float> moved = p => pick(p + new Vector2(0f, 6f));
        c.Fill(p => Circle(p, new Vector2(64f, 68f), 60f), p => new Color(1f, 0.85f, 0.35f, 0.35f * Mathf.Clamp01(1f - (p - new Vector2(64f, 68f)).magnitude / 60f)));
        c.Fill(p => Mathf.Min(pick(p), moved(p)) - 5f, _ => Ink);
        c.Fill(moved, _ => GoldStyle.Lip);
        c.Fill(pick, p => Vertical(p, GoldStyle.Top, GoldStyle.Bottom, 118f, 24f));
        Vector2[] spark = Star(new Vector2(52f, 86f), 13f, 4f);
        c.Fill(p => Polygon(p, spark), _ => new Color(1f, 1f, 1f, 0.9f));
        c.Fill(p => RoundRect(p, new Vector2(64f, 108f), new Vector2(30f, 6f), 6f), _ => new Color(1f, 1f, 1f, 0.32f));
        return c;
    }

    private static Canvas DrawCell()
    {
        var c = new Canvas(128, 128);
        c.Fill(p => RoundRect(p, new Vector2(64f, 64f), new Vector2(60f, 60f), 20f), _ => Color.white);
        return c;
    }

    // Kirmizi kadife sahne perdesi: dikey kivrimlar, ustte altin sacak bandi. Cift perde daha koyu ve capraz altin kordonlu.
    private static Canvas DrawCurtain(bool doubled)
    {
        var c = new Canvas(128, 128);
        Color light = doubled ? Hex("#B3263F") : Hex("#E2405A");
        Color dark = doubled ? Hex("#5E0B1E") : Hex("#8E1630");
        Func<Vector2, float> body = p => RoundRect(p, new Vector2(64f, 64f), new Vector2(61f, 61f), 14f);
        c.Fill(body, _ => Ink);
        c.Fill(p => RoundRect(p, new Vector2(64f, 64f), new Vector2(56f, 56f), 10f), p =>
        {
            float fold = 0.5f + 0.5f * Mathf.Sin(p.x * 0.3f);
            Color col = Color.Lerp(dark, light, fold * 0.85f + 0.15f * Mathf.InverseLerp(10f, 120f, p.y));
            return col;
        });
        // alt kenarda dalgali sacak golgesi
        c.Fill(p => Mathf.Max(body(p) + 6f, p.y - (16f + 4f * Mathf.Sin(p.x * 0.3f))), _ => new Color(0f, 0f, 0f, 0.28f));
        // ust altin band
        c.Fill(p => RoundRect(p, new Vector2(64f, 108f), new Vector2(56f, 10f), 6f), p => Vertical(p, Hex("#FFE27A"), Hex("#E99A20"), 118f, 98f));
        for (int k = 0; k < 7; k++)
        {
            Vector2 bead = new Vector2(16f + k * 16f, 96f);
            c.Fill(p => Circle(p, bead, 4.5f), _ => Hex("#FFD45E"));
        }
        if (doubled)
        {
            c.Fill(p => Capsule(p, new Vector2(14f, 26f), new Vector2(114f, 86f), 5.5f), _ => Hex("#FFC94A"));
            c.Fill(p => Capsule(p, new Vector2(14f, 86f), new Vector2(114f, 26f), 5.5f), _ => Hex("#FFC94A"));
            c.Fill(p => Circle(p, new Vector2(64f, 56f), 9f), _ => Hex("#FFE9A0"));
        }
        return c;
    }

    private static Canvas DrawBeam()
    {
        var c = new Canvas(128, 64);
        c.Fill(p => RoundRect(p, new Vector2(64f, 32f), new Vector2(62f, 28f), 28f),
            p => new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Abs(p.y - 32f) / 28f)));
        return c;
    }
}
