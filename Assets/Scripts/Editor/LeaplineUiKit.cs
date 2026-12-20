using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// LEAPLINE UI paketi: butonlar, cerceveler, ikonlar ve bolum penalari kodla cizilir (Assets/Art/UI/Kit).
// Her sekil bir "isaretli mesafe" fonksiyonudur (SDF): kenarlar bu sayede her boyutta yumusak kalir.
// Tarz: koyu murdum kontur, alt kenarda koyu "dudak" (3B buton hissi), ustte parlak bir yansima.
// Yazi tipi: Lilita One (OFL lisansli, Assets/Fonts/LilitaOneLicense.txt). TMP font asset'i ve
// kontur + golge materyali de burada uretilir.
public static partial class LeaplineUiKit
{
    public const string Folder = "Assets/Art/UI/Kit";
    private const string FontSourcePath = "Assets/Fonts/LilitaOneRegular.ttf";
    private const string FontAssetPath = "Assets/Fonts/LilitaOne SDF.asset";
    private const string FontOutlinePath = "Assets/Fonts/LilitaOne Outline.mat";
    private const string FontSoftPath = "Assets/Fonts/LilitaOne Soft.mat";
    // Lilita One'da Turkce I/S/G harfleri (noktali buyuk I, S ve G'nin Turkce halleri) yok.
    // Eksik harfler en yakin gorunen Paytone One'dan (OFL) gelir.
    private const string FallbackSourcePath = "Assets/Fonts/PaytoneOneRegular.ttf";
    private const string FallbackAssetPath = "Assets/Fonts/PaytoneOne SDF.asset";

    // Paket paleti
    public static readonly Color Ink = Hex("#351A13");
    public static readonly Color Cream = Hex("#FFF6E2");
    public static readonly Color Gold = Hex("#FFC94A");
    public static readonly Color Violet = Hex("#ED886E");
    public static readonly Color Deep = Hex("#572C21");
    public static readonly Color Muted = Hex("#E5BAAF");

    public static Sprite ButtonGreen, ButtonGold, ButtonBlue, ButtonRed, ButtonPurple, ButtonDark;
    public static Sprite Frame, Tile, Inset, Pill, NavBar, Ribbon, Round;
    public static Sprite Paper, SwitchTrack, SwitchKnob;
    public static Sprite IconTrophy, IconInfinity, IconGuitar, IconBag, IconLock, IconGear, IconFriends;
    public static Sprite IconStar, IconStarEmpty, IconPlay, IconGem, IconCheck, IconCrown, IconClose, IconPause, IconHeart;
    public static Sprite PickGold, PickGreen, PickDark, PickRed;
    // Oyundaki notalar: beyaz nota tel rengine boyanir; altin nota 5 sayar; bozuk nota (morumsu, catlak) can goturur.
    public static Sprite NoteWhite, NoteGold, NoteSour;
    public static Sprite PianoBody, PianoInterior, PianoLid, PianoHammer;
    // Tahta alti karakter guclendirmeleri: DJ, Cadi, Saksafoncu, Korgi (kapak karakterleri).
    public static readonly Sprite[] BoosterFaces = new Sprite[4];
    public static readonly string[] BoosterFaceNames = { "DJ", "Witch", "Sax", "Corgi" };
    public static TMP_FontAsset Font;
    public static Material FontOutline;
    public static Material FontSoft;

    private struct Style
    {
        public Color Top, Bottom, Lip;
        public Style(string top, string bottom, string lip)
        {
            Top = Hex(top);
            Bottom = Hex(bottom);
            Lip = Hex(lip);
        }
    }

    private static readonly Style Green = new Style("#A2EC5E", "#45B52E", "#2B7A1D");
    private static readonly Style GoldStyle = new Style("#FFDA62", "#F29E26", "#AF6214");
    private static readonly Style Blue = new Style("#76F8E7", "#37D9C3", "#229C8C");
    private static readonly Style Red = new Style("#FF8474", "#E3463C", "#9C2A22");
    private static readonly Style Purple = new Style("#FCAC98", "#E27054", "#A0452E");
    private static readonly Style Dark = new Style("#985A4A", "#703D31", "#49241B");

    public static void Build()
    {
        Directory.CreateDirectory(Folder);

        ButtonGreen = Save("UI_Button_Green", DrawButton(Green), new Vector4(52, 50, 52, 58));
        ButtonGold = Save("UI_Button_Gold", DrawButton(GoldStyle), new Vector4(52, 50, 52, 58));
        ButtonBlue = Save("UI_Button_Blue", DrawButton(Blue), new Vector4(52, 50, 52, 58));
        ButtonRed = Save("UI_Button_Red", DrawButton(Red), new Vector4(52, 50, 52, 58));
        ButtonPurple = Save("UI_Button_Purple", DrawButton(Purple), new Vector4(52, 50, 52, 58));
        ButtonDark = Save("UI_Button_Dark", DrawButton(Dark), new Vector4(52, 50, 52, 58));

        Frame = Save("UI_Panel_Frame", DrawFrame(), new Vector4(84, 84, 84, 84));
        Tile = Save("UI_Panel_Tile", DrawTile(), new Vector4(44, 44, 44, 44));
        Inset = Save("UI_Panel_Inset", DrawInset(), new Vector4(40, 40, 40, 40));
        Pill = Save("UI_Panel_Pill", DrawPill(), new Vector4(48, 48, 48, 48));
        NavBar = Save("UI_Panel_NavBar", DrawNavBar(), new Vector4(60, 20, 60, 60));
        Ribbon = Save("UI_Panel_Ribbon", DrawRibbon(), new Vector4(110, 40, 110, 40));
        Round = Save("UI_Button_Round", DrawRound(), Vector4.zero);
        Paper = Save("UI_Panel_Paper", DrawPaper(), new Vector4(44, 44, 44, 44));
        SwitchTrack = Save("UI_Switch_Track", DrawSwitchTrack(), new Vector4(48, 48, 48, 48));
        SwitchKnob = Save("UI_Switch_Knob", DrawSwitchKnob(), Vector4.zero);

        IconTrophy = Save("UI_Icon_Trophy", DrawTrophy(), Vector4.zero);
        IconInfinity = Save("UI_Icon_Infinity", DrawInfinity(), Vector4.zero);
        IconGuitar = Save("UI_Icon_Guitar", DrawGuitar(), Vector4.zero);
        IconBag = Save("UI_Icon_Bag", DrawBag(), Vector4.zero);
        IconLock = Save("UI_Icon_Lock", DrawLock(), Vector4.zero);
        IconGear = Save("UI_Icon_Gear", DrawGear(), Vector4.zero);
        IconFriends = Save("UI_Icon_Friends", DrawFriends(), Vector4.zero);
        IconStar = Save("UI_Icon_Star", DrawStar(true), Vector4.zero);
        IconStarEmpty = Save("UI_Icon_StarEmpty", DrawStar(false), Vector4.zero);
        IconPlay = Save("UI_Icon_Play", DrawPlay(), Vector4.zero);
        IconGem = Save("UI_Icon_NoteCoin", DrawNote(Hex("#FFEB8A"), Hex("#F2981C"), false), Vector4.zero);
        IconCheck = Save("UI_Icon_Check", DrawCheck(), Vector4.zero);
        IconCrown = Save("UI_Icon_Crown", DrawCrown(), Vector4.zero);
        IconClose = Save("UI_Icon_Close", DrawClose(), Vector4.zero);
        IconPause = Save("UI_Icon_Pause", DrawPause(), Vector4.zero);
        IconHeart = Save("UI_Icon_Heart", DrawHeart(), Vector4.zero);

        PickGold = Save("UI_Pick_Gold", DrawPick(GoldStyle), Vector4.zero);
        PickGreen = Save("UI_Pick_Green", DrawPick(Green), Vector4.zero);
        PickDark = Save("UI_Pick_Dark", DrawPick(Dark), Vector4.zero);
        PickRed = Save("UI_Pick_Red", DrawPick(Red), Vector4.zero);

        NoteWhite = Save("UI_Note_White", DrawNote(Color.white, Hex("#F1D9D3"), false), Vector4.zero);
        NoteGold = Save("UI_Note_Gold", DrawNote(Hex("#FFF09A"), Hex("#F29A1E"), false), Vector4.zero);
        NoteSour = Save("UI_Note_Sour", DrawNote(Hex("#C39BF2"), Hex("#7A4AC4"), true), Vector4.zero);

        PianoBody = Save("UI_Piano_Body", DrawPianoBody(), Vector4.zero);
        PianoInterior = Save("UI_Piano_Inside", DrawPianoInterior(), Vector4.zero);
        PianoLid = Save("UI_Piano_Lid", DrawPianoLid(), Vector4.zero);
        PianoHammer = Save("UI_Piano_Hammer", DrawHammer(), Vector4.zero);

        BuildPuzzleArt();
        ApplyPaintedArt();

        BuildFont();
    }

