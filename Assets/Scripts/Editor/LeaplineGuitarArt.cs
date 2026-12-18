using System.IO;
using UnityEditor;
using UnityEngine;

// Gitar temasinin butun gorselleri kodla uretilir (PNG): tel dokulari, kopuk tel ucu, ust golge,
// ve her gitar icin sap dokusu (tahta + perdeler + isaret noktalari), govde ve magaza onizlemesi.
// Sekil kenarlari isaretli mesafe (SDF) ile yumusatilir. Tools > LEAPLINE > Build All Scenes cagirir.
public static class LeaplineGuitarArt
{
    public const string Folder = "Assets/Art/Guitar";
    public const string LibraryPath = "Assets/Resources/GuitarLibrary.asset";
    private const string WoundPath = Folder + "/UI_String_Wound.png";
    private const string PlainPath = Folder + "/UI_String_Plain.png";
    private const string BrokenEndPath = Folder + "/UI_String_BrokenEnd.png";
    private const string ShadePath = Folder + "/UI_Shade_Top.png";
    private const string PianoNeckPath = Folder + "/UI_Piano_Interior.png";
    private const string PianoKeysPath = Folder + "/UI_Piano_Keys.png";

    // Ekrandaki olculer (px, 1080 genislik)
    public const float NeckWidth = 1080f; // ekranin tamami gitar sapi
    public const float NeckPeriod = 1600f;   // sap dokusunun bir tekrari = 4 perde araligi
    public const float BodyHeight = 640f;
    private const float FretSpacing = NeckPeriod / 4f;

    private const int NeckTexWidth = 256;
    private const int NeckTexHeight = 1024;
    private const int BodyTexWidth = 540;    // 2x buyutulup 1080 x 640 gosterilir
    private const int BodyTexHeight = 320;
    private const int PreviewWidth = 256;
    private const int PreviewHeight = 128;
    private const int BrokenSize = 128;

    public static Texture2D WoundTexture { get; private set; }
    public static Texture2D PlainTexture { get; private set; }
    public static Sprite BrokenEndSprite { get; private set; }
    public static Sprite ShadeSprite { get; private set; }
    // 50. bolum: piyanonun ici (sap yerine kayar) ve alttaki klavye (govde yerine).
    public static Texture2D PianoNeckTexture { get; private set; }
    public static Sprite PianoKeysSprite { get; private set; }
    // Kopuk tel ucu sprite'inda kivrimin bittigi nokta (0..1, sol alt koseye gore). Kizgin uc buraya konur.
    public static Vector2 BrokenTip { get; private set; }

    private class Spec
    {
        public string Name;
        public int Price;
        public GuitarBody Body;
        public Color WoodDark, WoodLight;
        public Color Fret;
        public Color Binding;
        public Color[] Inlays;      // isaret renkleri (tek nokta, cift noktanin solu, sagi)
        public bool BlockInlays;
        public Color BodyCenter, BodyEdge;
        public Color BodyBinding;   // akustik kenar seridi
        public Color RosetteA, RosetteB;
        public Color PickupTrim;
        public Color Wound, Plain;
    }

