using System;
using UnityEngine;

// Engel ve yeni guc gorselleri (kodla cizilir; Assets/Art/Painted altinda ayni adla resim varsa o kullanilir).
public static partial class LeaplineUiKit
{
    public static Sprite TileIce1, TileIce2, TileChain, TileChainLink, TileBox1, TileBox2;
    public static Sprite TileCrate1, TileCrate2, TileCrate3, TileDrum, TileCable, TileConveyor, TileTeleport;
    public static Sprite PieceSuperPick, PieceFirework, PieceSmoke, FxSmoke;

    private static void BuildObstacleArt()
    {
        TileIce1 = Save("UI_Tile_Ice1", DrawIce(false), Vector4.zero);
        TileIce2 = Save("UI_Tile_Ice2", DrawIce(true), Vector4.zero);
        TileChain = Save("UI_Tile_Chain", DrawChain(), Vector4.zero);
        TileChainLink = Save("UI_Tile_ChainLink", DrawChainLink(), Vector4.zero);
        TileBox1 = Save("UI_Tile_Box1", DrawSpeakerBox(false), Vector4.zero);
        TileBox2 = Save("UI_Tile_Box2", DrawSpeakerBox(true), Vector4.zero);
        TileCrate3 = Save("UI_Tile_Crate3", DrawCrate(0), Vector4.zero);
        TileCrate2 = Save("UI_Tile_Crate2", DrawCrate(1), Vector4.zero);
        TileCrate1 = Save("UI_Tile_Crate1", DrawCrate(2), Vector4.zero);
        TileDrum = Save("UI_Tile_Drum", DrawDrum(), Vector4.zero);
        TileCable = Save("UI_Tile_Cable", DrawCable(), Vector4.zero);
        TileConveyor = Save("UI_Tile_Conveyor", DrawConveyorArrow(), Vector4.zero);
        TileTeleport = Save("UI_Tile_Teleport", DrawTeleport(), Vector4.zero);
        PieceSuperPick = Save("UI_Piece_SuperPick", DrawSuperPick(), Vector4.zero);
        PieceFirework = Save("UI_Piece_Firework", DrawFirework(), Vector4.zero);
        PieceSmoke = Save("UI_Piece_Smoke", DrawSmokeCan(), Vector4.zero);
        FxSmoke = Save("UI_Fx_Smoke", DrawSmokeCloud(), Vector4.zero);
    }

    private static void ApplyPaintedObstacleArt()
    {
        TileIce1 = Painted("UI_Tile_Ice1", TileIce1);
        TileIce2 = Painted("UI_Tile_Ice2", TileIce2);
        TileChain = Painted("UI_Tile_Chain", TileChain);
        TileBox1 = Painted("UI_Tile_Box1", TileBox1);
        TileBox2 = Painted("UI_Tile_Box2", TileBox2);
        TileCrate3 = Painted("UI_Tile_Crate3", TileCrate3);
        TileCrate2 = Painted("UI_Tile_Crate2", TileCrate2);
        TileCrate1 = Painted("UI_Tile_Crate1", TileCrate1);
        TileDrum = Painted("UI_Tile_Drum", TileDrum);
        TileTeleport = Painted("UI_Tile_Teleport", TileTeleport);
        PieceSuperPick = Painted("UI_Power_SuperPick", PieceSuperPick);
        PieceFirework = Painted("UI_Power_Firework", PieceFirework);
        PieceSmoke = Painted("UI_Power_Smoke", PieceSmoke);
    }