    // ------------------------------------------------------------ YAZI TIPI

    private static void AddTurkishFallback(TMP_FontAsset font)
    {
        var source = AssetDatabase.LoadAssetAtPath<Font>(FallbackSourcePath);
        if (source == null) return;
        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackAssetPath);
        if (fallback == null)
        {
            fallback = TMP_FontAsset.CreateFontAsset(source, 72, 9, GlyphRenderMode.SDFAA, 512, 512,
                AtlasPopulationMode.Dynamic, false);
            fallback.name = "PaytoneOne SDF";
            AssetDatabase.CreateAsset(fallback, FallbackAssetPath);
            fallback.atlasTexture.name = "PaytoneOne SDF Atlas";
            fallback.material.name = "PaytoneOne SDF Material";
            AssetDatabase.AddObjectToAsset(fallback.atlasTexture, fallback);
            AssetDatabase.AddObjectToAsset(fallback.material, fallback);
            fallback.TryAddCharacters("\u0130\u015E\u015F\u011E\u011F");
            EditorUtility.SetDirty(fallback);
        }
        if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
        if (!font.fallbackFontAssetTable.Contains(fallback))
        {
            font.fallbackFontAssetTable.Add(fallback);
            EditorUtility.SetDirty(font);
        }
        // Lilita'da olan Turkce harfler (U, O, C noktali/kancali halleri ve noktasiz i) atlasa onceden eklenir.
        font.TryAddCharacters("\u00DC\u00FC\u00D6\u00F6\u00C7\u00E7\u0131");
        AssetDatabase.SaveAssets();
    }

    private static void BuildFont()
    {
        var source = AssetDatabase.LoadAssetAtPath<Font>(FontSourcePath);
        if (source == null)
        {
            Debug.LogWarning("LEAPLINE: " + FontSourcePath + " yok, varsayilan TMP fontu kullanilacak.");
            Font = TMP_Settings.defaultFontAsset;
            FontOutline = Font != null ? Font.material : null;
            FontSoft = FontOutline;
            return;
        }

        // Font asset'i bir kez uretilir (yeniden uretmek sahnelerdeki baglantilari bozardi).
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null)
        {
            font = TMP_FontAsset.CreateFontAsset(source, 72, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, false);
            font.name = "LilitaOne SDF";
            AssetDatabase.CreateAsset(font, FontAssetPath);
            font.atlasTexture.name = "LilitaOne SDF Atlas";
            font.material.name = "LilitaOne SDF Material";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            font.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~");
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
        }

        AddTurkishFallback(font);

        // Basliklar ve butonlar: kalin koyu kontur + alttan golge (mobil oyun yazisi).
        var outline = LoadOrCreateMaterial(FontOutlinePath, font, "LilitaOne Outline");
        outline.SetFloat("_OutlineWidth", 0.24f);
        outline.SetColor("_OutlineColor", Ink);
        outline.SetFloat("_FaceDilate", 0.12f);
        outline.EnableKeyword("UNDERLAY_ON");
        outline.SetColor("_UnderlayColor", new Color(Ink.r, Ink.g, Ink.b, 0.9f));
        outline.SetFloat("_UnderlayOffsetX", 0f);
        outline.SetFloat("_UnderlayOffsetY", -0.9f);
        outline.SetFloat("_UnderlayDilate", 0.3f);
        outline.SetFloat("_UnderlaySoftness", 0f);
        EditorUtility.SetDirty(outline);

        // Kucuk yazilar: ince kontur, golgesiz (okunur kalsin).
        var soft = LoadOrCreateMaterial(FontSoftPath, font, "LilitaOne Soft");
        soft.SetFloat("_OutlineWidth", 0.12f);
        soft.SetColor("_OutlineColor", new Color(Ink.r, Ink.g, Ink.b, 0.85f));
        EditorUtility.SetDirty(soft);

        AssetDatabase.SaveAssets();
        Font = font;
        FontOutline = outline;
        FontSoft = soft;
    }

    private static Material LoadOrCreateMaterial(string path, TMP_FontAsset font, string name)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(font.material) { name = name };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // ------------------------------------------------------------ BUTON + PANELLER

    // 160x160, 9-slice. Kontur > dudak (alt) > degrade yuz > ust parlama.
    private static Canvas DrawButton(Style style)
    {
        const int size = 160;
        var c = new Canvas(size, size);
        Vector2 mid = new Vector2(size / 2f, size / 2f);
        c.Fill(p => RoundRect(p, mid, new Vector2(78f, 78f), 46f), _ => Ink);
        c.Fill(p => RoundRect(p, mid + new Vector2(0f, -2f), new Vector2(71f, 70f), 40f), _ => style.Lip);
        Vector2 faceCenter = new Vector2(80f, 87f);
        Vector2 faceHalf = new Vector2(71f, 63f);
        c.Fill(p => RoundRect(p, faceCenter, faceHalf, 40f), p => Vertical(p, style.Top, style.Bottom, 150f, 24f));
        // Alt kenarda ince koyu cizgi: yuz dudaktan ayrilsin.
        c.Fill(p => Mathf.Max(Mathf.Abs(RoundRect(p, faceCenter, faceHalf, 40f)) - 1.2f, p.y - 40f),
            _ => new Color(style.Lip.r * 0.8f, style.Lip.g * 0.8f, style.Lip.b * 0.8f, 0.8f));
        // Ust parlama
        c.Fill(p => RoundRect(p, new Vector2(80f, 126f), new Vector2(58f, 17f), 17f),
            p => new Color(1f, 1f, 1f, Mathf.Lerp(0.12f, 0.34f, Mathf.InverseLerp(110f, 142f, p.y))));
        return c;
    }

    // Pencere: altin cerceve + koyu murdum ic. 256x256, 9-slice 84.
    private static Canvas DrawFrame()
    {
        const int size = 256;
        var c = new Canvas(size, size);
        Vector2 mid = new Vector2(128f, 128f);
        c.Fill(p => RoundRect(p, mid, new Vector2(126f, 126f), 66f), _ => Ink);
        c.Fill(p => RoundRect(p, mid, new Vector2(119f, 119f), 59f), p => Vertical(p, Hex("#FFDF7A"), Hex("#E4912A"), 245f, 10f));
        c.Fill(p => Mathf.Max(RoundRect(p, mid, new Vector2(119f, 119f), 59f), -(p.y - 200f)),
            p => new Color(1f, 1f, 1f, 0.22f * Mathf.InverseLerp(200f, 246f, p.y)));
        c.Fill(p => RoundRect(p, mid, new Vector2(104f, 104f), 46f), _ => Ink);
        c.Fill(p => RoundRect(p, mid, new Vector2(100f, 100f), 42f), p => Vertical(p, Hex("#7A3F30"), Hex("#4D251B"), 228f, 28f));
        // Ic ust kenarda hafif golge: cerceve ice gomulu gibi dursun.
        c.Fill(p => Mathf.Max(RoundRect(p, mid, new Vector2(100f, 100f), 42f), -(p.y - 214f)),
            p => new Color(0f, 0f, 0f, 0.25f * Mathf.InverseLerp(214f, 228f, p.y)));
        return c;
    }

    // Kart: acik murdum degrade, koyu kontur, ustte parlama. 128x128, 9-slice 44.
    private static Canvas DrawTile()
    {
        const int size = 128;
        var c = new Canvas(size, size);
        Vector2 mid = new Vector2(64f, 64f);
        c.Fill(p => RoundRect(p, mid, new Vector2(63f, 63f), 34f), _ => Ink);
        c.Fill(p => RoundRect(p, mid + new Vector2(0f, -2f), new Vector2(58f, 57f), 29f), _ => Hex("#4D261C"));
        c.Fill(p => RoundRect(p, mid + new Vector2(0f, 3f), new Vector2(58f, 56f), 29f), p => Vertical(p, Hex("#B15F4B"), Hex("#783E30"), 120f, 12f));
        c.Fill(p => Mathf.Max(Mathf.Abs(RoundRect(p, mid + new Vector2(0f, 3f), new Vector2(58f, 56f), 29f)) - 1.5f, -(p.y - 96f)),
            _ => new Color(1f, 1f, 1f, 0.28f));
        return c;
    }

    // Kagit kart: krem zemin, yumusak kahve kenar. Uzun yazilar (hikaye) koyu renkle rahat okunur. 128x128, 9-slice 44.
    private static Canvas DrawPaper()
    {
        const int size = 128;
        var c = new Canvas(size, size);
        Vector2 mid = new Vector2(64f, 64f);
        c.Fill(p => RoundRect(p, mid, new Vector2(63f, 63f), 34f), _ => Hex("#6B4A33"));
        c.Fill(p => RoundRect(p, mid + new Vector2(0f, 1f), new Vector2(59f, 58f), 30f), p => Vertical(p, Hex("#FFF8EA"), Hex("#F0DFC0"), 120f, 8f));
        c.Fill(p => Mathf.Max(Mathf.Abs(RoundRect(p, mid + new Vector2(0f, 1f), new Vector2(59f, 58f), 30f)) - 1.4f, -(p.y - 100f)),
            _ => new Color(1f, 1f, 1f, 0.7f));
        return c;
    }

    // Ac/kapa dugmesinin yolu: beyaz-gri hap (renk Image.color ile verilir: acik yesil, kapali kahve). 160x96, 9-slice 48.
    private static Canvas DrawSwitchTrack()
    {
        var c = new Canvas(160, 96);
        Vector2 mid = new Vector2(80f, 48f);
        c.Fill(p => RoundRect(p, mid, new Vector2(79f, 47f), 47f), _ => new Color(0.16f, 0.09f, 0.06f, 0.9f));
        c.Fill(p => RoundRect(p, mid, new Vector2(74f, 42f), 42f), p => Vertical(p, Hex("#C9C9C9"), Color.white, 88f, 8f));
        c.Fill(p => Mathf.Max(RoundRect(p, mid, new Vector2(74f, 42f), 42f), -(p.y - 74f)),
            p => new Color(0f, 0f, 0f, 0.22f * Mathf.InverseLerp(74f, 90f, p.y)));
        return c;
    }

    // Ac/kapa dugmesinin topuzu: krem daire, koyu kenar ve ustte parlama. 96x96.
    private static Canvas DrawSwitchKnob()
    {
        const int size = 96;
        var c = new Canvas(size, size);
        Vector2 mid = new Vector2(48f, 48f);
        c.Fill(p => Circle(p, mid + new Vector2(0f, -3f), 45f), _ => new Color(0f, 0f, 0f, 0.3f));
        c.Fill(p => Circle(p, mid, 44f), _ => Hex("#4A2A1C"));
        c.Fill(p => Circle(p, mid, 40f), p => Vertical(p, Hex("#FFFDF6"), Hex("#EAD7B6"), 88f, 8f));
        c.Fill(p => Circle(p, mid + new Vector2(-10f, 14f), 13f), _ => new Color(1f, 1f, 1f, 0.55f));
        return c;
    }

    // Gomulu kutu: liste satirlari ve sayaclar. 128x128, 9-slice 40.
    private static Canvas DrawInset()
    {
        const int size = 128;
        var c = new Canvas(size, size);
        Vector2 mid = new Vector2(64f, 64f);
        c.Fill(p => RoundRect(p, mid, new Vector2(63f, 63f), 32f), _ => new Color(Ink.r, Ink.g, Ink.b, 0.95f));
        c.Fill(p => RoundRect(p, mid, new Vector2(59f, 59f), 28f), _ => Hex("#442118"));
        c.Fill(p => Mathf.Max(RoundRect(p, mid, new Vector2(59f, 59f), 28f), -(p.y - 104f)),
            p => new Color(0f, 0f, 0f, 0.35f * Mathf.InverseLerp(104f, 122f, p.y)));
        c.Fill(p => Mathf.Max(Mathf.Abs(RoundRect(p, mid, new Vector2(59f, 59f), 28f)) - 1.2f, p.y - 28f),
            _ => new Color(1f, 1f, 1f, 0.12f));
        return c;
    }

    // Hap: tamamen yuvarlak uclu sayac kutusu. 128x96, 9-slice 48.
    private static Canvas DrawPill()
    {
        var c = new Canvas(128, 96);
        Vector2 mid = new Vector2(64f, 48f);
        c.Fill(p => RoundRect(p, mid, new Vector2(63f, 47f), 47f), _ => Ink);
        c.Fill(p => RoundRect(p, mid, new Vector2(58f, 42f), 42f), p => Vertical(p, Hex("#603126"), Hex("#3F1E16"), 90f, 6f));
        c.Fill(p => Mathf.Max(Mathf.Abs(RoundRect(p, mid, new Vector2(58f, 42f), 42f)) - 1.3f, -(p.y - 70f)),
            _ => new Color(1f, 1f, 1f, 0.2f));
        return c;
    }

    // Alt menu cubugu: ustte altin cizgi, koyu degrade. 128x128, 9-slice.
    private static Canvas DrawNavBar()
    {
        var c = new Canvas(128, 128);
        c.Fill(p => RoundRect(p, new Vector2(64f, 40f), new Vector2(70f, 88f), 40f), _ => Ink);
        c.Fill(p => RoundRect(p, new Vector2(64f, 36f), new Vector2(70f, 86f), 36f), p => Vertical(p, Hex("#FFD66B"), Hex("#E39A33"), 122f, 110f));
        c.Fill(p => RoundRect(p, new Vector2(64f, 30f), new Vector2(70f, 84f), 32f), _ => Ink);
        c.Fill(p => RoundRect(p, new Vector2(64f, 26f), new Vector2(70f, 83f), 29f), p => Vertical(p, Hex("#783E2F"), Hex("#3D1D15"), 108f, 0f));
        return c;
    }

    // Baslik seridi: ortada kirmizi bant (krem yazi okunur kalsin), iki ucta katlanmis koyu kuyruk. 320x120, 9-slice 110.
    private static Canvas DrawRibbon()
    {
        var c = new Canvas(320, 120);
        Vector2[] leftTail = { new Vector2(4f, 30f), new Vector2(70f, 30f), new Vector2(70f, 86f), new Vector2(4f, 86f), new Vector2(26f, 58f) };
        Vector2[] rightTail = Mirror(leftTail, 320f);
        Func<Vector2, float> tails = p => Mathf.Min(Polygon(p, leftTail), Polygon(p, rightTail));
        c.Fill(p => tails(p) - 4f, _ => Ink);
        c.Fill(tails, p => Vertical(p, Hex("#B8283A"), Hex("#7E1430"), 86f, 30f));
        c.Fill(p => RoundRect(p, new Vector2(160f, 64f), new Vector2(124f, 46f), 16f), _ => Ink);
        c.Fill(p => RoundRect(p, new Vector2(160f, 64f), new Vector2(119f, 41f), 12f), p => Vertical(p, Hex("#FF6E5E"), Hex("#D9324A"), 104f, 24f));
        c.Fill(p => RoundRect(p, new Vector2(160f, 92f), new Vector2(108f, 9f), 9f), _ => new Color(1f, 1f, 1f, 0.3f));
        return c;
    }

    // Yuvarlak buton (beyaz, Image rengiyle boyanir): ikon butonlari icin. 128x128.
    private static Canvas DrawRound()
    {
        var c = new Canvas(128, 128);
        Vector2 mid = new Vector2(64f, 64f);
        c.Fill(p => Circle(p, mid, 62f), _ => Ink);
        c.Fill(p => Circle(p, mid + new Vector2(0f, -3f), 56f), _ => new Color(0.55f, 0.55f, 0.6f));
        c.Fill(p => Circle(p, mid + new Vector2(0f, 3f), 55f), p => Vertical(p, Color.white, new Color(0.8f, 0.8f, 0.84f), 118f, 12f));
        c.Fill(p => RoundRect(p, new Vector2(64f, 98f), new Vector2(34f, 12f), 12f), _ => new Color(1f, 1f, 1f, 0.45f));
        return c;
    }

    // ------------------------------------------------------------ IKONLAR (128x128, koyu konturlu)

    private static Canvas Icon(Func<Vector2, float> shape, Func<Vector2, Color> color, float outline = 6f)
    {
        var c = new Canvas(128, 128);
        c.Fill(p => shape(p) - outline, _ => Ink);
        c.Fill(shape, color);
        return c;
    }

    private static void Gloss(Canvas c, Func<Vector2, float> shape, float fromY, float alpha)
    {
        c.Fill(p => Mathf.Max(shape(p) + 5f, -(p.y - fromY)), p => new Color(1f, 1f, 1f, alpha * Mathf.InverseLerp(fromY, fromY + 30f, p.y)));
    }

    private static Canvas DrawTrophy()
    {
        Vector2[] cup = { new Vector2(30f, 112f), new Vector2(98f, 112f), new Vector2(90f, 76f), new Vector2(76f, 62f), new Vector2(52f, 62f), new Vector2(38f, 76f) };
        Func<Vector2, float> shape = p =>
        {
            float d = Polygon(p, cup) - 2f;
            d = Mathf.Min(d, Mathf.Max(Ring(p, new Vector2(30f, 92f), 14f, 5f), p.x - 31f));
            d = Mathf.Min(d, Mathf.Max(Ring(p, new Vector2(98f, 92f), 14f, 5f), 97f - p.x));
            d = Mathf.Min(d, RoundRect(p, new Vector2(64f, 52f), new Vector2(8f, 12f), 3f));
            d = Mathf.Min(d, RoundRect(p, new Vector2(64f, 37f), new Vector2(19f, 5f), 3f));
            d = Mathf.Min(d, RoundRect(p, new Vector2(64f, 24f), new Vector2(30f, 9f), 5f));
            return d;
        };
        var c = Icon(shape, p => Vertical(p, Hex("#FFE27A"), Hex("#EE9420"), 112f, 16f));
        var star = Star(new Vector2(64f, 88f), 15f, 6.5f);
        c.Fill(p => Polygon(p, star), _ => Hex("#FFF4C6"));
        Gloss(c, p => Polygon(p, cup), 96f, 0.35f);
        return c;
    }

    // Sonsuzluk isareti (Bernoulli lemniskati): ADVENTURE = sonsuz kosu.
    private static Canvas DrawInfinity()
    {
        var points = new List<Vector2>();
        for (int i = 0; i <= 96; i++)
        {
            float t = i / 96f * Mathf.PI * 2f;
            float s = Mathf.Sin(t);
            float k = 1f + s * s;
            points.Add(new Vector2(64f + 50f * Mathf.Cos(t) / k, 64f + 50f * s * Mathf.Cos(t) / k * 1.15f));
        }
        Vector2[] curve = points.ToArray();
        Func<Vector2, float> shape = p => Polyline(p, curve) - 10f;
        var c = Icon(shape, p => Vertical(p, Hex("#FFC14D"), Hex("#FF5E3A"), 96f, 30f));
        c.Fill(p => Polyline(p, curve) - 3f, p => new Color(1f, 1f, 1f, p.y > 64f ? 0.35f : 0.12f));
        return c;
    }

    // Gitar: capraz duran govde + sap + kafa.
    private static Canvas DrawGuitar()
    {
        Func<Vector2, float> body = p => SmoothMin(Circle(p, new Vector2(46f, 46f), 29f), Circle(p, new Vector2(70f, 70f), 20f), 10f);
        Func<Vector2, float> neck = p => Capsule(p, new Vector2(70f, 70f), new Vector2(104f, 104f), 6.5f);
        Func<Vector2, float> head = p => Capsule(p, new Vector2(101f, 101f), new Vector2(113f, 113f), 10f);
        Func<Vector2, float> all = p => Mathf.Min(body(p), Mathf.Min(neck(p), head(p)));

        var c = new Canvas(128, 128);
        c.Fill(p => all(p) - 6f, _ => Ink);
        c.Fill(head, _ => Hex("#5B321C"));
        c.Fill(neck, _ => Hex("#8A552E"));
        c.Fill(body, p => Radial(p, new Vector2(52f, 52f), 34f, Hex("#FFB35C"), Hex("#D8451F")));
        c.Fill(p => Circle(p, new Vector2(56f, 56f), 9f), _ => Hex("#3A1C10"));
        c.Fill(p => Capsule(p, new Vector2(30f, 38f), new Vector2(38f, 30f), 4f), _ => Hex("#3A1C10"));
        for (int i = -1; i <= 1; i++)
        {
            Vector2 offset = new Vector2(i * 2.4f, -i * 2.4f);
            c.Fill(p => Capsule(p, new Vector2(34f, 34f) + offset, new Vector2(108f, 108f) + offset, 0.8f), _ => new Color(1f, 0.96f, 0.86f, 0.9f));
        }
        c.Fill(p => Mathf.Max(body(p) + 6f, -(p.y - 52f) - (p.x - 30f) * 0.2f), _ => new Color(1f, 1f, 1f, 0.22f));
        return c;
    }

    // Alisveris cantasi: asagi dogru genisleyen govde, iki ince sap, ortada pena rozeti.
    // (Kilit ikonuna benzemesin diye sap halka degil, iki ayri kulp.)
    private static Canvas DrawBag()
    {
        Vector2[] body = { new Vector2(26f, 14f), new Vector2(102f, 14f), new Vector2(94f, 82f), new Vector2(34f, 82f) };
        Func<Vector2, float> bagBody = p => Polygon(p, body) - 4f;
        Func<Vector2, float> handles = p => Mathf.Max(Mathf.Min(Ring(p, new Vector2(50f, 84f), 12f, 4f), Ring(p, new Vector2(78f, 84f), 12f, 4f)), 82f - p.y);
        Func<Vector2, float> shape = p => Mathf.Min(bagBody(p), handles(p));
        var c = new Canvas(128, 128);
        c.Fill(p => shape(p) - 6f, _ => Ink);
        c.Fill(handles, _ => Hex("#FFD45C"));
        c.Fill(bagBody, p => Vertical(p, Hex("#FF82B4"), Hex("#E0367A"), 82f, 14f));
        // ust kenar katlamasi
        c.Fill(p => Mathf.Max(bagBody(p), -(p.y - 70f)), _ => Hex("#C92467"));
        Vector2[] pick = { new Vector2(64f, 22f), new Vector2(84f, 52f), new Vector2(78f, 62f), new Vector2(50f, 62f), new Vector2(44f, 52f) };
        c.Fill(p => Polygon(p, pick) - 5f, _ => Ink);
        c.Fill(p => Polygon(p, pick) + 1f, p => Vertical(p, Hex("#FFF1A6"), Hex("#FFB625"), 62f, 22f));
        Gloss(c, bagBody, 52f, 0.25f);
        return c;
    }

    private static Canvas DrawLock()
    {
        Func<Vector2, float> shackle = p => Mathf.Max(Ring(p, new Vector2(64f, 82f), 22f, 7.5f), 74f - p.y);
        Func<Vector2, float> legs = p => Mathf.Min(RoundRect(p, new Vector2(42f, 74f), new Vector2(7.5f, 10f), 2f), RoundRect(p, new Vector2(86f, 74f), new Vector2(7.5f, 10f), 2f));
        Func<Vector2, float> lockBody = p => RoundRect(p, new Vector2(64f, 46f), new Vector2(38f, 30f), 10f);
        Func<Vector2, float> shape = p => Mathf.Min(lockBody(p), Mathf.Min(shackle(p), legs(p)));
        var c = new Canvas(128, 128);
        c.Fill(p => shape(p) - 6f, _ => Ink);
        c.Fill(p => Mathf.Min(shackle(p), legs(p)), _ => Hex("#C4D9D6"));
        c.Fill(lockBody, p => Vertical(p, Hex("#FFD969"), Hex("#E89A26"), 76f, 16f));
        c.Fill(p => Mathf.Min(Circle(p, new Vector2(64f, 52f), 7.5f), RoundRect(p, new Vector2(64f, 40f), new Vector2(3.5f, 10f), 2f)), _ => Ink);
        Gloss(c, lockBody, 58f, 0.3f);
        return c;
    }

    private static Canvas DrawGear()
    {
        Vector2 center = new Vector2(64f, 64f);
        Func<Vector2, float> shape = p =>
        {
            Vector2 d = p - center;
            float angle = Mathf.Atan2(d.y, d.x);
            float teeth = Mathf.Clamp(Mathf.Cos(angle * 8f) * 2.6f, -1f, 1f);
            float radius = 43f + 8f * teeth;
            return Mathf.Max(d.magnitude - radius, -(d.magnitude - 15f));
        };
        var c = Icon(shape, p => Vertical(p, Hex("#E9FEFB"), Hex("#9CCAC4"), 112f, 16f));
        c.Fill(p => Mathf.Max(Mathf.Abs(Circle(p, center, 26f)) - 3f, 0f), _ => new Color(0.45f, 0.5f, 0.68f, 0.6f));
        return c;
    }

    private static Canvas DrawFriends()
    {
        Func<Vector2, float> backHead = p => Circle(p, new Vector2(84f, 84f), 15f);
        Func<Vector2, float> backBody = p => Mathf.Max(RoundRect(p, new Vector2(84f, 48f), new Vector2(24f, 26f), 20f), p.y - 64f);
        Func<Vector2, float> frontHead = p => Circle(p, new Vector2(50f, 78f), 18f);
        Func<Vector2, float> frontBody = p => Mathf.Max(RoundRect(p, new Vector2(50f, 38f), new Vector2(30f, 28f), 24f), p.y - 56f);
        Func<Vector2, float> badge = p => Circle(p, new Vector2(100f, 30f), 18f);
        var c = new Canvas(128, 128);
        c.Fill(p => Mathf.Min(backHead(p), backBody(p)) - 6f, _ => Ink);
        c.Fill(backBody, _ => Hex("#DD8069"));
        c.Fill(backHead, _ => Hex("#FCAD9A"));
        c.Fill(p => Mathf.Min(frontHead(p), frontBody(p)) - 6f, _ => Ink);
        c.Fill(frontBody, p => Vertical(p, Hex("#6BF7E4"), Hex("#33D3BE"), 56f, 12f));
        c.Fill(frontHead, p => Vertical(p, Hex("#95F9EC"), Hex("#44DFCB"), 96f, 60f));
        c.Fill(p => badge(p) - 5f, _ => Ink);
        c.Fill(badge, p => Vertical(p, Hex("#A2EC5E"), Hex("#45B52E"), 48f, 12f));
        c.Fill(p => Mathf.Min(RoundRect(p, new Vector2(100f, 30f), new Vector2(10f, 3.2f), 2f), RoundRect(p, new Vector2(100f, 30f), new Vector2(3.2f, 10f), 2f)), _ => Color.white);
        return c;
    }

    private static Canvas DrawStar(bool filled)
    {
        Vector2[] star = Star(new Vector2(64f, 62f), 58f, 26f);
        Func<Vector2, float> shape = p => Polygon(p, star) - 3f;
        if (!filled) return Icon(shape, _ => Hex("#552D23"));
        var c = Icon(shape, p => Vertical(p, Hex("#FFE680"), Hex("#F39A1E"), 116f, 12f));
        Vector2[] inner = Star(new Vector2(64f, 66f), 30f, 13f);
        c.Fill(p => Polygon(p, inner), _ => new Color(1f, 1f, 1f, 0.28f));
        return c;
    }

    private static Canvas DrawPlay()
    {
        Vector2[] tri = { new Vector2(46f, 30f), new Vector2(46f, 98f), new Vector2(100f, 64f) };
        Func<Vector2, float> shape = p => Polygon(p, tri) - 7f;
        return Icon(shape, p => Vertical(p, Color.white, Hex("#FEE8E3"), 110f, 20f));
    }

    // Sekizlik nota: egik oval bas + sap + kivrik bayrak. Para birimi (NOTES) de altin notadir.
    // sour = bozuk nota: koyu govde, ustunde pembe catlak (dokunulmaz).
    private static Canvas DrawNote(Color top, Color bottom, bool sour)
    {
        Vector2 head = new Vector2(48f, 34f);
        float tilt = -22f * Mathf.Deg2Rad;
        Func<Vector2, float> headShape = p =>
        {
            Vector2 d = p - head;
            float x = d.x * Mathf.Cos(tilt) + d.y * Mathf.Sin(tilt);
            float y = -d.x * Mathf.Sin(tilt) + d.y * Mathf.Cos(tilt);
            return (new Vector2(x / 25f, y / 17f).magnitude - 1f) * 17f;
        };
        Vector2[] flag = { new Vector2(68f, 112f), new Vector2(84f, 100f), new Vector2(96f, 86f), new Vector2(94f, 66f) };
        Func<Vector2, float> shape = p => Mathf.Min(headShape(p),
            Mathf.Min(Capsule(p, new Vector2(68f, 40f), new Vector2(68f, 112f), 5.5f), Polyline(p, flag) - 6f));
        var c = Icon(shape, p => Vertical(p, top, bottom, 116f, 16f));
        if (sour)
        {
            Vector2[] crack = { new Vector2(36f, 44f), new Vector2(46f, 32f), new Vector2(52f, 40f), new Vector2(62f, 26f) };
            c.Fill(p => Polyline(p, crack) - 3f, _ => Hex("#FFE07A"));
        }
        else c.Fill(p => Circle(p, new Vector2(40f, 42f), 7f), _ => new Color(1f, 1f, 1f, 0.55f));
        return c;
    }

    private static Canvas DrawCheck()
    {
        Vector2[] path = { new Vector2(30f, 66f), new Vector2(54f, 40f), new Vector2(100f, 92f) };
        Func<Vector2, float> shape = p => Polyline(p, path) - 11f;
        return Icon(shape, p => Vertical(p, Hex("#B7F27A"), Hex("#4DBE33"), 104f, 28f));
    }

    private static Canvas DrawCrown()
    {
        Vector2[] crown = { new Vector2(20f, 30f), new Vector2(108f, 30f), new Vector2(112f, 92f), new Vector2(86f, 66f), new Vector2(64f, 104f), new Vector2(42f, 66f), new Vector2(16f, 92f) };
        Func<Vector2, float> shape = p => Mathf.Min(Polygon(p, crown) - 2f,
            Mathf.Min(Circle(p, new Vector2(64f, 106f), 7f), Mathf.Min(Circle(p, new Vector2(15f, 94f), 7f), Circle(p, new Vector2(113f, 94f), 7f))));
        var c = Icon(shape, p => Vertical(p, Hex("#FFE27A"), Hex("#EE9420"), 110f, 26f));
        c.Fill(p => RoundRect(p, new Vector2(64f, 38f), new Vector2(40f, 4f), 2f), _ => new Color(0.6f, 0.3f, 0f, 0.35f));
        c.Fill(p => Circle(p, new Vector2(64f, 56f), 7f), _ => Hex("#FF5E7E"));
        return c;
    }

    private static Canvas DrawClose()
    {
        Func<Vector2, float> shape = p => Mathf.Min(Capsule(p, new Vector2(36f, 36f), new Vector2(92f, 92f), 11f), Capsule(p, new Vector2(36f, 92f), new Vector2(92f, 36f), 11f));
        return Icon(shape, _ => Color.white);
    }

    private static Canvas DrawPause()
    {
        Func<Vector2, float> shape = p => Mathf.Min(RoundRect(p, new Vector2(46f, 64f), new Vector2(12f, 34f), 6f), RoundRect(p, new Vector2(82f, 64f), new Vector2(12f, 34f), 6f));
        return Icon(shape, _ => Color.white);
    }

    private static Canvas DrawHeart()
    {
        Vector2[] tip = { new Vector2(22f, 76f), new Vector2(106f, 76f), new Vector2(64f, 22f) };
        Func<Vector2, float> shape = p => SmoothMin(SmoothMin(Circle(p, new Vector2(44f, 82f), 25f), Circle(p, new Vector2(84f, 82f), 25f), 4f), Polygon(p, tip) - 4f, 8f);
        var c = Icon(shape, p => Vertical(p, Hex("#FF7E98"), Hex("#E0284F"), 104f, 26f));
        c.Fill(p => Circle(p, new Vector2(42f, 90f), 9f), _ => new Color(1f, 1f, 1f, 0.45f));
        return c;
    }

    // ------------------------------------------------------------ BOLUM PENASI (160x176)

    // Gitar penasi: yuvarlatilmis ucgen, uc asagida. Kontur > dudak > degrade yuz > parlama.
    private static Canvas DrawPick(Style style)
    {
        var c = new Canvas(160, 176);
        Vector2[] tri = { new Vector2(38f, 134f), new Vector2(122f, 134f), new Vector2(80f, 58f) };
        Func<Vector2, float> pick = p => Polygon(p, tri) - 30f;
        Func<Vector2, float> moved = p => pick(p + new Vector2(0f, 9f));
        c.Fill(p => Mathf.Min(pick(p), moved(p)) - 6f, _ => Ink);
        c.Fill(moved, _ => style.Lip);
        c.Fill(pick, p => Vertical(p, style.Top, style.Bottom, 160f, 40f));
        c.Fill(p => Mathf.Max(Mathf.Abs(pick(p) + 4f) - 1.5f, -(p.y - 120f)), _ => new Color(1f, 1f, 1f, 0.3f));
        c.Fill(p => RoundRect(p, new Vector2(80f, 146f), new Vector2(42f, 10f), 10f), _ => new Color(1f, 1f, 1f, 0.3f));
        return c;
    }

    // ------------------------------------------------------------ KUYRUKLU PIYANO (340x512, yukaridan)

    // Klavye altta, bas tarafi (sol) duz, tiz tarafi (sag) kivrilarak kuyruga daralir.
    private static readonly Vector2[] PianoCase =
    {
        new Vector2(24f, 66f), new Vector2(316f, 66f), new Vector2(316f, 170f), new Vector2(299f, 213f),
        new Vector2(270f, 256f), new Vector2(248f, 298f), new Vector2(236f, 349f), new Vector2(223f, 400f),
        new Vector2(200f, 447f), new Vector2(166f, 478f), new Vector2(119f, 492f), new Vector2(71f, 485f),
        new Vector2(39f, 460f), new Vector2(24f, 425f)
    };

    private static float CaseShape(Vector2 p) => Polygon(p, PianoCase) - 6f;

    // Govde: siyah cilali kasa, altin kenar ve onde klavye.
    private static Canvas DrawPianoBody()
    {
        var c = new Canvas(340, 512);
        Func<Vector2, float> keybed = p => RoundRect(p, new Vector2(170f, 46f), new Vector2(158f, 32f), 6f);
        c.Fill(p => Mathf.Min(CaseShape(p), keybed(p)) - 5f, _ => Ink);
        c.Fill(keybed, _ => Hex("#160E0C"));
        float keyWidth = 280f / 22f;
        bool[] hasBlack = { true, true, false, true, true, true, false };
        c.Fill(p => RoundRect(p, new Vector2(170f, 44f), new Vector2(140f, 22f), 2f), p =>
        {
            float local = Mathf.Repeat(p.x - 30f, keyWidth);
            return local < 1.2f ? Hex("#8E877C") : Hex("#FBF6EA");
        });
        c.Fill(p =>
        {
            float kx = p.x - 30f;
            float nearest = Mathf.Round(kx / keyWidth);
            int left = Mathf.RoundToInt(nearest) - 1;
            if (left < 0 || nearest >= 22f || !hasBlack[left % 7]) return 1f;
            return Mathf.Max(Mathf.Abs(kx - nearest * keyWidth) - keyWidth * 0.28f, Mathf.Abs(p.y - 54f) - 12f);
        }, _ => Hex("#1A1311"));
        c.Fill(CaseShape, p => Vertical(p, Hex("#332825"), Hex("#100B09"), 490f, 66f));
        c.Fill(p => Mathf.Abs(CaseShape(p) + 7f) - 2f, _ => Gold);
        return c;
    }

    // Ic: ahsap tabla, altin dokum cerceve ve kirisler, kuyruga uzanan teller, onde tokmak sirasi.
    private static Canvas DrawPianoInterior()
    {
        var c = new Canvas(340, 512);
        Func<Vector2, float> inside = p => CaseShape(p) + 12f;
        c.Fill(inside, p =>
        {
            float grain = 0.5f + 0.5f * Mathf.Sin((p.x * 0.8f + p.y * 0.35f) * 0.45f + Mathf.Sin(p.y * 0.05f) * 2f);
            return Color.Lerp(Hex("#8A5424"), Hex("#C98A44"), 0.35f + 0.4f * grain);
        });
        Func<Vector2, float> plate = p => Mathf.Max(Mathf.Abs(inside(p) + 9f) - 8f, inside(p));
        Color goldTop = Hex("#FFE08A"), goldBottom = Hex("#C08A2A");
        c.Fill(plate, p => Vertical(p, goldTop, goldBottom, 480f, 70f));
        c.Fill(p => Mathf.Max(Capsule(p, new Vector2(60f, 96f), new Vector2(92f, 440f), 7f), inside(p)), p => Vertical(p, goldTop, goldBottom, 480f, 70f));
        c.Fill(p => Mathf.Max(Capsule(p, new Vector2(150f, 96f), new Vector2(170f, 450f), 7f), inside(p)), p => Vertical(p, goldTop, goldBottom, 480f, 70f));
        c.Fill(p => Mathf.Max(Capsule(p, new Vector2(240f, 96f), new Vector2(215f, 360f), 7f), inside(p)), p => Vertical(p, goldTop, goldBottom, 480f, 70f));
        foreach (Vector2 hole in new[] { new Vector2(110f, 300f), new Vector2(200f, 240f), new Vector2(175f, 380f) })
        {
            c.Fill(p => Circle(p, hole, 15f), _ => Hex("#B07A26"));
            c.Fill(p => Circle(p, hole, 10f), _ => Hex("#4A2A10"));
        }
        // Teller: bas tarafi bakir, tizler celik. Her biri kasanin icinde kalir.
        c.Fill(p =>
        {
            if (p.x < 44f || p.x > 300f || p.y < 92f) return 1f;
            float d = Mathf.Abs(Mathf.Repeat(p.x - 44f, 6f) - 3f) - 0.7f;
            return Mathf.Max(d, inside(p) + 6f);
        }, p => p.x < 120f ? Hex("#E9A766") : Hex("#F4EEDF"));
        // Tokmak sirasi (keceler).
        c.Fill(p => RoundRect(p, new Vector2(170f, 90f), new Vector2(132f, 9f), 4f), _ => Hex("#3A2416"));
        c.Fill(p =>
        {
            if (Mathf.Abs(p.x - 170f) > 128f) return 1f;
            float d = Mathf.Abs(Mathf.Repeat(p.x - 44f, 8f) - 4f) - 2.6f;
            return Mathf.Max(d, Mathf.Abs(p.y - 91f) - 6f);
        }, _ => Hex("#F1E2C2"));
        return c;
    }

    // Kapak: parlak siyah, capraz bir isik yansimasi ve ince altin kenar. Sol kenarindan menteseli.
    private static Canvas DrawPianoLid()
    {
        var c = new Canvas(340, 512);
        c.Fill(p => CaseShape(p) - 1f, p => Vertical(p, Hex("#3B3446"), Hex("#160F0D"), 490f, 66f));
        c.Fill(p => Mathf.Max(Mathf.Abs(p.x * 0.7f + p.y * 0.7f - 300f) - 26f, CaseShape(p) + 4f), _ => new Color(1f, 1f, 1f, 0.12f));
        c.Fill(p => Mathf.Max(Mathf.Abs(p.x * 0.7f + p.y * 0.7f - 360f) - 6f, CaseShape(p) + 4f), _ => new Color(1f, 1f, 1f, 0.1f));
        c.Fill(p => Mathf.Abs(CaseShape(p) + 3f) - 1.5f, _ => new Color(Gold.r, Gold.g, Gold.b, 0.85f));
        return c;
    }

    // Oyundaki engel (piyano bolumu): tele inen tokmak. Krem kece bas, altinda kirmizi alt kece,
    // ortasinda ahsap gobek ve yukari uzanan sap. 240x130 (sablon 227x200, dikeyde gerilir).
    private static Canvas DrawHammer()
    {
        var c = new Canvas(240, 130);
        Func<Vector2, float> head = p => RoundRect(p, new Vector2(120f, 62f), new Vector2(104f, 40f), 34f);
        Func<Vector2, float> shank = p => Capsule(p, new Vector2(120f, 86f), new Vector2(120f, 126f), 9f);
        c.Fill(p => Mathf.Min(head(p), shank(p)) - 5f, _ => Ink);
        c.Fill(shank, p => Vertical(p, Hex("#C98A44"), Hex("#8A5424"), 126f, 86f));
        c.Fill(head, _ => Hex("#9A1E2E"));
        c.Fill(p => RoundRect(p, new Vector2(120f, 64f), new Vector2(96f, 32f), 28f), p => Vertical(p, Hex("#FFF6E2"), Hex("#D9C29A"), 96f, 32f));
        c.Fill(p => RoundRect(p, new Vector2(120f, 64f), new Vector2(82f, 9f), 8f), p => Vertical(p, Hex("#C98A44"), Hex("#7A4A1E"), 73f, 55f));
        c.Fill(p => Mathf.Min(Circle(p, new Vector2(52f, 64f), 4f), Circle(p, new Vector2(188f, 64f), 4f)), _ => Gold);
        c.Fill(p => RoundRect(p, new Vector2(108f, 86f), new Vector2(60f, 4f), 4f), _ => new Color(1f, 1f, 1f, 0.45f));
        return c;
    }

    // ------------------------------------------------------------ SDF YARDIMCILARI

    private static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

    private static float Ring(Vector2 p, Vector2 c, float r, float halfWidth) => Mathf.Abs(Circle(p, c, r)) - halfWidth;

    private static float RoundRect(Vector2 p, Vector2 c, Vector2 half, float r)
    {
        r = Mathf.Min(r, Mathf.Min(half.x, half.y));
        Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(r, r);
        Vector2 outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
        return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
    }

    private static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude - r;
    }

    private static float Polyline(Vector2 p, Vector2[] points)
    {
        float best = float.MaxValue;
        for (int i = 0; i < points.Length - 1; i++)
            best = Mathf.Min(best, Capsule(p, points[i], points[i + 1], 0f));
        return best;
    }

    // Kapali cokgenin isaretli mesafesi (icerde negatif).
    private static float Polygon(Vector2 p, Vector2[] v)
    {
        float d = Vector2.Dot(p - v[0], p - v[0]);
        float s = 1f;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
        {
            Vector2 e = v[j] - v[i];
            Vector2 w = p - v[i];
            Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
            d = Mathf.Min(d, Vector2.Dot(b, b));
            bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
            if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
        }
        return s * Mathf.Sqrt(d);
    }

    private static float SmoothMin(float a, float b, float k)
    {
        float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
        return Mathf.Lerp(b, a, h) - k * h * (1f - h);
    }

    private static Vector2[] Star(Vector2 center, float outer, float inner)
    {
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float radius = i % 2 == 0 ? outer : inner;
            points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        return points;
    }

    private static Vector2[] Mirror(Vector2[] points, float width)
    {
        var result = new Vector2[points.Length];
        for (int i = 0; i < points.Length; i++) result[i] = new Vector2(width - points[i].x, points[i].y);
        return result;
    }

    private static Color Vertical(Vector2 p, Color top, Color bottom, float topY, float bottomY)
    {
        return Color.Lerp(bottom, top, Mathf.InverseLerp(bottomY, topY, p.y));
    }

    private static Color Radial(Vector2 p, Vector2 center, float radius, Color inner, Color outer)
    {
        return Color.Lerp(inner, outer, Mathf.Clamp01((p - center).magnitude / radius));
    }

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    // Basit RGBA tuval: Fill(sekil, renk) seklin icini (kenari yumusak) ustune boyar.
    private class Canvas
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color[] Pixels;

        public Canvas(int width, int height)
        {
            Width = width;
            Height = height;
            Pixels = new Color[width * height];
        }

        public void Fill(Func<Vector2, float> shape, Func<Vector2, Color> color)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float coverage = Mathf.Clamp01(0.5f - shape(p));
                    if (coverage <= 0f) continue;
                    Color src = color(p);
                    src.a *= coverage;
                    int index = y * Width + x;
                    Pixels[index] = Over(src, Pixels[index]);
                }
            }
        }

        private static Color Over(Color src, Color dst)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0f) return Color.clear;
            Color result = (src * src.a + dst * dst.a * (1f - src.a)) / a;
            result.a = a;
            return result;
        }
    }

    private static Sprite Save(string name, Canvas canvas, Vector4 border)
    {
        string path = Folder + "/" + name + ".png";
        var texture = new Texture2D(canvas.Width, canvas.Height, TextureFormat.RGBA32, false);
        texture.SetPixels(canvas.Pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 512;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