    // Magazadaki 6 gitar. Hepsi biraz koyu tutuldu: ustteki yazi ve pistteki her sey okunur kalsin.
    private static Spec[] Specs()
    {
        Color pearl = Hex("#B9B1A0");
        Color nickelFret = Hex("#C3C8D2");
        Color rosewoodDark = Hex("#4A2A16"), rosewoodLight = Hex("#7A4724");

        Color bronzeWound = Hex("#D9A66C"), bronzePlain = Hex("#ECE6DA");
        Color nickelWound = Hex("#B4BBC9"), nickelPlain = Hex("#E2E7EF");
        return new[]
        {
            new Spec
            {
                // Varsayilan gitar: acik akcaagac (bej) sap, koyu ve kalin teller. Goz yormaz, teller hemen secilir.
                Name = "MAPLE", Price = 0, Body = GuitarBody.Electric,
                WoodDark = Hex("#D8C19A"), WoodLight = Hex("#E9DABD"), Fret = Hex("#9A9188"), Binding = Hex("#7A5A3C"),
                Inlays = new[] { Hex("#6B5642") }, // koyu kahve nokta: toplanacak bir seye benzemesin
                BodyCenter = Hex("#E7C996"), BodyEdge = Hex("#9A6A3E"),
                PickupTrim = Hex("#5A4030"),
                Wound = Hex("#5B4532"), Plain = Hex("#3F3A36")
            },
            new Spec
            {
                Name = "CAMPFIRE", Price = 60, Body = GuitarBody.Acoustic,
                WoodDark = rosewoodDark, WoodLight = rosewoodLight, Fret = nickelFret, Binding = Hex("#D9CBA8"),
                Inlays = new[] { pearl },
                BodyCenter = Hex("#B98E58"), BodyEdge = Hex("#7A5530"), BodyBinding = Hex("#E3D5B3"),
                RosetteA = Hex("#2A1A10"), RosetteB = Hex("#D9CBA8"),
                Wound = bronzeWound, Plain = bronzePlain
            },
            new Spec
            {
                Name = "SUNBURST", Price = 120, Body = GuitarBody.Acoustic,
                WoodDark = rosewoodDark, WoodLight = rosewoodLight, Fret = nickelFret, Binding = Hex("#E3D5B3"),
                Inlays = new[] { pearl },
                BodyCenter = Hex("#D9963A"), BodyEdge = Hex("#1E0C07"), BodyBinding = Hex("#E8DCC0"),
                RosetteA = Hex("#140A06"), RosetteB = Hex("#E8DCC0"),
                Wound = bronzeWound, Plain = bronzePlain
            },
            new Spec
            {
                Name = "CHERRY", Price = 200, Body = GuitarBody.Electric,
                WoodDark = rosewoodDark, WoodLight = rosewoodLight, Fret = nickelFret, Binding = Hex("#E3D5B3"),
                Inlays = new[] { Hex("#8C8475") }, BlockInlays = true, // koyu sedef: yazilarin altinda parlamasin
                BodyCenter = Hex("#901D30"), BodyEdge = Hex("#3A0711"),
                PickupTrim = Hex("#C9CED8"),
                Wound = nickelWound, Plain = nickelPlain
            },
            new Spec
            {
                Name = "ARCTIC", Price = 300, Body = GuitarBody.Electric,
                // Kavrulmus akcaagac + orta tonda buz mavisi: acik renk ama beyaz teller yine secilir.
                WoodDark = Hex("#4E3820"), WoodLight = Hex("#5E4529"), Fret = Hex("#D4D8DF"), Binding = Hex("#2A2620"),
                Inlays = new[] { Hex("#1E160D") },
                BodyCenter = Hex("#6F8499"), BodyEdge = Hex("#26313F"),
                PickupTrim = Hex("#30343C"),
                Wound = nickelWound, Plain = nickelPlain
            },
            new Spec
            {
                // Eski neon AURORA yerine: sade bej-kahve, yumusak tonlar.
                Name = "LATTE", Price = 450, Body = GuitarBody.Electric,
                WoodDark = Hex("#4A3020"), WoodLight = Hex("#634232"), Fret = Hex("#D9C29A"), Binding = Hex("#E6D2AE"),
                Inlays = new[] { Hex("#CDB58C") },
                BodyCenter = Hex("#C9A77C"), BodyEdge = Hex("#5A3A24"),
                PickupTrim = Hex("#8A6644"),
                Wound = Hex("#D8B47A"), Plain = Hex("#EFE6D6")
            },
            new Spec
            {
                // Sezon gitari: sadece SOHRET YOLU'nun 50. Superstar basamagindan kazanilir (fiyat -1 = notayla satilmaz).
                Name = "SUPERSTAR", Price = -1, Body = GuitarBody.Electric,
                WoodDark = Hex("#24123D"), WoodLight = Hex("#341C57"), Fret = Hex("#F2C14E"), Binding = Hex("#F2C14E"),
                Inlays = new[] { Hex("#F7D87A") },
                BodyCenter = Hex("#8A4BE0"), BodyEdge = Hex("#2A0F52"),
                PickupTrim = Hex("#F2C14E"),
                Wound = Hex("#F2C14E"), Plain = Hex("#F5ECFF")
            },
        };
    }

    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        WriteString(WoundPath, true);
        WriteString(PlainPath, false);
        WriteBrokenEnd(BrokenEndPath);
        WriteShade(ShadePath);
        AssetDatabase.Refresh();

        WoundTexture = ConfigureTexture(WoundPath, false, 64, true, true);
        PlainTexture = ConfigureTexture(PlainPath, false, 64, true, true);
        BrokenEndSprite = ConfigureSprite(BrokenEndPath, 128);
        ShadeSprite = ConfigureSprite(ShadePath, 256);

        WritePianoNeck(PianoNeckPath);
        WritePianoKeys(PianoKeysPath);
        AssetDatabase.Refresh();
        PianoNeckTexture = ConfigureTexture(PianoNeckPath, true, 1024, true, false);
        PianoKeysSprite = ConfigureSprite(PianoKeysPath, 1024);