    // Buz: yari saydam acik mavi kare, capraz parlama ve catlak cizgileri; cift buz daha opak ve kalin cerceveli.
    private static Canvas DrawIce(bool doubled)
    {
        var c = new Canvas(128, 128);
        Func<Vector2, float> body = p => RoundRect(p, new Vector2(64f, 64f), new Vector2(60f, 60f), 16f);
        c.Fill(body, _ => new Color(0.55f, 0.85f, 1f, doubled ? 0.75f : 0.5f));
        c.Fill(p => Mathf.Abs(body(p) + 4f) - (doubled ? 4f : 2.5f), _ => new Color(0.9f, 0.98f, 1f, 0.95f));
        c.Fill(p => Mathf.Max(body(p) + 8f, Capsule(p, new Vector2(20f, 70f), new Vector2(70f, 120f), 7f)), _ => new Color(1f, 1f, 1f, 0.45f));
        c.Fill(p => Mathf.Max(body(p) + 8f, Capsule(p, new Vector2(30f, 40f), new Vector2(90f, 100f), 3f)), _ => new Color(1f, 1f, 1f, 0.35f));
        if (doubled)
        {
            Vector2[] crack = { new Vector2(22f, 96f), new Vector2(46f, 78f), new Vector2(40f, 60f), new Vector2(66f, 44f), new Vector2(98f, 30f) };
            c.Fill(p => Polyline(p, crack) - 2f, _ => new Color(1f, 1f, 1f, 0.85f));
            c.Fill(p => Capsule(p, new Vector2(46f, 78f), new Vector2(76f, 92f), 1.6f), _ => new Color(1f, 1f, 1f, 0.8f));
        }
        return c;
    }

    // Zincir: tasin ustune capraz iki zincir hatti (ortasi acik kalir, nota gorunur).
    private static Canvas DrawChain()
    {
        var c = new Canvas(128, 128);
        for (int diag = 0; diag < 2; diag++)
        {
            Vector2 a = diag == 0 ? new Vector2(10f, 10f) : new Vector2(10f, 118f);
            Vector2 b = diag == 0 ? new Vector2(118f, 118f) : new Vector2(118f, 10f);
            for (int k = 0; k < 5; k++)
            {
                Vector2 center = Vector2.Lerp(a, b, (k + 0.5f) / 5f);
                float tilt = diag == 0 ? 45f : -45f;
                var outer = Ellipse(center, 15f, 9f, tilt + (k % 2 == 0 ? 0f : 90f));
                c.Fill(p => Mathf.Abs(outer(p)) - 6f, _ => Ink);
                c.Fill(p => Mathf.Abs(outer(p)) - 3.6f, p => Vertical(p, Hex("#E8EEF5"), Hex("#7D8A99"), 118f, 10f));
            }
        }
        c.Fill(p => Circle(p, new Vector2(64f, 64f), 13f), _ => Ink);
        c.Fill(p => Circle(p, new Vector2(64f, 64f), 9f), _ => Hex("#B9C4D1"));
        c.Fill(p => RoundRect(p, new Vector2(64f, 60f), new Vector2(3f, 5f), 2f), _ => Ink);
        return c;
    }

    // Sarmasik baglantisi: komsu zincirli hucreye uzanan iki halka (yatay; dikey icin gorunum dondurur).
    private static Canvas DrawChainLink()
    {
        var c = new Canvas(128, 64);
        for (int k = 0; k < 2; k++)
        {
            var link = Ellipse(new Vector2(40f + k * 48f, 32f), 22f, 11f, 0f);
            c.Fill(p => Mathf.Abs(link(p)) - 6f, _ => Ink);
            c.Fill(p => Mathf.Abs(link(p)) - 3.6f, p => Vertical(p, Hex("#E8EEF5"), Hex("#7D8A99"), 56f, 8f));
        }
        return c;
    }

