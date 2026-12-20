using System.IO;
using UnityEditor;
using UnityEngine;

// Elle cizilmis (yapay zeka ile uretilmis) gorseller: Assets/Art/Painted altinda varsa kod cizimlerinin yerine gecer.
public static partial class LeaplineUiKit
{
    public const string PaintedFolder = "Assets/Art/Painted";

    public static Sprite PowerShield, PowerMagnet;
    public static Sprite IconStory, BgMusicShop, BgConcertHall, BgMenu, MascotCute, MascotHappy, MascotSad, MascotVictory, SplashMain, SplashBlur, SplashBarFill;
    public static Sprite[] NoteBuddy = new Sprite[4]; // el sallar, gosterir, sevinir, kosar
    // Oyuncunun penalari (magazada satilir): mercan, nane, buz, kaplumbaga kabugu, simsek, inci.
    public static readonly string[] PlayerPickNames = { "Coral", "Mint", "Frost", "Tortoise", "Volt", "Pearl" };
    public static Sprite[] PlayerPicks = new Sprite[6];

    private static void ApplyPaintedArt()
    {
        for (int i = 0; i < 6; i++) PieceColors[i] = Painted("UI_Piece_" + ColorName(i), PieceColors[i]);
        PieceSpeakerRow = Painted("UI_Power_SpeakerRow", PieceSpeakerRow);
        PieceSpeakerColumn = Painted("UI_Power_SpeakerColumn", PieceSpeakerColumn);
        PieceAmp = Painted("UI_Power_Amp", PieceAmp);
        PiecePick = Painted("UI_Power_Pick", PiecePick);
        TileCell = Painted("UI_Tile_Cell", TileCell);
        PowerShield = Painted("UI_Power_Shield", null);
        PowerMagnet = Painted("UI_Power_Magnet", null);
        TileCurtain1 = Painted("UI_Tile_Curtain1", TileCurtain1);
        TileCurtain2 = Painted("UI_Tile_Curtain2", TileCurtain2);
        ApplyPaintedObstacleArt();
        ApplyPaintedEconomyArt();

        IconTrophy = Painted("UI_Nav_Trophy", IconTrophy);
        IconInfinity = Painted("UI_Nav_Infinity", IconInfinity);
        IconGuitar = Painted("UI_Nav_Guitar", IconGuitar);
        IconBag = Painted("UI_Nav_Shop", IconBag);
        IconLock = Painted("UI_Nav_Lock", IconLock);
        IconStory = Painted("UI_Nav_Story", IconLock);
        IconGear = Painted("UI_Icon_Gear", IconGear);
        IconFriends = Painted("UI_Icon_Friends", IconFriends);
        IconPause = Painted("UI_Icon_Pause", IconPause);
        IconHeart = Painted("UI_Icon_Heart", IconHeart);
        IconGem = Painted("UI_Icon_NoteCoin", IconGem);

        for (int i = 0; i < PlayerPickNames.Length; i++) PlayerPicks[i] = Painted("UI_Pick_" + PlayerPickNames[i], PickRed);

        for (int i = 0; i < BoosterFaceNames.Length; i++) BoosterFaces[i] = Painted("UI_Booster_" + BoosterFaceNames[i], IconStar);

        string[] buddy = { "UI_Note_Wave", "UI_Note_Point", "UI_Note_Cheer", "UI_Note_Run" };
        for (int i = 0; i < buddy.Length; i++) NoteBuddy[i] = Painted(buddy[i], null);

        BgMusicShop = Painted("UI_Bg_MusicShop", null, 2048);
        BgConcertHall = Painted("UI_Bg_ConcertHall", null, 2048);
        BgMenu = Painted("UI_Bg_Menu", null, 2048);
        MascotCute = PaintedAt("Assets/Art/Mascot/UI_Mascot_Cute.png", null, 1024);
        MascotHappy = PaintedAt("Assets/Art/Mascot/UI_Mascot_Happy.png", null, 1024);
        MascotSad = PaintedAt("Assets/Art/Mascot/UI_Mascot_Sad.png", MascotHappy, 1024);
        MascotVictory = PaintedAt("Assets/Art/Mascot/UI_Mascot_Victory.png", MascotHappy, 1024);
        SplashMain = PaintedAt("Assets/Art/Branding/UI_Splash_Main.png", null, 2048);
        SplashBlur = PaintedAt("Assets/Art/Branding/UI_Splash_Blur.png", null, 512);
        SplashBarFill = PaintedAt("Assets/Art/Branding/UI_Splash_BarFill.png", null, 1024, new Vector4(22f, 0f, 22f, 0f));
    }

    private static Sprite Painted(string name, Sprite fallback, int maxSize = 512) =>
        PaintedAt(PaintedFolder + "/" + name + ".png", fallback, maxSize);

    private static Sprite PaintedAt(string path, Sprite fallback, int maxSize, Vector4 border = default)
    {
        if (!File.Exists(path)) return fallback;
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = LeaplineSceneBuilder.FitMaxSize(importer, maxSize);
        importer.textureCompression = maxSize > 1024 ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? fallback;
    }
}