        BuildLibrary();
    }

    private static void BuildLibrary()
    {
        Spec[] specs = Specs();
        var designs = new GuitarDesign[specs.Length];
        for (int i = 0; i < specs.Length; i++)
        {
            Spec spec = specs[i];
            string id = char.ToUpperInvariant(spec.Name[0]) + spec.Name.Substring(1).ToLowerInvariant();
            string neckPath = $"{Folder}/UI_Neck_{id}.png";
            string bodyPath = $"{Folder}/UI_Body_{id}.png";
            string previewPath = $"{Folder}/UI_Guitar_{id}.png";
            WriteNeck(neckPath, spec, i);
            WriteBody(bodyPath, spec);
            WritePreview(previewPath, spec);
            AssetDatabase.Refresh();

            designs[i] = new GuitarDesign
            {
                name = spec.Name,
                price = spec.Price,
                body = spec.Body,
                neckTexture = ConfigureTexture(neckPath, true, 1024, true, false),
                bodySprite = ConfigureSprite(bodyPath, 1024),
                previewSprite = ConfigureSprite(previewPath, 256),
                woundString = spec.Wound,
                plainString = spec.Plain
            };
        }

        Directory.CreateDirectory("Assets/Resources");
        var library = AssetDatabase.LoadAssetAtPath<GuitarLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<GuitarLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }
        library.guitars = designs;
        library.neckPeriod = NeckPeriod;
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------ SAP (tahta + perdeler + isaretler)

    private static void WriteNeck(string path, Spec spec, int seed)
    {
        var texture = new Texture2D(NeckTexWidth, NeckTexHeight, TextureFormat.RGBA32, false);
        var pixels = new Color[NeckTexWidth * NeckTexHeight];
        float texelX = NeckWidth / NeckTexWidth;
        float texelY = NeckPeriod / NeckTexHeight;
        float half = NeckWidth * 0.5f;
        float fretHalf = 4.5f; // ince perde: gozu yormasin
        const float bindingWidth = 10f;

        for (int j = 0; j < NeckTexHeight; j++)
        {
            float v = (j + 0.5f) / NeckTexHeight;
            float theta = v * Mathf.PI * 2f;
            float cos = Mathf.Cos(theta), sin = Mathf.Sin(theta);
            float y = v * NeckPeriod;

            for (int i = 0; i < NeckTexWidth; i++)
            {
                float u = (i + 0.5f) / NeckTexWidth;
                float x = (u - 0.5f) * NeckWidth;

                // Tahta: sap boyunca uzanan, kivrilan damarlar (dikeyde dikissiz tekrar eder).
                float warp = (Mathf.PerlinNoise(3.1f + seed + cos * 1.3f, 7.7f + sin * 1.3f) - 0.5f) * 6f;
                float grain = 0.5f * Mathf.PerlinNoise(u * 38f + warp, 1.3f + cos * 0.8f)
                              + 0.5f * Mathf.PerlinNoise(u * 38f + warp + 17.3f, 4.1f + sin * 0.8f);
                float fiber = 0.5f * Mathf.PerlinNoise(u * 170f + warp * 2f, 9f + cos * 2.5f)
                              + 0.5f * Mathf.PerlinNoise(u * 170f + 5f, 2f + sin * 2.5f);
                float tone = SmoothStep(0.3f, 0.7f, grain) * 0.75f + fiber * 0.25f;
                Color color = Color.Lerp(spec.WoodDark, spec.WoodLight, tone);
                if (Hash(i, j, seed) > 0.986f) color *= 0.82f;
                float edge = Mathf.Abs(u - 0.5f) * 2f;
                color *= 1f - 0.3f * edge * edge; // sapin yuvarlakligi: kenarlar koyu

                // Isaret noktalari: 4 araliktan 2.'de tek, 4.'de cift.
                int space = Mathf.FloorToInt(y / FretSpacing);
                float spaceCenter = (space + 0.5f) * FretSpacing;
                if (space == 1 || space == 3) color = DrawInlay(color, spec, x, y, spaceCenter, space == 3);

                // Perde golgesi (perdenin altina duser) ve perde teli.
                float d = Mathf.Repeat(y, FretSpacing);
                float dy = d <= FretSpacing * 0.5f ? d : d - FretSpacing; // + perdenin ustu, - alti
                if (dy < -fretHalf && dy > -fretHalf - 22f)
                {
                    float shadow = 1f - (-fretHalf - dy) / 22f;
                    color *= 1f - 0.5f * shadow * shadow;
                }
                float fretCover = Mathf.Clamp01((fretHalf - Mathf.Abs(dy)) / texelY + 0.5f);
                if (fretCover > 0f)
                {
                    float t = Mathf.Clamp(dy / fretHalf, -1f, 1f);
                    // Mat metal: parlama hafif tutuldu, perdeler engelleri bastirmasin.
                    float light = 0.34f + 0.22f * (1f - t * t) + 0.22f * Mathf.Exp(-Mathf.Pow((t - 0.35f) / 0.25f, 2f));
                    Color metal = spec.Fret * light;
                    metal.a = 1f;
                    color = Color.Lerp(color, metal, fretCover);
                }

                // Kenar bandi (binding) ve icindeki ince koyu cizgi.
                float fromEdge = half - Mathf.Abs(x);
                if (fromEdge < bindingWidth + 2f)
                {
                    float bindingCover = Mathf.Clamp01((bindingWidth - fromEdge) / texelX + 0.5f);
                    Color binding = spec.Binding * (0.8f + 0.2f * (fromEdge / bindingWidth));
                    Color line = color * 0.45f;
                    color = Color.Lerp(line, binding, bindingCover);
                }

                color.a = 1f;
                pixels[j * NeckTexWidth + i] = color;
            }
        }
        texture.SetPixels(pixels);
        SavePng(texture, path);
    }

    private static Color DrawInlay(Color color, Spec spec, float x, float y, float centerY, bool twin)
    {
        if (spec.BlockInlays)
        {
            Vector2 halfSize = twin ? new Vector2(200f, 44f) : new Vector2(150f, 34f);
            float box = Box(new Vector2(x, y), new Vector2(0f, centerY), halfSize, 6f);
            return Pearl(color, spec.Inlays[0], box, x, y);
        }

        if (!twin)
        {
            float dot = Circle(new Vector2(x, y), new Vector2(0f, centerY), 30f);
            return Pearl(color, spec.Inlays[0], dot, x, y);
        }

        Color left = spec.Inlays[Mathf.Min(1, spec.Inlays.Length - 1)];
        Color right = spec.Inlays[Mathf.Min(2, spec.Inlays.Length - 1)];
        color = Pearl(color, left, Circle(new Vector2(x, y), new Vector2(-180f, centerY), 30f), x, y);
        return Pearl(color, right, Circle(new Vector2(x, y), new Vector2(180f, centerY), 30f), x, y);
    }

    // Sedef isaret: hafif parlayan, ici dalgali. Neon gitarlarda etrafinda yumusak bir hale var.
    // Mat sedef isaret: parlamaz, sadece hafif dalgalanan bir dolgu.
    private static Color Pearl(Color color, Color inlay, float distance, float x, float y)
    {
        float cover = Mathf.Clamp01(0.5f - distance / 2.5f);
        if (cover <= 0f) return color;
        float shimmer = Mathf.PerlinNoise(x * 0.06f + 40f, y * 0.06f);
        Color fill = Color.Lerp(inlay * 0.8f, Color.Lerp(inlay, Color.white, 0.35f), shimmer);
        fill.a = 1f;
        return Color.Lerp(color, fill, cover * 0.9f);
    }

    // ------------------------------------------------------------ GOVDE

    private static void WriteBody(string path, Spec spec)
    {
        var texture = new Texture2D(BodyTexWidth, BodyTexHeight, TextureFormat.RGBA32, false);
        var pixels = new Color[BodyTexWidth * BodyTexHeight];
        const float scale = 2f;
        bool acoustic = spec.Body == GuitarBody.Acoustic;
        var holeCenter = new Vector2(0f, 150f);

        for (int j = 0; j < BodyTexHeight; j++)
        {
            for (int i = 0; i < BodyTexWidth; i++)
            {
                var p = new Vector2((i + 0.5f) * scale - BodyTexWidth * scale * 0.5f, (j + 0.5f) * scale);
                float top = TopEdge(p.x, acoustic);
                float slope = (TopEdge(p.x + 1f, acoustic) - TopEdge(p.x - 1f, acoustic)) * 0.5f;
                float sd = (p.y - top) / Mathf.Sqrt(1f + slope * slope); // + disarida (ustte)

                // Govdenin sapa dusen golgesi
                float shadow = sd > 0f ? 0.55f * Mathf.Pow(1f - Mathf.Clamp01(sd / 70f), 2f) : 0f;
                float cover = Mathf.Clamp01(0.5f - sd / scale);
                if (cover <= 0f)
                {
                    pixels[j * BodyTexWidth + i] = new Color(0f, 0f, 0f, shadow);
                    continue;
                }

                float depth = -sd;
                float r = (p - new Vector2(0f, 160f)).magnitude / 720f;
                Color color = Color.Lerp(spec.BodyCenter, spec.BodyEdge, SmoothStep(0.2f, 1f, r));
                if (acoustic) color *= 0.95f + 0.05f * Mathf.PerlinNoise(p.x * 0.06f, p.y * 0.004f + 3f);
                color *= 1f - 0.35f * Mathf.Exp(-Mathf.Max(0f, depth) / 28f);

                if (acoustic)
                {
                    if (depth > 7f && depth < 16f) color = spec.BodyBinding * 0.9f;
                    else if (depth >= 16f && depth < 18f) color *= 0.5f;
                    color = DrawSoundHole(color, spec, p, holeCenter);
                }
                else
                {
                    if (depth > 2f && depth < 12f) color *= 1.12f; // yuvarlatilmis kenar parlakligi
                    color = DrawPickup(color, spec, p, new Vector2(0f, 270f));
                    color = DrawPickup(color, spec, p, new Vector2(0f, 90f));
                }

                color.a = 1f;
                // Kenarda govde ile golge karisir (golge siyah oldugu icin sadece alfa artar).
                float alpha = cover + shadow * (1f - cover);
                pixels[j * BodyTexWidth + i] = new Color(color.r * cover / alpha, color.g * cover / alpha, color.b * cover / alpha, alpha);
            }
        }
        texture.SetPixels(pixels);
        SavePng(texture, path);
    }

    // Govdenin ust kenari: akustikte yuvarlak omuz, elektrikte iki yanda boynuzlar (cift kesik).
    private static float TopEdge(float x, bool acoustic)
    {
        float n = x / 540f;
        if (acoustic) return 600f - 170f * n * n;
        float horn = Mathf.Abs(x) - 540f;
        return 560f - 50f * n * n + 190f * Mathf.Exp(-(horn / 95f) * (horn / 95f));
    }

    private static Color DrawSoundHole(Color color, Spec spec, Vector2 p, Vector2 center)
    {
        float r = (p - center).magnitude;
        if (r > 272f) return color;

        if (r > 262f) return Color.Lerp(color, spec.RosetteA, Mathf.Clamp01(272f - r) * Mathf.Clamp01(r - 262f));
        if (r > 236f)
        {
            float angle = Mathf.Atan2(p.y - center.y, p.x - center.x);
            bool tile = Mathf.Repeat(angle / (Mathf.PI * 2f) * 48f, 1f) < 0.5f;
            bool band = r > 244f && r < 254f;
            Color mosaic = band ? (tile ? spec.RosetteA : spec.RosetteB) : spec.RosetteB * 0.85f;
            return mosaic;
        }
        if (r > 224f) return spec.RosetteA;
        if (r > 216f) return color;

        // Ses deligi: ici karanlik, ustten kenar golgesi.
        float cover = Mathf.Clamp01(216f - r);
        float depth = Mathf.Clamp01((216f - r) / 90f);
        Color hole = Color.Lerp(Hex("#1C120C"), Hex("#060403"), depth);
        if (p.y > center.y) hole *= 1f - 0.4f * Mathf.Clamp01((p.y - center.y) / 216f);
        hole.a = 1f;
        return Color.Lerp(color, hole, cover);
    }

    private static Color DrawPickup(Color color, Spec spec, Vector2 p, Vector2 center)
    {
        var halfSize = new Vector2(430f, 46f);
        float box = Box(p, center, halfSize, 22f);
        float cover = Mathf.Clamp01(0.5f - box / 2f);
        if (cover <= 0f) return color;

        Color fill;
        if (box > -5f) fill = spec.PickupTrim * 0.95f;
        else
        {
            float top = Mathf.Clamp01((p.y - center.y) / halfSize.y);
            fill = Hex("#0D0D12") * (1f + 0.6f * top * top);
            for (int k = 0; k < 6; k++)
            {
                float pole = Circle(p, new Vector2((k - 2.5f) * 160f, center.y), 11f);
                if (pole < 1f)
                {
                    float light = 0.6f + 0.4f * Mathf.Clamp01((p.y - center.y + 6f) / 12f);
                    fill = Color.Lerp(fill, Hex("#AEB4C0") * light, Mathf.Clamp01(0.5f - pole / 2f));
                }
            }
        }
        fill.a = 1f;
        return Color.Lerp(color, fill, cover);
    }

    // ------------------------------------------------------------ MAGAZA ONIZLEMESI (yatay mini gitar)

    private static void WritePreview(string path, Spec spec)
    {
        var texture = new Texture2D(PreviewWidth, PreviewHeight, TextureFormat.RGBA32, false);
        var pixels = new Color[PreviewWidth * PreviewHeight];
        bool acoustic = spec.Body == GuitarBody.Acoustic;
        var neckCenter = new Vector2(172f, 64f);
        var neckHalf = new Vector2(48f, 8.5f);
        var headCenter = new Vector2(234f, 64f);
        var headHalf = new Vector2(14f, 11.5f);

        for (int j = 0; j < PreviewHeight; j++)
        {
            for (int i = 0; i < PreviewWidth; i++)
            {
                var p = new Vector2(i + 0.5f, j + 0.5f);
                Color pixel = new Color(0f, 0f, 0f, 0f);

                // Yumusak golge
                var q = p - new Vector2(3f, -4f);
                float silhouette = Mathf.Min(BodyShape(q, acoustic), Mathf.Min(Box(q, neckCenter, neckHalf, 2f), Box(q, headCenter, headHalf, 4f)));
                pixel = Over(pixel, new Color(0f, 0f, 0f, 0.4f), 1f - SmoothStep(-2f, 4f, silhouette));

                // Govde
                float body = BodyShape(p, acoustic);
                if (body < 1f)
                {
                    float r = (p - new Vector2(acoustic ? 70f : 84f, 64f)).magnitude / 60f;
                    Color finish = Color.Lerp(spec.BodyCenter, spec.BodyEdge, SmoothStep(0.15f, 1.05f, r));
                    if (acoustic && body > -2.2f) finish = spec.BodyBinding;
                    // Elektro: ince acik kenar, yoksa koyu kartta govde bulanik bir parilti gibi kalir.
                    else if (!acoustic && body > -1.8f) finish = Color.Lerp(spec.BodyCenter, Color.white, 0.4f);
                    else finish *= 1f - 0.2f * Mathf.Exp(body / 4f);
                    pixel = Over(pixel, finish, Mathf.Clamp01(0.5f - body));
                }

                if (acoustic)
                {
                    var hole = new Vector2(112f, 64f);
                    pixel = Over(pixel, spec.RosetteB, Mathf.Clamp01(0.5f - Circle(p, hole, 15.5f)));
                    pixel = Over(pixel, spec.RosetteA, Mathf.Clamp01(0.5f - Circle(p, hole, 13.5f)));
                    pixel = Over(pixel, Hex("#080504"), Mathf.Clamp01(0.5f - Circle(p, hole, 12f)));
                    pixel = Over(pixel, Hex("#2A160C"), Mathf.Clamp01(0.5f - Box(p, new Vector2(50f, 64f), new Vector2(3.5f, 15f), 1.5f)));
                }
                else
                {
                    Color trim = spec.PickupTrim;
                    foreach (float px in new[] { 78f, 98f })
                    {
                        pixel = Over(pixel, trim, Mathf.Clamp01(0.5f - Box(p, new Vector2(px, 64f), new Vector2(4.5f, 16f), 2f)));
                        pixel = Over(pixel, Hex("#0D0D12"), Mathf.Clamp01(0.5f - Box(p, new Vector2(px, 64f), new Vector2(3f, 14.5f), 1.5f)));
                    }
                    pixel = Over(pixel, Hex("#B9BFCA"), Mathf.Clamp01(0.5f - Box(p, new Vector2(58f, 64f), new Vector2(3f, 14f), 1.5f)));
                }

                // Sap, perdeler, isaretler
                float neck = Box(p, neckCenter, neckHalf, 2f);
                if (neck < 1f)
                {
                    Color wood = Color.Lerp(spec.WoodDark, spec.WoodLight, 0.5f) * 1.15f;
                    for (int k = 1; k <= 12; k++)
                    {
                        float fx = 220f - 150f * (1f - Mathf.Pow(2f, -k / 12f));
                        if (Mathf.Abs(p.x - fx) < 0.6f) wood = spec.Fret;
                        if (k == 3 || k == 5 || k == 7 || k == 9)
                        {
                            float mid = 220f - 150f * (1f - Mathf.Pow(2f, -(k - 0.5f) / 12f));
                            float dot = Circle(p, new Vector2(mid, 64f), 1.8f);
                            if (dot < 0.5f) wood = Color.Lerp(wood, spec.Inlays[0], Mathf.Clamp01(0.5f - dot));
                        }
                    }
                    pixel = Over(pixel, wood, Mathf.Clamp01(0.5f - neck));
                }

                // Bas (head), esik ve burgular
                pixel = Over(pixel, spec.WoodDark * 1.3f, Mathf.Clamp01(0.5f - Box(p, headCenter, headHalf, 4f)));
                pixel = Over(pixel, Hex("#E8DCC0"), Mathf.Clamp01(0.5f - Box(p, new Vector2(220.5f, 64f), new Vector2(1f, 8.5f), 0.5f)));
                for (int k = 0; k < 3; k++)
                {
                    float kx = 226f + k * 8f;
                    pixel = Over(pixel, Hex("#C9CED8"), Mathf.Clamp01(0.5f - Circle(p, new Vector2(kx, 78f), 2.6f)));
                    pixel = Over(pixel, Hex("#C9CED8"), Mathf.Clamp01(0.5f - Circle(p, new Vector2(kx, 50f), 2.6f)));
                }

                // Teller
                foreach (float sy in new[] { -5.5f, -2f, 2f, 5.5f })
                {
                    float line = Segment(p, new Vector2(acoustic ? 50f : 58f, 64f + sy * 1.3f), new Vector2(221f, 64f + sy)) - 0.45f;
                    pixel = Over(pixel, spec.Plain, Mathf.Clamp01(0.5f - line) * 0.9f);
                }

                pixels[j * PreviewWidth + i] = pixel;
            }
        }
        texture.SetPixels(pixels);
        SavePng(texture, path);
    }

    private static float BodyShape(Vector2 p, bool acoustic)
    {
        if (acoustic)
            return SmoothMin(Circle(p, new Vector2(64f, 64f), 46f), Circle(p, new Vector2(114f, 64f), 34f), 12f);
        float body = Box(p, new Vector2(84f, 64f), new Vector2(50f, 38f), 26f);
        body = SmoothMin(body, Circle(p, new Vector2(124f, 94f), 12f), 12f);
        return SmoothMin(body, Circle(p, new Vector2(118f, 34f), 11f), 12f);
    }

    // ------------------------------------------------------------ TEL DOKULARI, KOPUK UC, GOLGE

    // 64 x 32: sol yari tel (silindir gibi isiklanmis; sarimli telde capraz oluklar), sag yari yumusak golge.
    private static void WriteString(string path, bool wound)
    {
        var texture = new Texture2D(64, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++)
        {
            float v = (y + 0.5f) / 32f;
            for (int x = 0; x < 64; x++)
            {
                Color pixel;
                if (x < 32)
                {
                    float u = (x + 0.5f) / 32f;
                    float n = (u - 0.5f) * 2f;
                    float alpha = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 32f / 1.5f);
                    float light = 0.42f + 0.58f * Mathf.Sqrt(Mathf.Max(0f, 1f - n * n));
                    light += 0.35f * Mathf.Exp(-Mathf.Pow((n + 0.3f) / 0.2f, 2f));
                    if (wound)
                    {
                        float groove = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (v * 2f + n * 0.3f));
                        light *= 0.68f + 0.32f * SmoothStep(0.15f, 0.85f, groove);
                    }
                    light = Mathf.Min(1f, light);
                    pixel = new Color(light, light, light, alpha);
                }
                else
                {
                    float u = (x - 32 + 0.5f) / 32f;
                    float alpha = Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.24f, 2f));
                    pixel = new Color(0f, 0f, 0f, alpha);
                }
                texture.SetPixel(x, y, pixel);
            }
        }
        SavePng(texture, path);
    }

    // Kopmus telin ucu: tepeden inen tel asagida domuz kuyrugu gibi kivrilir, ucunda iki ince lif.
    private static void WriteBrokenEnd(string path)
    {
        const int pointsCount = 90;
        var points = new Vector2[pointsCount + 2];
        points[0] = new Vector2(64f, 132f);
        points[1] = new Vector2(64f, 72f);
        const float radius = 22f;
        var center = new Vector2(64f + radius, 72f);
        for (int k = 0; k < pointsCount; k++)
        {
            float t = k / (pointsCount - 1f);
            float angle = Mathf.PI + t * Mathf.PI * 2.3f;
            float r = radius * (1f - 0.55f * t);
            points[k + 2] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
        }
        Vector2 tip = points[points.Length - 1];
        Vector2 direction = (tip - points[points.Length - 2]).normalized;
        BrokenTip = new Vector2(tip.x / BrokenSize, tip.y / BrokenSize);

        var texture = new Texture2D(BrokenSize, BrokenSize, TextureFormat.RGBA32, false);
        for (int y = 0; y < BrokenSize; y++)
        {
            for (int x = 0; x < BrokenSize; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float wire = float.MaxValue;
                for (int k = 1; k < points.Length; k++) wire = Mathf.Min(wire, Segment(p, points[k - 1], points[k]));
                wire -= 3.6f;

                float strands = float.MaxValue;
                foreach (float turn in new[] { 0.5f, -0.45f })
                {
                    Vector2 dir = Rotate(direction, turn);
                    strands = Mathf.Min(strands, Segment(p, tip, tip + dir * 12f) - 1.2f);
                }

                float shape = Mathf.Min(wire, strands);
                float alpha = Mathf.Clamp01(0.5f - shape);
                float light = 0.75f + 0.25f * Mathf.Clamp01(-wire / 3.6f);
                texture.SetPixel(x, y, new Color(light, light, light, alpha));
            }
        }
        SavePng(texture, path);
    }

    // Ust golge: tepede koyu, asagi dogru saydamlasir (sapin ustundeki yazilar okunur kalsin).
    private static void WriteShade(string path)
    {
        var texture = new Texture2D(8, 256, TextureFormat.RGBA32, false);
        for (int y = 0; y < 256; y++)
        {
            float t = y / 255f;
            float alpha = Mathf.Pow(t, 1.6f);
            for (int x = 0; x < 8; x++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        SavePng(texture, path);
    }

    // ------------------------------------------------------------ PIYANO (50. BOLUM)

    // Piyanonun ici, yukaridan: koyu ladin tabla (damarli), kenarlarda altin dokum cerceve,
    // her 800 px'de enine altin kiris (perde gibi hiz hissi verir) ve uzerinde pirinc pimler.
    private static void WritePianoNeck(string path)
    {
        var texture = new Texture2D(NeckTexWidth, NeckTexHeight, TextureFormat.RGBA32, false);
        var pixels = new Color[NeckTexWidth * NeckTexHeight];
        float half = NeckWidth * 0.5f;
        float texelY = NeckPeriod / NeckTexHeight;
        Color woodDark = Hex("#3C220F"), woodLight = Hex("#5E3A1C");
        Color goldDark = Hex("#8A5E1A"), goldLight = Hex("#F2C65A");
        const float barHalf = 14f;
        const float barSpacing = NeckPeriod / 2f;

        for (int j = 0; j < NeckTexHeight; j++)
        {
            float v = (j + 0.5f) / NeckTexHeight;
            float theta = v * Mathf.PI * 2f;
            float cos = Mathf.Cos(theta), sin = Mathf.Sin(theta);
            float y = v * NeckPeriod;
            for (int i = 0; i < NeckTexWidth; i++)
            {
                float u = (i + 0.5f) / NeckTexWidth;
                float x = (u - 0.5f) * NeckWidth;

                // Ladin tabla: ince, sik, dumduz damarlar.
                float warp = (Mathf.PerlinNoise(11.3f + cos * 1.1f, 5.2f + sin * 1.1f) - 0.5f) * 3f;
                float grain = 0.5f * Mathf.PerlinNoise(u * 90f + warp, 3.3f + cos * 0.6f)
                              + 0.5f * Mathf.PerlinNoise(u * 90f + warp + 9.1f, 7.4f + sin * 0.6f);
                Color color = Color.Lerp(woodDark, woodLight, SmoothStep(0.25f, 0.75f, grain));
                float edge = Mathf.Abs(u - 0.5f) * 2f;
                color *= 1f - 0.25f * edge * edge;

                // Enine altin kiris + altina dusen golge + uzerinde pimler.
                float d = Mathf.Repeat(y, barSpacing);
                float dy = d <= barSpacing * 0.5f ? d : d - barSpacing;
                if (dy < -barHalf && dy > -barHalf - 26f)
                {
                    float shade = 1f - (-barHalf - dy) / 26f;
                    color *= 1f - 0.55f * shade * shade;
                }
                float barCover = Mathf.Clamp01((barHalf - Mathf.Abs(dy)) / texelY + 0.5f);
                if (barCover > 0f)
                {
                    float t = Mathf.Clamp(dy / barHalf, -1f, 1f);
                    Color metal = Color.Lerp(goldDark, goldLight, 0.35f + 0.5f * (1f - t * t) + 0.15f * t);
                    float pin = Circle(new Vector2(Mathf.Repeat(x + 20f, 40f) - 20f, dy), Vector2.zero, 5f);
                    if (pin < 0f) metal = Color.Lerp(metal, Hex("#FFF1C2"), 0.7f);
                    metal.a = 1f;
                    color = Color.Lerp(color, metal, barCover);
                }

                // Yanlarda dokum cerceve (altin) ve icinde koyu bir oluk.
                float fromEdge = half - Mathf.Abs(x);
                if (fromEdge < 30f)
                {
                    float t = Mathf.Clamp01(fromEdge / 30f);
                    Color rail = Color.Lerp(goldDark, goldLight, 0.3f + 0.6f * Mathf.Sin(t * Mathf.PI));
                    if (fromEdge > 22f) rail *= 0.45f;
                    rail.a = 1f;
                    color = rail;
                }
                color.a = 1f;
                pixels[j * NeckTexWidth + i] = color;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        SavePng(texture, path);
    }

    // Ekranin altindaki klavye (1080 x 640 gosterilir): beyaz ve siyah tuslar, ustte parlak siyah kapak
    // ve altin seritler. Kapagin ustu saydam, sapa hafif golge duser.
    private static void WritePianoKeys(string path)
    {
        var texture = new Texture2D(BodyTexWidth, BodyTexHeight, TextureFormat.RGBA32, false);
        var pixels = new Color[BodyTexWidth * BodyTexHeight];
        const float scale = 2f;
        const float keysTop = 250f, boardTop = 300f;
        float keyWidth = 1080f / 21f;
        bool[] hasBlack = { true, true, false, true, true, true, false };

        for (int j = 0; j < BodyTexHeight; j++)
        {
            for (int i = 0; i < BodyTexWidth; i++)
            {
                var p = new Vector2((i + 0.5f) * scale - BodyTexWidth * scale * 0.5f, (j + 0.5f) * scale);
                Color color;
                if (p.y > boardTop)
                {
                    float shadow = 0.6f * Mathf.Pow(1f - Mathf.Clamp01((p.y - boardTop) / 70f), 2f);
                    pixels[j * BodyTexWidth + i] = new Color(0f, 0f, 0f, shadow);
                    continue;
                }
                if (p.y > keysTop)
                {
                    // Tus kapagi: parlak siyah, ortasinda altin cizgi.
                    float t = (p.y - keysTop) / (boardTop - keysTop);
                    color = Color.Lerp(Hex("#07050A"), Hex("#2E2836"), 0.3f + 0.7f * Mathf.Sin(t * Mathf.PI));
                    if (Mathf.Abs(p.y - 276f) < 3f) color = Hex("#E8B64A");
                    if (Mathf.Abs(p.y - boardTop + 3f) < 3f) color = Hex("#B98A2E");
                }
                else if (p.y < 22f) color = Hex("#141019");
                else
                {
                    float kx = p.x + 540f;
                    int index = Mathf.FloorToInt(kx / keyWidth);
                    float local = kx - index * keyWidth;
                    float shade = 0.82f + 0.18f * Mathf.InverseLerp(22f, keysTop, p.y);
                    color = Hex("#FBF6EA") * shade;
                    if (local < 2.5f || local > keyWidth - 2.5f) color = Hex("#9C9488");
                    if (p.y < 40f) color *= 0.85f;
                    // Siyah tus: iki beyazin arasinda, ustte.
                    float nearest = Mathf.Round(kx / keyWidth);
                    int left = Mathf.RoundToInt(nearest) - 1;
                    if (left >= 0 && hasBlack[((left % 7) + 7) % 7] && p.y > 112f
                        && Mathf.Abs(kx - nearest * keyWidth) < keyWidth * 0.3f)
                    {
                        float bt = Mathf.InverseLerp(112f, keysTop, p.y);
                        color = Color.Lerp(Hex("#0C0A10"), Hex("#3A3442"), bt * 0.6f);
                        if (p.y < 124f) color = Hex("#2A2530");
                    }
                }
                color.a = 1f;
                pixels[j * BodyTexWidth + i] = color;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        SavePng(texture, path);
    }

    // ------------------------------------------------------------ SDF + RENK YARDIMCILARI

    private static float Circle(Vector2 p, Vector2 center, float radius) => (p - center).magnitude - radius;

    private static float Box(Vector2 p, Vector2 center, Vector2 half, float radius)
    {
        Vector2 d = new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) - half + new Vector2(radius, radius);
        Vector2 outside = new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f));
        return outside.magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - radius;
    }

    private static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a, ba = b - a;
        float lengthSq = Vector2.Dot(ba, ba);
        if (lengthSq < 1e-6f) return pa.magnitude; // sifir uzunluk: 0/0 = NaN olmasin
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / lengthSq);
        return (pa - ba * h).magnitude;
    }

    private static float SmoothMin(float a, float b, float k)
    {
        float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
        return Mathf.Lerp(b, a, h) - k * h * (1f - h);
    }

    private static Vector2 Rotate(Vector2 v, float angle)
    {
        float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    private static float SmoothStep(float from, float to, float x)
    {
        float t = Mathf.Clamp01((x - from) / (to - from));
        return t * t * (3f - 2f * t);
    }

    // Duz alfa ile "ustune boya".
    private static Color Over(Color destination, Color source, float coverage)
    {
        float a = Mathf.Clamp01(source.a * coverage);
        if (a <= 0f) return destination;
        float outAlpha = a + destination.a * (1f - a);
        float keep = destination.a * (1f - a);
        return new Color(
            (source.r * a + destination.r * keep) / outAlpha,
            (source.g * a + destination.g * keep) / outAlpha,
            (source.b * a + destination.b * keep) / outAlpha,
            outAlpha);
    }

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    // ------------------------------------------------------------ IMPORT

    private static void SavePng(Texture2D texture, string path)
    {
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
    }

    // Kayan dokular: dikeyde tekrar eder (Repeat). Sap icin mipmap acik (kuculunce kirpismasin).
    private static Texture2D ConfigureTexture(string path, bool mipmaps, int maxSize, bool repeatVertical, bool hasAlpha)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = mipmaps;
        importer.wrapModeU = TextureWrapMode.Clamp;
        importer.wrapModeV = repeatVertical ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
        importer.alphaSource = hasAlpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        importer.alphaIsTransparency = hasAlpha;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = maxSize;
        importer.textureCompression = hasAlpha ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Sprite ConfigureSprite(string path, int maxSize)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = maxSize;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