    // Hoparlor kutusu: koyu kabin, iki hoparlor halkasi; cift kat metal koseli ve kayisli.
    private static Canvas DrawSpeakerBox(bool doubled)
    {
        var c = new Canvas(128, 128);
        Func<Vector2, float> box = p => RoundRect(p, new Vector2(64f, 64f), new Vector2(58f, 58f), 12f);
        c.Fill(p => box(p) - 4f, _ => Ink);
        c.Fill(box, p => Vertical(p, Hex("#5A4A44"), Hex("#2B201C"), 120f, 8f));
        c.Fill(p => Ring(p, new Vector2(64f, 84f), 18f, 5f), _ => Hex("#9C8F88"));
        c.Fill(p => Circle(p, new Vector2(64f, 84f), 9f), _ => Hex("#1C1411"));
        c.Fill(p => Ring(p, new Vector2(64f, 38f), 24f, 6f), _ => Hex("#9C8F88"));
        c.Fill(p => Circle(p, new Vector2(64f, 38f), 14f), _ => Hex("#1C1411"));
        c.Fill(p => Circle(p, new Vector2(64f, 38f), 5f), _ => Hex("#6E615B"));
        if (doubled)
        {
            foreach (var corner in new[] { new Vector2(14f, 14f), new Vector2(114f, 14f), new Vector2(14f, 114f), new Vector2(114f, 114f) })
                c.Fill(p => RoundRect(p, corner, new Vector2(11f, 11f), 3f), _ => Hex("#D9DEE5"));
            c.Fill(p => RoundRect(p, new Vector2(64f, 62f), new Vector2(58f, 6f), 2f), _ => Hex("#C9A447"));
        }
        return c;
    }

    // Kasa (2x2): ahsap sahne kasasi, metal kenar; hasar arttikca catlaklar cogalir.
    private static Canvas DrawCrate(int damage)
    {
        var c = new Canvas(256, 256);
        Func<Vector2, float> box = p => RoundRect(p, new Vector2(128f, 128f), new Vector2(120f, 120f), 18f);
        c.Fill(p => box(p) - 5f, _ => Ink);
        c.Fill(box, p => Vertical(p, Hex("#C98A4B"), Hex("#8A5427"), 240f, 16f));
        for (int k = 0; k < 4; k++)
        {
            float y = 46f + k * 54f;
            c.Fill(p => Mathf.Max(box(p) + 10f, Mathf.Abs(p.y - y) - 2f), _ => new Color(0.3f, 0.16f, 0.07f, 0.6f));
        }
        c.Fill(p => Mathf.Abs(box(p) + 10f) - 7f, _ => Hex("#B7BFC8"));
        foreach (var corner in new[] { new Vector2(28f, 28f), new Vector2(228f, 28f), new Vector2(28f, 228f), new Vector2(228f, 228f) })
            c.Fill(p => Circle(p, corner, 9f), _ => Hex("#E6EAEF"));
        c.Fill(p => Capsule(p, new Vector2(40f, 40f), new Vector2(216f, 216f), 9f), _ => Hex("#7A4A22"));
        c.Fill(p => Capsule(p, new Vector2(40f, 216f), new Vector2(216f, 40f), 9f), _ => Hex("#7A4A22"));
        if (damage >= 1)
        {
            Vector2[] crack = { new Vector2(60f, 210f), new Vector2(88f, 176f), new Vector2(78f, 150f), new Vector2(110f, 128f) };
            c.Fill(p => Polyline(p, crack) - 3f, _ => new Color(0.12f, 0.06f, 0.02f, 0.9f));
        }
        if (damage >= 2)
        {
            Vector2[] crack = { new Vector2(200f, 60f), new Vector2(170f, 90f), new Vector2(182f, 118f), new Vector2(148f, 140f), new Vector2(156f, 176f) };
            c.Fill(p => Polyline(p, crack) - 3.5f, _ => new Color(0.12f, 0.06f, 0.02f, 0.9f));
            c.Fill(p => Capsule(p, new Vector2(182f, 118f), new Vector2(214f, 132f), 2.5f), _ => new Color(0.12f, 0.06f, 0.02f, 0.9f));
        }
        return c;
    }

