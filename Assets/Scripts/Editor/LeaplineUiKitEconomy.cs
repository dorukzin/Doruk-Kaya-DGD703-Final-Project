using System;
using UnityEngine;

// Ekonomi gorselleri: altin plak ikonu ve uc sandik (kodla cizilir; Assets/Art/Painted altinda ayni adla resim varsa o kullanilir).
public static partial class LeaplineUiKit
{
    public static Sprite IconPlate, ChestSmall, ChestBig, ChestSuper, IconSp;

    private static void BuildEconomyArt()
    {
        IconPlate = Save("UI_Icon_Plate", DrawPlate(), Vector4.zero);
        ChestSmall = Save("UI_Chest_Small", DrawChest(Hex("#B9773E"), Hex("#6E3F1C"), Hex("#C9CED8")), Vector4.zero);
        ChestBig = Save("UI_Chest_Big", DrawChest(Hex("#4F7FD6"), Hex("#233F82"), Hex("#F2C14E")), Vector4.zero);
        ChestSuper = Save("UI_Chest_Super", DrawChest(Hex("#9B5CF0"), Hex("#4A2391"), Hex("#FFD86B")), Vector4.zero);
        IconSp = Save("UI_Icon_Sp", DrawSpStar(), Vector4.zero);
    }

    private static void ApplyPaintedEconomyArt()
    {
        IconPlate = Painted("UI_Icon_Plate", IconPlate);
        ChestSmall = Painted("UI_Chest_Small", ChestSmall);
        ChestBig = Painted("UI_Chest_Big", ChestBig);
        ChestSuper = Painted("UI_Chest_Super", ChestSuper);
    }

    // Altin plak: altin disk, ince oluklar, ortada kirmizi etiket ve parlama.
    private static Canvas DrawPlate()
    {
        var c = new Canvas(128, 128);
        var o = new Vector2(64f, 64f);
        c.Fill(p => Circle(p, o, 60f), _ => Ink);
        c.Fill(p => Circle(p, o, 55f), p => Vertical(p, Hex("#FFE58A"), Hex("#C98A1E"), 118f, 10f));
        for (int k = 0; k < 4; k++)
        {
            float r = 46f - k * 7f;
            c.Fill(p => Ring(p, o, r, 0.9f), _ => new Color(0.55f, 0.34f, 0.05f, 0.55f));
        }
        c.Fill(p => Circle(p, o, 18f), _ => Hex("#D8433A"));
        c.Fill(p => Ring(p, o, 18f, 1.6f), _ => Hex("#7A1E18"));
        c.Fill(p => Circle(p, o, 4.5f), _ => Ink);
        c.Fill(p => Mathf.Max(Circle(p, o, 52f), -Circle(p, o, 38f), Capsule(p, new Vector2(30f, 96f), new Vector2(58f, 112f), 6f)),
            _ => new Color(1f, 1f, 1f, 0.55f));
        return c;
    }

    // Sandik: govde + kapak (renkli tahta), metal kosebentler ve kilit.
    private static Canvas DrawChest(Color wood, Color woodDark, Color metal)
    {
        var c = new Canvas(256, 256);
        Func<Vector2, float> body = p => RoundRect(p, new Vector2(128f, 92f), new Vector2(104f, 62f), 14f);
        Func<Vector2, float> lid = p => Mathf.Min(RoundRect(p, new Vector2(128f, 170f), new Vector2(108f, 28f), 14f),
            Mathf.Max(Circle(p, new Vector2(128f, 120f), 120f), -(p.y - 168f)));
        c.Fill(p => Mathf.Min(body(p), lid(p)) - 6f, _ => Ink);
        c.Fill(body, p => Vertical(p, wood, woodDark, 154f, 30f));
        c.Fill(lid, p => Vertical(p, Color.Lerp(wood, Color.white, 0.18f), wood, 236f, 140f));
        c.Fill(p => RoundRect(p, new Vector2(128f, 146f), new Vector2(112f, 7f), 3f), _ => metal);
        foreach (float x in new[] { 52f, 204f })
            c.Fill(p => Mathf.Max(Mathf.Min(body(p), lid(p)), Mathf.Abs(p.x - x) - 9f), _ => metal);
        c.Fill(p => RoundRect(p, new Vector2(128f, 128f), new Vector2(20f, 24f), 6f) - 4f, _ => Ink);
        c.Fill(p => RoundRect(p, new Vector2(128f, 128f), new Vector2(20f, 24f), 6f), _ => metal);
        c.Fill(p => Capsule(p, new Vector2(128f, 132f), new Vector2(128f, 120f), 4f), _ => Ink);
        c.Fill(p => Capsule(p, new Vector2(40f, 200f), new Vector2(96f, 214f), 5f), _ => new Color(1f, 1f, 1f, 0.4f));
        return c;
    }

    // SP: mor yildiz rozet.
    private static Canvas DrawSpStar()
    {
        var c = new Canvas(128, 128);
        var pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = i % 2 == 0 ? 58f : 26f;
            pts[i] = new Vector2(64f + Mathf.Cos(a) * r, 62f + Mathf.Sin(a) * r);
        }
        c.Fill(p => Polygon(p, pts) - 5f, _ => Ink);
        c.Fill(p => Polygon(p, pts), p => Vertical(p, Hex("#E4B8FF"), Hex("#8A43E0"), 120f, 8f));
        return c;
    }
}