    // Davul: kirmizi trampet govdesi, beyaz deri ve capraz baget.
    private static Canvas DrawDrum()
    {
        var c = new Canvas(128, 128);
        Func<Vector2, float> shell = p => RoundRect(p, new Vector2(64f, 52f), new Vector2(50f, 30f), 10f);
        var top = Ellipse(new Vector2(64f, 82f), 50f, 18f, 0f);
        c.Fill(p => Mathf.Min(shell(p), top(p)) - 5f, _ => Ink);
        c.Fill(shell, p => Vertical(p, Hex("#FF5A5A"), Hex("#A81F2E"), 82f, 22f));
        for (int k = 0; k < 5; k++)
        {
            float x = 24f + k * 20f;
            c.Fill(p => Mathf.Max(shell(p) + 4f, Capsule(p, new Vector2(x, 30f), new Vector2(x + 10f, 76f), 2.5f)), _ => Hex("#FFD45E"));
        }
        c.Fill(top, p => Vertical(p, Color.white, Hex("#E3DCD3"), 100f, 64f));
        c.Fill(p => Mathf.Abs(top(p)) - 2.5f, _ => Hex("#B7BFC8"));
        c.Fill(p => Capsule(p, new Vector2(30f, 118f), new Vector2(74f, 84f), 4.5f), _ => Hex("#E9C48E"));
        c.Fill(p => Capsule(p, new Vector2(98f, 118f), new Vector2(54f, 84f), 4.5f), _ => Hex("#E9C48E"));
        return c;
    }

    // Kablo: iki hucre arasinda dikey, kivrimli siyah kablo (32x128).
    private static Canvas DrawCable()
    {
        var c = new Canvas(32, 128);
        var pts = new Vector2[17];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(16f + 6f * Mathf.Sin(i * 0.8f), 4f + i * 7.5f);
        c.Fill(p => Polyline(p, pts) - 7f, _ => Ink);
        c.Fill(p => Polyline(p, pts) - 4.5f, p => Vertical(p, Hex("#4A4F57"), Hex("#22252A"), 128f, 0f));
        c.Fill(p => RoundRect(p, new Vector2(16f, 8f), new Vector2(9f, 7f), 2f), _ => Hex("#FFC94A"));
        c.Fill(p => RoundRect(p, new Vector2(16f, 120f), new Vector2(9f, 7f), 2f), _ => Hex("#FFC94A"));
        return c;
    }

    // Bant oku: hucre zemininde yari saydam ileri oku (saga bakar; gorunum dondurur).
    private static Canvas DrawConveyorArrow()
    {
        var c = new Canvas(128, 128);
        c.Fill(p => RoundRect(p, new Vector2(64f, 64f), new Vector2(60f, 60f), 14f), _ => new Color(0.2f, 0.18f, 0.25f, 0.55f));
        for (int k = 0; k < 2; k++)
        {
            Vector2[] chev = { new Vector2(34f + k * 34f, 92f), new Vector2(62f + k * 34f, 64f), new Vector2(34f + k * 34f, 36f) };
            c.Fill(p => Polyline(p, chev) - 7f, _ => new Color(1f, 0.85f, 0.3f, 0.85f));
        }
        return c;
    }

    // Teleport: mor-turkuaz parlayan halka.
    private static Canvas DrawTeleport()
    {
        var c = new Canvas(128, 128);
        Vector2 o = new Vector2(64f, 64f);
        c.Fill(p => Circle(p, o, 62f), p => new Color(0.5f, 0.35f, 1f, 0.35f * Mathf.Clamp01(1f - (p - o).magnitude / 62f)));
        c.Fill(p => Ring(p, o, 50f, 7f), p => Color.Lerp(Hex("#7DF2FF"), Hex("#B27CFF"), Mathf.InverseLerp(14f, 114f, p.y)));
        c.Fill(p => Ring(p, o, 36f, 3f), _ => new Color(1f, 1f, 1f, 0.7f));
        return c;
    }

    // Super Pena: gokkusagi kenarli buyuk pena ve yildizlar.
    private static Canvas DrawSuperPick()
    {
        var c = new Canvas(128, 128);
        Vector2[] tri = { new Vector2(26f, 104f), new Vector2(102f, 104f), new Vector2(64f, 30f) };
        Func<Vector2, float> pick = p => Polygon(p, tri) - 20f;
        c.Fill(p => Circle(p, new Vector2(64f, 70f), 62f), p => new Color(1f, 0.6f, 1f, 0.35f * Mathf.Clamp01(1f - (p - new Vector2(64f, 70f)).magnitude / 62f)));
        c.Fill(p => pick(p) - 9f, p => Color.HSVToRGB(Mathf.Repeat(Mathf.Atan2(p.y - 70f, p.x - 64f) / (2f * Mathf.PI), 1f), 0.7f, 1f));
        c.Fill(p => pick(p) - 4f, _ => Ink);
        c.Fill(pick, p => Vertical(p, GoldStyle.Top, GoldStyle.Bottom, 120f, 22f));
        Vector2[] spark = Star(new Vector2(64f, 78f), 18f, 7f);
        c.Fill(p => Polygon(p, spark), _ => Color.white);
        c.Fill(p => RoundRect(p, new Vector2(64f, 56f), new Vector2(16f, 5f), 3f), _ => Hex("#AF6214"));
        c.Fill(p => RoundRect(p, new Vector2(64f, 56f), new Vector2(3f, 9f), 2f), _ => Hex("#AF6214"));
        return c;
    }

    // Havai fisek: kirmizi-beyaz roket, alevli kuyruk.
    private static Canvas DrawFirework()
    {
        var c = new Canvas(128, 128);
        Func<Vector2, float> body = p => RoundRect(p, new Vector2(64f, 66f), new Vector2(17f, 30f), 8f);
        Vector2[] nose = { new Vector2(44f, 94f), new Vector2(84f, 94f), new Vector2(64f, 124f) };
        Vector2[] flame = { new Vector2(50f, 36f), new Vector2(78f, 36f), new Vector2(64f, 4f) };
        c.Fill(p => Polygon(p, flame) - 3f, p => Vertical(p, Hex("#FFE27A"), Hex("#FF6A2A"), 36f, 6f));
        c.Fill(p => Mathf.Min(body(p), Polygon(p, nose)) - 5f, _ => Ink);
        c.Fill(body, p => Mathf.Repeat(p.y, 20f) < 10f ? Hex("#E3463C") : Color.white);
        c.Fill(p => Polygon(p, nose), p => Vertical(p, Hex("#FFDA62"), Hex("#F29E26"), 124f, 94f));
        c.Fill(p => Mathf.Min(Capsule(p, new Vector2(44f, 40f), new Vector2(30f, 26f), 5f), Capsule(p, new Vector2(84f, 40f), new Vector2(98f, 26f), 5f)), _ => Hex("#3D7BE8"));
        return c;
    }

    // Duman silahi: gri kutu, ustunde duman bulutu.
    private static Canvas DrawSmokeCan()
    {
        var c = new Canvas(128, 128);
        Func<Vector2, float> can = p => RoundRect(p, new Vector2(64f, 44f), new Vector2(30f, 32f), 10f);
        c.Fill(p => can(p) - 5f, _ => Ink);
        c.Fill(can, p => Vertical(p, Hex("#8FA0B3"), Hex("#4A5868"), 76f, 12f));
        c.Fill(p => RoundRect(p, new Vector2(64f, 44f), new Vector2(30f, 6f), 2f), _ => Hex("#FFC94A"));
        foreach (var (o, r) in new[] { (new Vector2(48f, 92f), 18f), (new Vector2(72f, 100f), 22f), (new Vector2(90f, 86f), 15f) })
        {
            c.Fill(p => Circle(p, o, r + 4f), _ => new Color(Ink.r, Ink.g, Ink.b, 0.8f));
            c.Fill(p => Circle(p, o, r), p => Vertical(p, Color.white, Hex("#C9D1DA"), o.y + r, o.y - r));
        }
        return c;
    }

    // Duman bulutu efekti (yumusak kenarli gri leke).
    private static Canvas DrawSmokeCloud()
    {
        var c = new Canvas(128, 128);
        foreach (var (o, r) in new[] { (new Vector2(44f, 60f), 30f), (new Vector2(78f, 70f), 34f), (new Vector2(64f, 44f), 28f), (new Vector2(60f, 88f), 24f) })
            c.Fill(p => Circle(p, o, r), p => new Color(0.85f, 0.88f, 0.92f, 0.5f * Mathf.Clamp01(1f - (p - o).magnitude / r) + 0.15f));
        return c;
    }
}
