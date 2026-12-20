using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Kit = LeaplineUiKit;

// Tools > LEAPLINE > Build All Scenes
// Splash, MainMenu ve Game sahnelerini, UI sprite'larini (9-slice ve top sekilleri dahil), gitar gorsellerini
// (LeaplineGuitarArt), UI paketini (LeaplineUiKit), sesleri, magaza listelerini (SkinLibrary, GuitarLibrary)
// ve Build sirasini otomatik kurar. Ana menu LeaplineMenuBuilder.cs'de.
// Dikey (portrait) mobil: referans cozunurluk 1080x1920, Match = 0 (genislik).
public static partial class LeaplineSceneBuilder
{
    private const string GameTitle = "RIFF RUSH";
    private const string Tagline = "tap. leap. glow.";

    private const string SplashPath = "Assets/Scenes/Splash.unity";
    private const string IntroPath = "Assets/Scenes/Intro.unity";
    private const string IntroVideoPath = "Assets/Video/ZinGames_Intro.mp4";
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string GamePath = "Assets/Scenes/Game.unity";

    private const string BackgroundPath = "Assets/Art/UI/UI_Background_Warm.png";
    private const string ButtonSpritePath = "Assets/Art/UI/UI_Button_Rounded.png";
    private const string PanelSpritePath = "Assets/Art/UI/UI_Panel_Rounded.png";
    private const string BarFillPath = "Assets/Art/UI/UI_Bar_Fill.png";
    private const string GlowSpritePath = "Assets/Art/UI/UI_Glow_Soft.png";
    private const string CircleSpritePath = "Assets/Art/UI/UI_Circle.png";
    private const string HeartSpritePath = "Assets/Art/UI/UI_Heart.png";
    private const string RingSpritePath = "Assets/Art/UI/UI_Ring.png";
    private const string DiamondSpritePath = "Assets/Art/UI/UI_Shape_Diamond.png";
    private const string SquareSpritePath = "Assets/Art/UI/UI_Shape_Square.png";
    private const string HexSpritePath = "Assets/Art/UI/UI_Shape_Hex.png";
    private const string StarSpritePath = "Assets/Art/UI/UI_Shape_Star.png";
    private const string TitleGlowMaterialPath = "Assets/Fonts/TitleGlow.mat";
    private const string SkinLibraryPath = "Assets/Resources/SkinLibrary.asset";

    // Kopuk tel engelinin yuksekligi (teldeki bosluk) ve kivrik uclarin boyu.
    private const float BrokenGap = 200f;
    private const float BrokenEndSize = 110f;
    // Oyuncu topunun ekranin altindan yuksekligi (menu gecisi de buraya duser).
    private const float PlayerY = 390f;

    // Style guide paleti (menude kullanilanlar). Oyun ici: Pink #FF4F9A (can/tehlike), Spark #FFD23F (kivilcim/skor).
    private static readonly Color Night = Hex("#1E0D08");
    private static readonly Color Panel = Hex("#45261E");
    private static readonly Color Mint = Hex("#E9C98F"); // sade bej/krem (eski neon nane yerine)
    private static readonly Color Soft = Hex("#F6FEFD");
    private static readonly Color Spark = Hex("#F2C35A");
    private static readonly Color Pink = Hex("#D8674C"); // yumusak kiremit (eski neon pembe yerine)
    private static readonly Color Violet = Hex("#FC977E");

    private static Sprite buttonSprite;
    private static Sprite panelSprite;
    private static Sprite barFillSprite;
    private static Sprite backgroundSprite;
    private static Sprite glowSprite;
    private static Sprite circleSprite;
    private static Sprite heartSprite;
    private static Sprite ringSprite;
    private static Sprite diamondSprite;
    private static Sprite squareSprite;
    private static Sprite hexSprite;
    private static Sprite starSprite;

    // Onizleme tetikleyicisi calistirirken "emin misin" sorusu atlanir (kaydedilmemis sahne sorusu kalir).
    public static bool Unattended;

    [MenuItem("Tools/LEAPLINE/Build All Scenes")]
    public static void BuildAll()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro gerekli",
                "Once Window > TextMeshPro > Import TMP Essential Resources yap, sonra tekrar dene.", "Tamam");
            return;
        }
        // Komut satirindan (batch mode) calisinca soru sorulmaz.
        if (!Application.isBatchMode && !Unattended && !EditorUtility.DisplayDialog("LEAPLINE",
                "Splash, MainMenu, Game ve Puzzle sahneleri bastan kurulacak (varsa uzerine yazilir). Devam?", "Evet", "Hayir"))
            return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        PrepareSprites();
        LeaplineUiKit.Build();
        LeaplineGuitarArt.Build();
        BuildSkinLibrary();
        LeaplineAudioBuilder.BuildAudio();
        ConfigureBranding();
        BuildIntro();
        BuildSplash();
        BuildMainMenu();
        BuildGame();
        BuildPuzzle();
        BuildStageShow();
        SetBuildOrder();
        ConfigureQualityLevels();
        BuildPrefabs();

        EditorSceneManager.OpenScene(SplashPath);
        Debug.Log("LEAPLINE: Splash, MainMenu, Game ve Puzzle hazir. Build sirasi: Splash, MainMenu, Game, Puzzle.");
    }

    // ------------------------------------------------------------ PREFABS

    private const string PrefabFolder = "Assets/Prefabs";

    // Tekrar kullanilan UI parcalari Assets/Prefabs icine kaydedilir: stilli butonlar, animasyonlu panel, ac/kapa dugmesi.
    // Sahneler ayni Create* yardimcilariyla kurulur, yani prefablar sahnedekilerle birebir ayni gorunur.
    private static void BuildPrefabs()
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets", "Prefabs");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("PrefabRoot", typeof(RectTransform), typeof(Canvas)).transform;

        SavePrefab(CreateButton("ButtonPrimary", "PLAY", root, Kit.ButtonGreen, 58f).gameObject, 440f, 140f);
        SavePrefab(CreateButton("ButtonSecondary", "REPLAY", root, Kit.ButtonGold, 50f).gameObject, 360f, 120f);
        SavePrefab(CreateButton("ButtonInfo", "ENGLISH", root, Kit.ButtonBlue, 42f).gameObject, 420f, 110f);
        SavePrefab(CreateButton("ButtonDanger", "QUIT", root, Kit.ButtonRed, 58f).gameObject, 370f, 140f);

        var panel = CreatePanel(root, "PopupPanel", new Vector2(0.06f, 0.25f), new Vector2(0.94f, 0.75f), out RectTransform window);
        AddRibbon(window, "PopupRibbon", "TITLE", new Vector2(0f, 34f), 660f, out _, out _);
        CreateSwitch(window, -150f, "ExampleSwitch", "MUSIC");
        SavePrefab(panel.gameObject, 0f, 0f);

        var switchHolder = CreateRect("SwitchRow", root);
        switchHolder.sizeDelta = new Vector2(920f, 140f);
        CreateSwitch(switchHolder, 0f, "ToggleSwitch", "SOUND FX");
        SavePrefab(switchHolder.gameObject, 0f, 0f);

        Object.DestroyImmediate(root.gameObject);
    }

    private static void SavePrefab(GameObject go, float width, float height)
    {
        go.SetActive(true);
        var rt = (RectTransform)go.transform;
        if (width > 0f) rt.sizeDelta = new Vector2(width, height);
        PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/" + go.name + ".prefab");
    }

    // ------------------------------------------------------------ SPLASH

    // Oyunun adi ve uygulama ikonu (Assets/Art/Branding).
    private const string ProductName = "RIFF RUSH";
    private const string AppIconPath = "Assets/Art/Branding/UI_App_Icon.png";

    private static void ConfigureBranding()
    {
        PlayerSettings.productName = ProductName;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
        if (icon != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
    }

    // ZINGAMES intro: siyah ekranda dikey video tam ekran oynar, dokununca atlanir, bitince Splash acilir.
    private static void BuildIntro()
    {
        var clip = File.Exists(IntroVideoPath) ? AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(IntroVideoPath) : null;
        if (clip == null) { if (File.Exists(IntroPath)) AssetDatabase.DeleteAsset(IntroPath); return; }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        Transform canvas = CreateCanvas("IntroCanvas");
        CreateEventSystem();
        var back = CreateRect("IntroBlack", canvas);
        Stretch(back, 0f);
        AddImage(back, null, Color.black);

        var video = CreateRect("IntroVideo", canvas);
        Stretch(video, 0f);
        var raw = video.gameObject.AddComponent<RawImage>();
        raw.color = Color.black;
        raw.raycastTarget = false;
        var fit = video.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = (float)clip.width / clip.height;

        var player = back.gameObject.AddComponent<UnityEngine.Video.VideoPlayer>();
        player.playOnAwake = false;
        player.clip = clip;
        player.waitForFirstFrame = true;
        player.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.Direct;

        var intro = back.gameObject.AddComponent<IntroVideo>();
        var so = new SerializedObject(intro);
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("screen").objectReferenceValue = raw;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene, IntroPath);
    }

    private static void BuildSplash()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        Transform canvas = CreateCanvas("SplashCanvas");
        if (Kit.SplashMain == null)
        {
            BuildTextSplash(scene, canvas);
            return;
        }

        // Arka: bulanik kopya (farkli en-boy oranlarinda); on: 9:16 yukleme gorseli ekrani doldurur.
        var blur = CreateRect("SplashBlur", canvas);
        Stretch(blur, 0f);
        AddImage(blur, Kit.SplashBlur, Color.white).raycastTarget = false;
        var blurFit = blur.gameObject.AddComponent<AspectRatioFitter>();
        blurFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        blurFit.aspectRatio = Kit.SplashMain.rect.width / Kit.SplashMain.rect.height;

        var art = CreateRect("SplashArt", canvas);
        Stretch(art, 0f);
        AddImage(art, Kit.SplashMain, Color.white).raycastTarget = false;
        var artFit = art.gameObject.AddComponent<AspectRatioFitter>();
        artFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // gorsel 9:16, yanlar dolu
        artFit.aspectRatio = blurFit.aspectRatio;

        // Gercek yukleme cubugu: gorseldeki bos rayin ic kismina, gorsele gore oransal. Dolum, gorselin
        // kendi sari dolgusundan uretildi; genisligi buyur (dilimli sprite, yuvarlak uclar bozulmaz).
        var barArea = CreateRect("LoadingBar", art);
        barArea.anchorMin = new Vector2(242f / 1038f, 1f - 1684f / 1846f);
        barArea.anchorMax = new Vector2(789f / 1038f, 1f - 1637f / 1846f);
        barArea.offsetMin = Vector2.zero;
        barArea.offsetMax = Vector2.zero;
        var barFill = CreateRect("LoadingBarFill", barArea);
        barFill.anchorMin = Vector2.zero;
        barFill.anchorMax = new Vector2(0.08f, 1f);
        barFill.offsetMin = Vector2.zero;
        barFill.offsetMax = Vector2.zero;
        var fillImage = barFill.gameObject.AddComponent<Image>();
        fillImage.sprite = Kit.SplashBarFill != null ? Kit.SplashBarFill : barFillSprite;
        fillImage.type = Image.Type.Sliced;
        fillImage.pixelsPerUnitMultiplier = 1f / 1.04f; // gorsel ekranda ~1.04 kat buyuk; uclar ayni oranda
        fillImage.raycastTarget = false;

        var manager = new GameObject("SplashManager");
        var loader = manager.AddComponent<SplashLoader>();
        var so = new SerializedObject(loader);
        so.FindProperty("loadingFill").objectReferenceValue = fillImage;
        so.FindProperty("fillBar").objectReferenceValue = barFill;
        so.FindProperty("screenGroup").objectReferenceValue = canvas.gameObject.AddComponent<CanvasGroup>();
        so.FindProperty("nextSceneName").stringValue = "MainMenu";
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, SplashPath);
    }

    // Yedek: gorsel yoksa eski yazili splash.
    private static void BuildTextSplash(UnityEngine.SceneManagement.Scene scene, Transform canvas)
    {
        CreateBackground(canvas);

        // Logo: altin pena + LEAPLINE (UI paketinin kalin konturlu yazisi).
        var pick = CreateRect("LogoPick", canvas);
        SetRect(pick, Center, Center, Center, new Vector2(0f, 330f), new Vector2(220f, 242f));
        AddImage(pick, Kit.PickGold, Color.white);
        pick.gameObject.AddComponent<TitleBreathe>();

        var logo = CreateText("LogoText", GameTitle, canvas, 172f, FontStyles.Normal, Kit.Cream);
        logo.fontSharedMaterial = Kit.FontOutline;
        logo.characterSpacing = 4f;
        SetRect(logo.rectTransform, Center, Center, Center, new Vector2(0f, 100f), new Vector2(1040f, 230f));

        var tagline = CreateText("TaglineText", Tagline.ToUpperInvariant(), canvas, 48f, FontStyles.Normal, Kit.Gold);
        SetRect(tagline.rectTransform, Center, Center, Center, new Vector2(0f, -40f), new Vector2(900f, 80f));

        // Yukleme cubugu: alt-orta, gomulu kutu icinde altin dolgu
        var barBackground = CreateRect("LoadingBarBackground", canvas);
        SetRect(barBackground, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 320f), new Vector2(720f, 60f));
        AddSliced(barBackground, Kit.Inset, Color.white, 2.2f);

        var barFill = CreateRect("LoadingBarFill", barBackground);
        Stretch(barFill, 12f);
        var fillImage = barFill.gameObject.AddComponent<Image>();
        fillImage.sprite = barFillSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 0f;
        fillImage.color = Kit.Gold;

        var loadingText = CreateText("LoadingText", "LOADING", canvas, 36f, FontStyles.Normal, Kit.Muted);
        loadingText.characterSpacing = 10f;
        SetRect(loadingText.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 392f), new Vector2(600f, 60f));

        var manager = new GameObject("SplashManager");
        var loader = manager.AddComponent<SplashLoader>();
        var so = new SerializedObject(loader);
        so.FindProperty("loadingFill").objectReferenceValue = fillImage;
        so.FindProperty("logo").objectReferenceValue = logo.rectTransform;
        so.FindProperty("screenGroup").objectReferenceValue = canvas.gameObject.AddComponent<CanvasGroup>();
        so.FindProperty("nextSceneName").stringValue = "MainMenu";
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, SplashPath);
    }

    // ------------------------------------------------------------ GAME

    private static void BuildGame()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        Transform canvas = CreateCanvas("GameCanvas");
        CreateEventSystem();
        CreateBackground(canvas);

        // Dunya: gitar, teller, pist ve top. Carpinca hepsi birlikte sarsilir (teldeki bosluklar engellerle hizali kalir).
        var world = CreateRect("World", canvas);
        Stretch(world, 0f);
        var neck = CreateGuitarNeck(world, 0f);
        CreateTopShade(world, 760f);
        var lanes = CreateLaneField(world, 0);

        // Pist: kopuk teller, uyarilar, kivilcimlar ve guclendirmeler bunun icinde asagi akar. Sablonlar kapali durur.
        var track = CreateRect("Track", world);
        Stretch(track, 0f);
        var sparkTemplate = CreateNoteTemplate(track, "NoteTemplate", Kit.NoteWhite, Color.white, 92f);
        var goldTemplate = CreateNoteTemplate(track, "GoldNoteTemplate", Kit.NoteGold, Spark, 112f);
        var sourTemplate = CreateNoteTemplate(track, "SourNoteTemplate", Kit.NoteSour, Hex("#B48CE8"), 96f);
        var finishTemplate = CreateFinishTemplate(track);
        var barrierTemplate = CreateBrokenStringTemplate(track);
        var hammerTemplate = CreateHammerTemplate(track);
        var warningTemplate = CreateWarningTemplate(track);
        var shieldTemplate = CreatePowerUpTemplate(track, "ShieldTemplate", "S", Mint, Kit.PowerShield);
        var magnetTemplate = CreatePowerUpTemplate(track, "MagnetTemplate", "M", Violet, Kit.PowerMagnet);

        // Isiklar sonuk (DARK STAGE) bolumleri: pistin ust kismi kararir, nesneler ancak topa yaklasinca gorunur.
        // GameManager yeni nesneleri pistin basina ekler (golgenin altinda kalir); uyarilar sona eklenir, ustte gorunur.
        var darkShade = CreateRect("DarkShade", track);
        SetRect(darkShade, new Vector2(0f, 1f), new Vector2(1f, 1f), TopCenter, Vector2.zero, new Vector2(0f, 1250f));
        AddImage(darkShade, LeaplineGuitarArt.ShadeSprite, new Color(Night.r, Night.g, Night.b, 0.97f));
        darkShade.gameObject.SetActive(false);

        // CHASE: alttan yukselen golge (yuksekligi GameManager ayarlar). Notalarin ustunde, topun altinda.
        var chaser = CreateRect("ChaserShadow", world);
        SetRect(chaser, new Vector2(0f, 0f), new Vector2(1f, 0f), BottomCenter, Vector2.zero, new Vector2(0f, 0f));
        var chaserFog = CreateRect("ChaserFog", chaser);
        Stretch(chaserFog, 0f);
        chaserFog.localScale = new Vector3(1f, -1f, 1f);
        AddImage(chaserFog, LeaplineGuitarArt.ShadeSprite, new Color(0.35f, 0.02f, 0.16f, 0.92f));
        var chaserEdge = CreateRect("ChaserEdge", chaser);
        SetRect(chaserEdge, new Vector2(0f, 1f), new Vector2(1f, 1f), TopCenter, Vector2.zero, new Vector2(0f, 10f));
        AddImage(chaserEdge, barFillSprite, new Color(Pink.r, Pink.g, Pink.b, 0.9f));
        chaser.gameObject.SetActive(false);

        // BOSS: pistin tepesinde tacli dev kirmizi pena. Notalar ona vurur.
        var boss = CreateRect("BossPick", world);
        SetRect(boss, TopCenter, TopCenter, Center, new Vector2(0f, -660f), new Vector2(230f, 252f));
        AddImage(boss, Kit.PickRed, Color.white);
        var bossCrown = CreateRect("BossCrown", boss);
        SetRect(bossCrown, Center, Center, Center, new Vector2(0f, 150f), new Vector2(120f, 120f));
        AddImage(bossCrown, Kit.IconCrown, Color.white);
        var bossFace = CreateText("BossFace", ">:(", boss, 64f, FontStyles.Normal, Kit.Cream);
        bossFace.fontSharedMaterial = Kit.FontOutline;
        SetRect(bossFace.rectTransform, Center, Center, Center, new Vector2(0f, 26f), new Vector2(200f, 100f));
        boss.gameObject.SetActive(false);

        // Oyuncunun penasi: alt-orta (basparmak bolgesinin ustu). Gorseli magazada secilen penaya gore.
        var player = CreateRect("PlayerOrb", world);
        SetRect(player, BottomCenter, BottomCenter, Center, new Vector2(0f, PlayerY), new Vector2(112f, 112f));
        // Bulundugun tel: topun ustunden yukari dogru saydamlasan sicak bir isik seridi (top hangi telde, hemen anlasilsin).
        var laneBeam = CreateRect("LaneBeam", player);
        SetRect(laneBeam, Center, Center, TopCenter, new Vector2(0f, -20f), new Vector2(64f, 1500f));
        laneBeam.localScale = new Vector3(1f, -1f, 1f); // ters cevrili golge: topun yaninda dolu, yukari dogru solar
        AddImage(laneBeam, LeaplineGuitarArt.ShadeSprite, new Color(1f, 0.55f, 0.3f, 0.28f));
        // Penanin altinda yumusak koyu golge: acik sapta da kaybolmaz.
        var orbOutline = CreateRect("PickShadow", player);
        SetRect(orbOutline, Center, Center, Center, new Vector2(0f, -10f), new Vector2(150f, 150f));
        AddImage(orbOutline, glowSprite, new Color(0.2f, 0.1f, 0.06f, 0.55f));
        var magnetAura = CreateRect("MagnetAura", player);
        SetRect(magnetAura, Center, Center, Center, Vector2.zero, new Vector2(420f, 420f));
        var magnetAuraImage = AddImage(magnetAura, glowSprite, new Color(Violet.r, Violet.g, Violet.b, 0.35f));
        var playerGlow = CreateRect("PlayerGlow", player);
        SetRect(playerGlow, Center, Center, Center, Vector2.zero, new Vector2(300f, 300f));
        var playerGlowImage = AddImage(playerGlow, glowSprite, new Color(Mint.r, Mint.g, Mint.b, 0.4f));
        playerGlow.gameObject.AddComponent<TitleBreathe>();
        var shieldRing = CreateRect("ShieldRing", player);
        SetRect(shieldRing, Center, Center, Center, Vector2.zero, new Vector2(176f, 176f));
        var shieldRingImage = AddImage(shieldRing, ringSprite, Mint);
        var playerCore = CreateRect("PlayerCore", player);
        Stretch(playerCore, 0f);
        var playerCoreImage = AddImage(playerCore, circleSprite, Mint);
        AddSkinView(player.gameObject, playerCoreImage, playerGlowImage, 0.4f, -1);
        var orb = player.gameObject.AddComponent<PlayerOrb>();
        var orbSo = new SerializedObject(orb);
        orbSo.FindProperty("lanes").objectReferenceValue = lanes;
        orbSo.FindProperty("core").objectReferenceValue = playerCoreImage;
        orbSo.FindProperty("shieldRing").objectReferenceValue = shieldRingImage;
        orbSo.FindProperty("magnetAura").objectReferenceValue = magnetAuraImage;
        orbSo.ApplyModifiedPropertiesWithoutUndo();

        // Parcacik katmani: pistin ve topun ustunde
        var fxLayer = CreateRect("FxLayer", canvas);
        Stretch(fxLayer, 0f);

        // Kaydirma alani: tam ekran, gorunmez. HUD ve paneller ustte oldugu icin butonlar calisir.
        var swipeArea = CreateRect("SwipeArea", canvas);
        Stretch(swipeArea, 0f);
        swipeArea.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        var swipe = swipeArea.gameObject.AddComponent<SwipeInput>();
        var swipeSo = new SerializedObject(swipe);
        swipeSo.FindProperty("player").objectReferenceValue = orb;
        swipeSo.ApplyModifiedPropertiesWithoutUndo();

        // HUD (oyun acilirken fade ile belirir)
        var hudRoot = CreateRect("Hud", canvas);
        Stretch(hudRoot, 0f);
        AddSafeArea(hudRoot, SafeAreaShift.Mode.Stretch);
        var hudGroup = hudRoot.gameObject.AddComponent<CanvasGroup>();
        var hud = hudRoot.gameObject.AddComponent<GameHud>();

        var sparkPill = CreateSparkPill("SparkCounter", hudRoot, 52f, out TextMeshProUGUI sparkText, out _);
        SetRect(sparkPill, TopLeft, TopLeft, TopLeft, new Vector2(40f, -50f), new Vector2(260f, 100f));

        var scoreText = CreateText("ScoreText", "0", hudRoot, 96f, FontStyles.Normal, Kit.Cream);
        scoreText.fontSharedMaterial = Kit.FontOutline;
        SetRect(scoreText.rectTransform, TopCenter, TopCenter, Center, new Vector2(0f, -104f), new Vector2(420f, 124f));
        var timer = CreateText("TimerText", "0:00", hudRoot, 38f, FontStyles.Normal, Kit.Muted);
        SetRect(timer.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -166f), new Vector2(300f, 54f));

        var heartRow = CreateRect("Hearts", hudRoot);
        SetRect(heartRow, TopLeft, TopLeft, TopLeft, new Vector2(46f, -168f), new Vector2(240f, 70f));
        var hearts = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var heart = CreateRect($"Heart{i + 1}", heartRow);
            SetRect(heart, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * 74f, 0f), new Vector2(68f, 68f));
            hearts[i] = AddImage(heart, Kit.IconHeart, Color.white);
        }

        var comboText = CreateText("ComboText", "x2", hudRoot, 66f, FontStyles.Normal, Kit.Gold);
        comboText.fontSharedMaterial = Kit.FontOutline;
        comboText.alignment = TextAlignmentOptions.MidlineLeft;
        SetRect(comboText.rectTransform, TopLeft, TopLeft, new Vector2(0f, 0.5f), new Vector2(300f, -208f), new Vector2(200f, 84f));

        // Sag ustte, duraklat butonunun altinda: aktif guclendirmelerin kutulari (yan yana, saga yasli).
        var powerRow = CreateRect("PowerBadges", hudRoot);
        SetRect(powerRow, TopRight, TopRight, TopRight, new Vector2(-34f, -172f), new Vector2(340f, 190f));
        var powerLayout = powerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        powerLayout.childAlignment = TextAnchor.UpperRight;
        powerLayout.spacing = 14f;
        powerLayout.childControlWidth = powerLayout.childControlHeight = false;
        powerLayout.childForceExpandWidth = powerLayout.childForceExpandHeight = false;
        var shieldBadge = CreatePowerBadge(powerRow, "ShieldBadge", Kit.PowerShield, Mint, "SHIELD");
        var magnetBadge = CreatePowerBadge(powerRow, "MagnetBadge", Kit.PowerMagnet, Violet, "7s");

        var pauseButton = CreateIconButton("PauseButton", hudRoot, Kit.ButtonDark, Kit.IconPause, 112f, 74f);
        SetRect((RectTransform)pauseButton.transform, TopRight, TopRight, TopRight, new Vector2(-40f, -44f), new Vector2(112f, 112f));

        var bottomHint = CreateText("SwipeHintText", "<   SWIPE   >", hudRoot, 40f, FontStyles.Normal, new Color(Kit.Cream.r, Kit.Cream.g, Kit.Cream.b, 0.85f));
        bottomHint.fontSharedMaterial = Kit.FontOutline;
        bottomHint.characterSpacing = 6f;
        SetRect(bottomHint.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 50f), new Vector2(700f, 60f));

        // REGULAR hedef cubugu: hedef kelimesi (SPARKS / SURVIVE ...), ilerleme (12 / 40) ve dolan cubuk.
        var goalRoot = CreateRect("GoalBar", hudRoot);
        SetRect(goalRoot, TopCenter, TopCenter, TopCenter, new Vector2(0f, -300f), new Vector2(600f, 122f));
        AddSliced(goalRoot, Kit.Inset, Color.white, 1.4f);
        var goalTitle = CreateText("GoalTitleText", "SONG", goalRoot, 36f, FontStyles.Normal, Kit.Gold);
        goalTitle.alignment = TextAlignmentOptions.MidlineLeft;
        SetRect(goalTitle.rectTransform, TopLeft, TopLeft, TopLeft, new Vector2(32f, -12f), new Vector2(320f, 54f));
        var goalText = CreateText("GoalProgressText", "0 / 10", goalRoot, 42f, FontStyles.Normal, Kit.Cream);
        goalText.fontSharedMaterial = Kit.FontOutline;
        goalText.alignment = TextAlignmentOptions.MidlineRight;
        SetRect(goalText.rectTransform, TopRight, TopRight, TopRight, new Vector2(-32f, -10f), new Vector2(260f, 58f));
        var goalTrack = CreateRect("GoalBarTrack", goalRoot);
        SetRect(goalTrack, new Vector2(0f, 0f), new Vector2(1f, 0f), BottomCenter, new Vector2(0f, 20f), new Vector2(-64f, 30f));
        AddImage(goalTrack, barFillSprite, new Color(0f, 0f, 0f, 0.45f));
        var goalFillRect = CreateRect("GoalBarFill", goalTrack);
        Stretch(goalFillRect, 4f);
        var goalFill = AddImage(goalFillRect, barFillSprite, Kit.Hex("#A2EC5E"));
        goalFill.type = Image.Type.Filled;
        goalFill.fillMethod = Image.FillMethod.Horizontal;
        goalFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        goalFill.fillAmount = 0f;
        goalRoot.gameObject.SetActive(false);

        var hudSo = new SerializedObject(hud);
        hudSo.FindProperty("group").objectReferenceValue = hudGroup;
        hudSo.FindProperty("scoreText").objectReferenceValue = scoreText;
        hudSo.FindProperty("sparkText").objectReferenceValue = sparkText;
        hudSo.FindProperty("sparkCounter").objectReferenceValue = sparkPill;
        hudSo.FindProperty("sparkCounterBackground").objectReferenceValue = null; // hap koyu; renk flasi yerine punch yeter
        hudSo.FindProperty("timerText").objectReferenceValue = timer;
        hudSo.FindProperty("comboText").objectReferenceValue = comboText;
        hudSo.FindProperty("magnetBar").objectReferenceValue = null;
        hudSo.FindProperty("magnetBadge").objectReferenceValue = magnetBadge;
        hudSo.FindProperty("shieldBadge").objectReferenceValue = shieldBadge;
        SetObjects(hudSo.FindProperty("hearts"), hearts);
        hudSo.FindProperty("goalRoot").objectReferenceValue = goalRoot;
        hudSo.FindProperty("goalTitle").objectReferenceValue = goalTitle;
        hudSo.FindProperty("goalText").objectReferenceValue = goalText;
        hudSo.FindProperty("goalFill").objectReferenceValue = goalFill;
        hudSo.FindProperty("timerColor").colorValue = Kit.Muted;
        hudSo.FindProperty("timerWarningColor").colorValue = Kit.Hex("#FF6E7A");
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        // Sayim, ipucu ve bildirim yazilari (ekranin ortasi)
        var countdown = CreateText("CountdownText", "3", canvas, 260f, FontStyles.Normal, Kit.Cream);
        countdown.fontSharedMaterial = Kit.FontOutline;
        SetRect(countdown.rectTransform, Center, Center, Center, new Vector2(0f, 220f), new Vector2(800f, 340f));

        var hint = CreateRect("HintGroup", canvas);
        SetRect(hint, Center, Center, Center, new Vector2(0f, -90f), new Vector2(1000f, 300f));
        var hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        hintGroup.blocksRaycasts = false;
        var hintSwipe = CreateText("HintSwipeText", "SWIPE LEFT / RIGHT", hint, 64f, FontStyles.Normal, Kit.Cream);
        hintSwipe.fontSharedMaterial = Kit.FontOutline;
        SetRect(hintSwipe.rectTransform, TopCenter, TopCenter, TopCenter, Vector2.zero, new Vector2(1000f, 84f));
        var hintKeys = CreateText("HintKeysText", "PC:  A / D  or  ARROW KEYS", hint, 38f, FontStyles.Normal, Kit.Muted);
        SetRect(hintKeys.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -92f), new Vector2(1000f, 60f));
        var hintGoal = CreateText("HintGoalText", "GRAB NOTES  -  AVOID BROKEN STRINGS", hint, 42f, FontStyles.Normal, Kit.Gold);
        hintGoal.fontSharedMaterial = Kit.FontOutline;
        AutoSize(hintGoal, 26f);
        SetRect(hintGoal.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -170f), new Vector2(1000f, 130f));

        var banner = CreateText("BannerText", "SPEED UP!", canvas, 104f, FontStyles.Normal, Kit.Gold);
        banner.fontSharedMaterial = Kit.FontOutline;
        AutoSize(banner, 56f);
        SetRect(banner.rectTransform, Center, Center, Center, new Vector2(0f, 360f), new Vector2(1020f, 150f));

        var manager = new GameObject("GameManager");

        // Pause paneli
        var pausePanel = CreatePanel(canvas, "PausePanel", new Vector2(0.1f, 0.33f), new Vector2(0.9f, 0.67f), out RectTransform pauseWindow);
        AddRibbon(pauseWindow, "PausedRibbon", "PAUSED", new Vector2(0f, 34f), 600f, out _, out _);
        var resumeButton = CreateButton("ResumeButton", "RESUME", pauseWindow, Kit.ButtonGreen, 62f);
        PlaceInWindow(resumeButton, -130f, 580f);
        var pauseSettingsButton = CreateButton("PauseSettingsButton", "SETTINGS", pauseWindow, Kit.ButtonPurple, 54f);
        PlaceInWindow(pauseSettingsButton, -290f, 580f);
        var pauseMenuButton = CreateButton("PauseMainMenuButton", "MAIN MENU", pauseWindow, Kit.ButtonDark, 54f);
        PlaceInWindow(pauseMenuButton, -450f, 580f);

        // Settings paneli (Pause ustunde acilir)
        var settings = CreateSettingsPanel(canvas, manager);

        // Sonuc paneli: ustte 3 yildiz (REGULAR), seritte baslik, skor, kazanilan kivilcim, butonlar.
        var resultPanel = CreatePanel(canvas, "ResultPanel", new Vector2(0.07f, 0.15f), new Vector2(0.93f, 0.8f), out RectTransform resultWindow);
        var starRow = CreateRect("ResultStarRow", resultWindow);
        SetRect(starRow, TopCenter, TopCenter, Center, new Vector2(0f, 186f), new Vector2(560f, 210f));
        var resultStars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            bool middle = i == 1;
            var star = CreateRect($"ResultStar{i + 1}", starRow);
            SetRect(star, Center, Center, Center, new Vector2((i - 1) * 172f, middle ? 18f : -14f), middle ? new Vector2(196f, 196f) : new Vector2(152f, 152f));
            star.localEulerAngles = new Vector3(0f, 0f, (1 - i) * 14f);
            resultStars[i] = AddImage(star, Kit.IconStarEmpty, Color.white);
        }
        starRow.gameObject.SetActive(false);

        AddRibbon(resultWindow, "ResultRibbon", "GAME OVER", new Vector2(0f, 34f), 800f, out TextMeshProUGUI resultTitle, out _);
        var resultInfo = CreateText("ResultInfoText", "", resultWindow, 34f, FontStyles.Normal, Kit.Muted);
        AutoSize(resultInfo, 22f);
        SetRect(resultInfo.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -114f), new Vector2(840f, 52f));
        var resultScore = CreateText("ResultScoreText", "0", resultWindow, 104f, FontStyles.Normal, Kit.Gold);
        resultScore.fontSharedMaterial = Kit.FontOutline;
        var resultMascot = CreateResultMascot(resultWindow, -162f, 446f, resultScore);
        var resultNewBest = CreateText("ResultNewBestText", "NEW BEST!", resultWindow, 58f, FontStyles.Normal, Kit.Hex("#A2EC5E"));
        resultNewBest.fontSharedMaterial = Kit.FontOutline;
        SetRect(resultNewBest.rectTransform, TopCenter, TopCenter, Center, new Vector2(0f, -656f), new Vector2(760f, 80f));
        var resultStats = CreateText("ResultStatsText", "BEST 0    TIME 0:00", resultWindow, 40f, FontStyles.Normal, Kit.Cream);
        AutoSize(resultStats, 26f);
        SetRect(resultStats.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -702f), new Vector2(840f, 58f));

        // Kazanilan kivilcim satiri: ikon + "+37     TOTAL 412" (yazi uzadikca ortada kalir)
        var sparkRow = CreateRect("ResultSparksRow", resultWindow);
        SetRect(sparkRow, TopCenter, TopCenter, TopCenter, new Vector2(0f, -772f), new Vector2(860f, 74f));
        var rowLayout = sparkRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.spacing = 16f;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = false;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        var rowIcon = CreateRect("ResultSparkIcon", sparkRow);
        rowIcon.sizeDelta = new Vector2(66f, 66f);
        AddImage(rowIcon, Kit.IconGem, Color.white);
        var rowIconLayout = rowIcon.gameObject.AddComponent<LayoutElement>();
        rowIconLayout.minWidth = 66f;
        rowIconLayout.preferredWidth = 66f;
        var resultSparks = CreateText("ResultSparksText", "+0     TOTAL 0", sparkRow, 46f, FontStyles.Normal, Kit.Gold);
        resultSparks.fontSharedMaterial = Kit.FontOutline;
        resultSparks.rectTransform.sizeDelta = new Vector2(0f, 74f);

        // Butonlar: [TEKRAR] [NEXT] yan yana (NEXT gizlenince TEKRAR ortaya kayar), altta MAIN MENU.
        var buttonRow = CreateRect("ResultButtonRow", resultWindow);
        SetRect(buttonRow, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 214f), new Vector2(860f, 156f));
        var buttonLayout = buttonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        buttonLayout.childAlignment = TextAnchor.MiddleCenter;
        buttonLayout.spacing = 24f;
        buttonLayout.childControlWidth = true;
        buttonLayout.childControlHeight = true;
        buttonLayout.childForceExpandWidth = false;
        buttonLayout.childForceExpandHeight = false;
        var restartButton = CreateButton("RestartButton", "PLAY AGAIN", buttonRow, Kit.ButtonPurple, 50f);
        SetLayoutSize(restartButton, 400f, 156f);
        var nextButton = CreateButton("NextButton", "NEXT", buttonRow, Kit.ButtonGreen, 64f);
        SetLayoutSize(nextButton, 400f, 156f);
        nextButton.gameObject.SetActive(false);
        var resultMenuButton = CreateButton("ResultMainMenuButton", "MAIN MENU", resultWindow, Kit.ButtonDark, 46f);
        SetRect((RectTransform)resultMenuButton.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 56f), new Vector2(480f, 132f));

        // 50. bolum: piyano sinematigi (en ustte, ekrani kaplar; dokununca atlanir).
        var pianoFinale = CreatePianoFinale(canvas);

        // GameManager baglantilari
        var game = manager.AddComponent<GameManager>();
        var gameSo = new SerializedObject(game);
        gameSo.FindProperty("player").objectReferenceValue = orb;
        gameSo.FindProperty("lanes").objectReferenceValue = lanes;
        gameSo.FindProperty("neck").objectReferenceValue = neck;
        gameSo.FindProperty("world").objectReferenceValue = world;
        gameSo.FindProperty("track").objectReferenceValue = track;
        gameSo.FindProperty("fxLayer").objectReferenceValue = fxLayer;
        gameSo.FindProperty("sparkTemplate").objectReferenceValue = sparkTemplate;
        gameSo.FindProperty("barrierTemplate").objectReferenceValue = barrierTemplate;
        gameSo.FindProperty("warningTemplate").objectReferenceValue = warningTemplate;
        gameSo.FindProperty("shieldTemplate").objectReferenceValue = shieldTemplate;
        gameSo.FindProperty("magnetTemplate").objectReferenceValue = magnetTemplate;
        gameSo.FindProperty("goldTemplate").objectReferenceValue = goldTemplate;
        gameSo.FindProperty("sourTemplate").objectReferenceValue = sourTemplate;
        gameSo.FindProperty("finishTemplate").objectReferenceValue = finishTemplate;
        gameSo.FindProperty("chaserShadow").objectReferenceValue = chaser;
        gameSo.FindProperty("bossRoot").objectReferenceValue = boss;
        gameSo.FindProperty("pianoFinale").objectReferenceValue = pianoFinale;
        gameSo.FindProperty("hammerTemplate").objectReferenceValue = hammerTemplate;
        gameSo.FindProperty("hud").objectReferenceValue = hud;
        gameSo.FindProperty("burstSprite").objectReferenceValue = barFillSprite;
        gameSo.FindProperty("darkShade").objectReferenceValue = darkShade.gameObject;
        gameSo.FindProperty("countdownText").objectReferenceValue = countdown;
        gameSo.FindProperty("hintGroup").objectReferenceValue = hintGroup;
        gameSo.FindProperty("hintGoalText").objectReferenceValue = hintGoal;
        gameSo.FindProperty("bannerText").objectReferenceValue = banner;
        gameSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        gameSo.FindProperty("settingsPanel").objectReferenceValue = settings.Panel;
        gameSo.FindProperty("resultPanel").objectReferenceValue = resultPanel;
        gameSo.FindProperty("resultTitle").objectReferenceValue = resultTitle;
        gameSo.FindProperty("resultScore").objectReferenceValue = resultScore;
        gameSo.FindProperty("resultNewBest").objectReferenceValue = resultNewBest;
        gameSo.FindProperty("resultStats").objectReferenceValue = resultStats;
        gameSo.FindProperty("resultSparks").objectReferenceValue = resultSparks;
        gameSo.FindProperty("resultInfo").objectReferenceValue = resultInfo;
        gameSo.FindProperty("resultStarRow").objectReferenceValue = starRow.gameObject;
        SetObjects(gameSo.FindProperty("resultStars"), resultStars);
        gameSo.FindProperty("starFull").objectReferenceValue = Kit.IconStar;
        gameSo.FindProperty("starEmpty").objectReferenceValue = Kit.IconStarEmpty;
        gameSo.FindProperty("nextButton").objectReferenceValue = nextButton.gameObject;
        gameSo.FindProperty("restartLabel").objectReferenceValue = restartButton.GetComponentInChildren<TextMeshProUGUI>();
        gameSo.FindProperty("resultMascot").objectReferenceValue = resultMascot;
        gameSo.FindProperty("sparkColor").colorValue = Spark;
        gameSo.FindProperty("hitColor").colorValue = Pink;
        gameSo.FindProperty("mintColor").colorValue = Mint;
        gameSo.FindProperty("magnetColor").colorValue = Violet;
        gameSo.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(pauseButton.onClick, new UnityAction(game.Pause));
        UnityEventTools.AddPersistentListener(resumeButton.onClick, new UnityAction(game.Resume));
        UnityEventTools.AddPersistentListener(pauseSettingsButton.onClick, new UnityAction(game.OpenSettings));
        UnityEventTools.AddPersistentListener(pauseMenuButton.onClick, new UnityAction(game.GoToMainMenu));
        UnityEventTools.AddPersistentListener(settings.BackButton.onClick, new UnityAction(settings.Panel.Hide));
        UnityEventTools.AddPersistentListener(restartButton.onClick, new UnityAction(game.Restart));
        UnityEventTools.AddPersistentListener(nextButton.onClick, new UnityAction(game.NextLevel));
        UnityEventTools.AddPersistentListener(resultMenuButton.onClick, new UnityAction(game.GoToMainMenu));

        pausePanel.gameObject.SetActive(false);
        settings.Panel.gameObject.SetActive(false);
        resultPanel.gameObject.SetActive(false);

        EditorSceneManager.SaveScene(scene, GamePath);
    }

    // Sonuc kartindaki ROKO: koyu cerceveli bir "portre kutusu"nun sol tarafinda durur, govdesi
    // kutunun alt kenarina oturur (kesik gorunmez, cerceve icinde bilerek kesilmis olur).
    // Kutunun altinda yumusak golge, sag tarafinda SKOR yazisi ve buyuk skor sayisi.
    private static ResultMascot CreateResultMascot(RectTransform window, float top, float height, TextMeshProUGUI score)
    {
        var shadow = CreateRect("ResultHeroShadow", window);
        SetRect(shadow, new Vector2(0f, 1f), new Vector2(1f, 1f), TopCenter, new Vector2(0f, top - 18f), new Vector2(-20f, height + 20f));
        AddImage(shadow, glowSprite, new Color(0.12f, 0.06f, 0.03f, 0.55f)).raycastTarget = false;

        var box = CreateRect("ResultHeroBox", window);
        SetRect(box, new Vector2(0f, 1f), new Vector2(1f, 1f), TopCenter, new Vector2(0f, top), new Vector2(-80f, height));
        AddSliced(box, Kit.Inset, Color.white, 1.4f);
        box.gameObject.AddComponent<RectMask2D>();

        float size = height - 24f;
        var glow = CreateRect("ResultMascotGlow", box);
        SetRect(glow, new Vector2(0f, 0f), new Vector2(0f, 0f), Center, new Vector2(size * 0.55f, size * 0.5f), new Vector2(size * 1.3f, size * 1.3f));
        var glowImage = AddImage(glow, glowSprite, new Color(1f, 0.82f, 0.35f, 0.5f));
        glowImage.raycastTarget = false;
        var face = CreateRect("ResultMascot", box);
        SetRect(face, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(size * 0.55f, 0f), new Vector2(size, size));
        var image = AddImage(face, Kit.MascotHappy, Color.white);
        image.preserveAspect = true;
        image.raycastTarget = false;

        // Sag yarida skor: ustte kucuk "SCORE", altinda buyuk sayi.
        var caption = CreateText("ResultScoreCaption", "SCORE", box, 40f, FontStyles.Normal, Kit.Muted);
        SetRect(caption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), Center, new Vector2(-20f, 62f), new Vector2(-20f, 56f));
        score.rectTransform.SetParent(box, false);
        SetRect(score.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), Center, new Vector2(-20f, -14f), new Vector2(-20f, 120f));
        AutoSize(score, 48f);

        var mascot = face.gameObject.AddComponent<ResultMascot>();
        var so = new SerializedObject(mascot);
        so.FindProperty("happy").objectReferenceValue = Kit.MascotHappy;
        so.FindProperty("sad").objectReferenceValue = Kit.MascotSad;
        so.FindProperty("glow").objectReferenceValue = glowImage;
        so.ApplyModifiedPropertiesWithoutUndo();
        return mascot;
    }

    // Layout grubu icindeki butonun boyu.
    private static void SetLayoutSize(Button button, float width, float height)
    {
        var layout = button.gameObject.AddComponent<LayoutElement>();
        layout.minWidth = width;
        layout.preferredWidth = width;
        layout.minHeight = height;
        layout.preferredHeight = height;
    }

    // Nota sablonu: arkada renkli hale (NoteGlow) + nota (NoteCore). Beyaz nota oyunda tel rengine boyanir.
    private static RectTransform CreateNoteTemplate(Transform track, string name, Sprite sprite, Color glowColor, float size)
    {
        var note = CreateRect(name, track);
        SetRect(note, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(size, size));
        var glow = CreateRect("NoteGlow", note);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(size * 2.2f, size * 2.2f));
        AddImage(glow, glowSprite, new Color(glowColor.r, glowColor.g, glowColor.b, 0.4f));
        var core = CreateRect("NoteCore", note);
        Stretch(core, 0f);
        AddImage(core, sprite, Color.white);
        return note;
    }

    // Sarkinin sonu: pistin enine parlayan altin cizgi + "FINAL CHORD".
    private static RectTransform CreateFinishTemplate(Transform track)
    {
        var finish = CreateRect("FinishTemplate", track);
        SetRect(finish, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(1000f, 40f));
        var glow = CreateRect("FinishGlow", finish);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(1100f, 260f));
        AddImage(glow, glowSprite, new Color(Spark.r, Spark.g, Spark.b, 0.45f));
        var bar = CreateRect("FinishBar", finish);
        Stretch(bar, 0f);
        AddImage(bar, barFillSprite, Spark);
        var label = CreateText("FinishText", "FINAL CHORD", finish, 58f, FontStyles.Normal, Kit.Cream);
        label.fontSharedMaterial = Kit.FontOutline;
        SetRect(label.rectTransform, Center, Center, Center, new Vector2(0f, 70f), new Vector2(700f, 90f));
        return finish;
    }

    // Kopuk tel: seridin teli burada kopmus. Tepeden inen tel kivrilarak biter, alttan gelen de oyle (ters).
    // Kivrimin ucunda pembe bir kor parlar, arkada cok hafif pembe bir hale. Telin kendisindeki bosluk
    // LaneField'da acilir (GameManager her kare engelin yerini bildirir); bu sablon sadece kopuk uclari cizer.
    private static RectTransform CreateBrokenStringTemplate(Transform track)
    {
        var root = CreateRect("BarrierTemplate", track);
        SetRect(root, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(227f, BrokenGap));

        var halo = CreateRect("BrokenHalo", root);
        SetRect(halo, Center, Center, Center, Vector2.zero, new Vector2(230f, BrokenGap + 110f));
        var haloImage = AddImage(halo, glowSprite, new Color(Pink.r, Pink.g, Pink.b, 0.26f));

        var ends = new RectTransform[2];
        var wires = new Image[2];
        var tips = new Image[2];
        Vector2 tip = LeaplineGuitarArt.BrokenTip;
        for (int side = 0; side < 2; side++)
        {
            string label = side == 0 ? "Top" : "Bottom";
            var anchor = new Vector2(0.5f, side == 0 ? 1f : 0f);
            var end = CreateRect($"{label}End", root);
            SetRect(end, anchor, anchor, TopCenter, Vector2.zero, new Vector2(BrokenEndSize, BrokenEndSize));
            if (side == 1) end.localEulerAngles = new Vector3(0f, 0f, 180f);
            wires[side] = AddImage(end, LeaplineGuitarArt.BrokenEndSprite, Soft);

            var tipGlow = CreateRect($"{label}TipGlow", end);
            SetRect(tipGlow, tip, tip, Center, Vector2.zero, new Vector2(58f, 58f));
            tips[side] = AddImage(tipGlow, glowSprite, new Color(Pink.r, Pink.g, Pink.b, 0.75f));
            var tipCore = CreateRect($"{label}TipCore", end);
            SetRect(tipCore, tip, tip, Center, Vector2.zero, new Vector2(11f, 11f));
            AddImage(tipCore, circleSprite, Hex("#FFD3E6"));
            ends[side] = end;
        }

        var broken = root.gameObject.AddComponent<BrokenString>();
        var so = new SerializedObject(broken);
        so.FindProperty("topEnd").objectReferenceValue = ends[0];
        so.FindProperty("bottomEnd").objectReferenceValue = ends[1];
        SetObjects(so.FindProperty("wires"), wires);
        SetObjects(so.FindProperty("tips"), tips);
        so.FindProperty("halo").objectReferenceValue = haloImage;
        so.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    // Piyano tokmagi: kopuk tel yerine (50. bolum). Altinda tele dusen golge, arkasinda altin hale.
    private static RectTransform CreateHammerTemplate(Transform track)
    {
        var root = CreateRect("HammerTemplate", track);
        SetRect(root, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(227f, BrokenGap));
        var halo = CreateRect("HammerHalo", root);
        SetRect(halo, Center, Center, Center, Vector2.zero, new Vector2(300f, BrokenGap + 80f));
        AddImage(halo, glowSprite, new Color(Spark.r, Spark.g, Spark.b, 0.22f));
        var shadow = CreateRect("HammerShadow", root);
        Stretch(shadow, 0f);
        shadow.anchoredPosition = new Vector2(10f, -14f);
        AddImage(shadow, Kit.PianoHammer, new Color(0f, 0f, 0f, 0.45f));
        var head = CreateRect("HammerHead", root);
        Stretch(head, 0f);
        AddImage(head, Kit.PianoHammer, Color.white);
        return root;
    }

    // Sinematik: siyah perde, spot isigi, ortada kuyruklu piyano (govde + ic + kapak), baslik ve beyaz parlama.
    private static PianoFinale CreatePianoFinale(Transform canvas)
    {
        var root = CreateRect("PianoFinale", canvas);
        Stretch(root, 0f);
        var curtain = AddImage(root, null, new Color(0.02f, 0.015f, 0.04f, 1f));
        curtain.raycastTarget = true;
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var skip = root.gameObject.AddComponent<Button>();
        skip.transition = Selectable.Transition.None;

        var spot = CreateRect("Spotlight", root);
        SetRect(spot, Center, Center, Center, new Vector2(0f, 40f), new Vector2(1500f, 1500f));
        var spotImage = AddImage(spot, glowSprite, new Color(1f, 0.85f, 0.5f, 0f));

        var piano = CreateRect("Piano", root);
        SetRect(piano, Center, Center, new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(680f, 1024f));
        var body = CreateRect("PianoBody", piano);
        Stretch(body, 0f);
        AddImage(body, Kit.PianoBody, Color.white);
        var inside = CreateRect("PianoInside", piano);
        Stretch(inside, 0f);
        AddImage(inside, Kit.PianoInterior, Color.white);
        var lid = CreateRect("PianoLid", piano);
        Stretch(lid, 0f);
        lid.pivot = new Vector2(24f / 340f, 0.5f);
        AddImage(lid, Kit.PianoLid, Color.white);

        var title = CreateText("FinaleTitle", "GRAND FINALE", root, 120f, FontStyles.Normal, Kit.Gold);
        title.fontSharedMaterial = Kit.FontOutline;
        SetRect(title.rectTransform, TopCenter, TopCenter, Center, new Vector2(0f, -250f), new Vector2(1000f, 150f));
        var subtitle = CreateText("FinaleSubtitle", "THE PIANO", root, 70f, FontStyles.Normal, Kit.Cream);
        subtitle.fontSharedMaterial = Kit.FontOutline;
        subtitle.characterSpacing = 14f;
        SetRect(subtitle.rectTransform, TopCenter, TopCenter, Center, new Vector2(0f, -370f), new Vector2(1000f, 100f));
        var skipText = CreateText("SkipText", "TAP TO SKIP", root, 40f, FontStyles.Normal, Kit.Muted);
        skipText.characterSpacing = 8f;
        SetRect(skipText.rectTransform, BottomCenter, BottomCenter, Center, new Vector2(0f, 140f), new Vector2(800f, 70f));

        var flash = CreateRect("Flash", root);
        Stretch(flash, 0f);
        var flashImage = AddImage(flash, null, new Color(1f, 0.97f, 0.88f, 0f));

        var finale = root.gameObject.AddComponent<PianoFinale>();
        var so = new SerializedObject(finale);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("piano").objectReferenceValue = piano;
        so.FindProperty("lid").objectReferenceValue = lid;
        so.FindProperty("spotlight").objectReferenceValue = spotImage;
        so.FindProperty("flash").objectReferenceValue = flashImage;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("subtitle").objectReferenceValue = subtitle;
        so.FindProperty("skipText").objectReferenceValue = skipText;
        so.FindProperty("skipButton").objectReferenceValue = skip;
        so.FindProperty("interiorTexture").objectReferenceValue = LeaplineGuitarArt.PianoNeckTexture;
        so.FindProperty("keyboardSprite").objectReferenceValue = LeaplineGuitarArt.PianoKeysSprite;
        so.ApplyModifiedPropertiesWithoutUndo();
        root.gameObject.SetActive(false);
        return finale;
    }

    private static void SetObjects(SerializedProperty array, Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    // Kopuk tel uyarisi: seridin tepesinde pembe daire icinde "!" (GameManager sakin bir nabizla atar).
    private static RectTransform CreateWarningTemplate(Transform track)
    {
        var root = CreateRect("WarningTemplate", track);
        SetRect(root, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(46f, 46f));
        var glow = CreateRect("WarningGlow", root);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(140f, 140f));
        AddImage(glow, glowSprite, new Color(Pink.r, Pink.g, Pink.b, 0.35f));
        var core = CreateRect("WarningCore", root);
        Stretch(core, 0f);
        AddImage(core, circleSprite, Pink);
        var label = CreateText("WarningLabel", "!", core, 38f, FontStyles.Bold, Night);
        Stretch(label.rectTransform, 0f);
        return root;
    }

    // Guclendirme: cizilmis simge (kalkan / miknatis), yoksa renkli daire + harf (S = Shield, M = Magnet).
    private static RectTransform CreatePowerUpTemplate(Transform track, string name, string letter, Color color, Sprite icon = null)
    {
        var item = CreateRect(name, track);
        SetRect(item, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(84f, 84f));
        var glow = CreateRect(name.Replace("Template", "Glow"), item);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(200f, 200f));
        AddImage(glow, glowSprite, new Color(1f, 0.9f, 0.7f, 0.22f));
        if (icon != null)
        {
            glow.gameObject.AddComponent<TitleBreathe>();
            var pic = CreateRect(name.Replace("Template", "Icon"), item);
            SetRect(pic, Center, Center, Center, Vector2.zero, new Vector2(120f, 120f));
            AddImage(pic, icon, Color.white).preserveAspect = true;
            return item;
        }
        glow.gameObject.AddComponent<TitleBreathe>();
        var core = CreateRect(name.Replace("Template", "Core"), item);
        Stretch(core, 0f);
        AddImage(core, circleSprite, color);
        var label = CreateText(name.Replace("Template", "Letter"), letter, core, 52f, FontStyles.Bold, Night);
        Stretch(label.rectTransform, 0f);
        return item;
    }

    // Tam ekran koyu karartma + ortada altin cerceveli pencere. PanelAnimator ile fade + pop acilir.
    private static PanelAnimator CreatePanel(Transform canvas, string name, Vector2 anchorMin, Vector2 anchorMax, out RectTransform window)
    {
        var panel = CreateRect(name, canvas);
        Stretch(panel, 0f);
        panel.gameObject.AddComponent<Image>().color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, 0.8f);

        window = CreateRect(name.Replace("Panel", "Window"), panel);
        window.anchorMin = anchorMin;
        window.anchorMax = anchorMax;
        window.offsetMin = Vector2.zero;
        window.offsetMax = Vector2.zero;
        var windowImage = window.gameObject.AddComponent<Image>();
        windowImage.sprite = Kit.Frame;
        windowImage.type = Image.Type.Sliced;

        var animator = panel.gameObject.AddComponent<PanelAnimator>();
        var so = new SerializedObject(animator);
        so.FindProperty("window").objectReferenceValue = window;
        so.ApplyModifiedPropertiesWithoutUndo();
        return animator;
    }

    private static void PlaceInWindow(Button button, float y, float width)
    {
        SetRect((RectTransform)button.transform, TopCenter, TopCenter, TopCenter, new Vector2(0f, y), new Vector2(width, 140f));
    }

    private struct SettingsRefs
    {
        public PanelAnimator Panel;
        public Button BackButton;
        public Button QuitButton;
        public Button AccountButton; // sadece ana menude
    }

    // Settings paneli: ses, muzik, kalite + Back (ana menude yaninda Quit). SettingsMenu scripti manager objesine eklenir.
    private static SettingsRefs CreateSettingsPanel(Transform canvas, GameObject manager, bool withQuit = false)
    {
        // Ana menude bir satir daha var (HESAP): pencere biraz daha uzun.
        var panel = withQuit
            ? CreatePanel(canvas, "SettingsPanel", new Vector2(0.06f, 0.15f), new Vector2(0.94f, 0.85f), out RectTransform window)
            : CreatePanel(canvas, "SettingsPanel", new Vector2(0.06f, 0.2f), new Vector2(0.94f, 0.8f), out window);
        AddRibbon(window, "SettingsRibbon", "SETTINGS", new Vector2(0f, 34f), 660f, out _, out _);

        var musicSwitch = CreateSwitch(window, -150f, "MusicSwitch", "MUSIC");
        var sfxSwitch = CreateSwitch(window, -300f, "SfxSwitch", "SOUND FX");
        var vibrationSwitch = CreateSwitch(window, -450f, "VibrationSwitch", "VIBRATION");
        CreateRowLabel("QualityLabel", "GRAPHICS", window, -600f);
        var qualityButton = CreateButton("QualityButton", "HIGH", window, Kit.ButtonGold, 42f);
        SetRect((RectTransform)qualityButton.transform, TopRight, TopRight, TopRight, new Vector2(-84f, -598f), new Vector2(420f, 110f));
        CreateRowLabel("LanguageLabel", "LANGUAGE", window, -750f);
        var languageButton = CreateButton("LanguageButton", "ENGLISH", window, Kit.ButtonBlue, 42f);
        SetRect((RectTransform)languageButton.transform, TopRight, TopRight, TopRight, new Vector2(-84f, -748f), new Vector2(420f, 110f));

        Button accountButton = null;
        if (withQuit)
        {
            CreateRowLabel("AccountLabel", "ACCOUNT", window, -900f);
            accountButton = CreateButton("AccountButton", "CLOUD SAVE", window, Kit.ButtonBlue, 42f);
            SetRect((RectTransform)accountButton.transform, TopRight, TopRight, TopRight, new Vector2(-84f, -898f), new Vector2(420f, 110f));
        }

        var backButton = CreateButton("BackButton", "BACK", window, Kit.ButtonGreen, 58f);
        var backRect = (RectTransform)backButton.transform;
        Button quitButton = null;
        if (withQuit)
        {
            SetRect(backRect, BottomCenter, BottomCenter, BottomCenter, new Vector2(-198f, 56f), new Vector2(370f, 140f));
            quitButton = CreateButton("QuitButton", "QUIT", window, Kit.ButtonRed, 58f);
            SetRect((RectTransform)quitButton.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(198f, 56f), new Vector2(370f, 140f));
        }
        else
        {
            SetRect(backRect, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 56f), new Vector2(440f, 140f));
        }

        var settingsMenu = manager.AddComponent<SettingsMenu>();
        var settingsSo = new SerializedObject(settingsMenu);
        settingsSo.FindProperty("musicSwitch").objectReferenceValue = musicSwitch;
        settingsSo.FindProperty("sfxSwitch").objectReferenceValue = sfxSwitch;
        settingsSo.FindProperty("vibrationSwitch").objectReferenceValue = vibrationSwitch;
        settingsSo.FindProperty("qualityButton").objectReferenceValue = qualityButton;
        settingsSo.FindProperty("qualityText").objectReferenceValue = qualityButton.GetComponentInChildren<TextMeshProUGUI>();
        settingsSo.FindProperty("languageButton").objectReferenceValue = languageButton;
        settingsSo.FindProperty("languageText").objectReferenceValue = languageButton.GetComponentInChildren<TextMeshProUGUI>();
        settingsSo.ApplyModifiedPropertiesWithoutUndo();

        return new SettingsRefs { Panel = panel, BackButton = backButton, QuitButton = quitButton, AccountButton = accountButton };
    }

    // ------------------------------------------------------------ SETTINGS CONTROLS

    private static DefaultControls.Resources UiResources()
    {
        return new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };
    }

    // Ayar satiri: tum genislikte gomulu kutu + solda kalin etiket. Kontrol sagda durur.
    private static void CreateRowLabel(string name, string text, Transform parent, float y)
    {
        var box = CreateRect(name.Replace("Label", "Row"), parent);
        SetRect(box, new Vector2(0f, 1f), new Vector2(1f, 1f), TopCenter, new Vector2(0f, y + 16f), new Vector2(-90f, 122f));
        AddSliced(box, Kit.Inset, Color.white, 1.3f);

        var label = CreateText(name, text, parent, 46f, FontStyles.Normal, Kit.Cream);
        label.fontSharedMaterial = Kit.FontOutline;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        SetRect(label.rectTransform, TopLeft, TopLeft, TopLeft, new Vector2(80f, y), new Vector2(330f, 90f));
    }

    private static void StyleDropdownText(TMP_Text text, float size)
    {
        if (Kit.Font != null)
        {
            text.font = Kit.Font;
            text.fontSharedMaterial = Kit.FontSoft;
        }
        text.enableAutoSizing = false;
        text.fontSize = size;
        text.fontStyle = FontStyles.Normal;
        text.color = Kit.Cream;
        text.alignment = TextAlignmentOptions.MidlineLeft;
    }

    // Ac/kapa satiri: solda etiket, sagda "ACIK/KAPALI" yazisi ve kayan topuzlu hap dugme.
    private static ToggleSwitch CreateSwitch(Transform window, float y, string name, string label)
    {
        CreateRowLabel(name + "Label", label, window, y);
        var root = CreateRect(name, window);
        SetRect(root, TopRight, TopRight, TopRight, new Vector2(-84f, y + 4f), new Vector2(420f, 110f));
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        var button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;

        var state = CreateText(name + "State", "ON", root, 40f, FontStyles.Normal, Kit.Cream);
        state.fontSharedMaterial = Kit.FontOutline;
        state.alignment = TextAlignmentOptions.MidlineRight;
        SetRect(state.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(170f, 80f));

        var track = CreateRect(name + "Track", root);
        SetRect(track, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(220f, 100f));
        var trackImage = AddImage(track, Kit.SwitchTrack, Color.white);
        trackImage.type = Image.Type.Sliced;
        trackImage.raycastTarget = false;
        var knob = CreateRect(name + "Knob", track);
        SetRect(knob, Center, Center, Center, new Vector2(56f, 0f), new Vector2(92f, 92f));
        AddImage(knob, Kit.SwitchKnob, Color.white).raycastTarget = false;

        var toggle = root.gameObject.AddComponent<ToggleSwitch>();
        var so = new SerializedObject(toggle);
        so.FindProperty("track").objectReferenceValue = trackImage;
        so.FindProperty("knob").objectReferenceValue = knob;
        so.FindProperty("stateText").objectReferenceValue = state;
        so.FindProperty("knobTravel").floatValue = 56f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return toggle;
    }

    private static Slider CreateVolumeSlider(Transform window, float y, string name, string label)
    {
        CreateRowLabel(name + "Label", label, window, y);
        GameObject go = DefaultControls.CreateSlider(UiResources());
        go.name = name;
        Parent(go, window);
        var rt = (RectTransform)go.transform;
        SetRect(rt, TopRight, TopRight, TopRight, new Vector2(-84f, y - 21f), new Vector2(420f, 48f));

        var background = go.transform.Find("Background").GetComponent<Image>();
        background.sprite = Kit.Inset;
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 2.6f;
        background.color = Color.white;
        var fill = go.transform.Find("Fill Area/Fill").GetComponent<Image>();
        fill.sprite = barFillSprite;
        fill.type = Image.Type.Simple;
        fill.color = Kit.Gold;
        var handleArea = (RectTransform)go.transform.Find("Handle Slide Area");
        handleArea.offsetMin = new Vector2(26f, 0f);
        handleArea.offsetMax = new Vector2(-26f, 0f);
        var handle = (RectTransform)handleArea.Find("Handle");
        handle.sizeDelta = new Vector2(70f, 22f);
        var handleImage = handle.GetComponent<Image>();
        handleImage.sprite = Kit.Round;
        handleImage.color = Color.white;

        var slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;
        return slider;
    }

    private static TMP_Dropdown CreateQualityDropdown(Transform window, float y)
    {
        CreateRowLabel("QualityLabel", "QUALITY", window, y);
        var ui = UiResources();
        var tmpResources = new TMP_DefaultControls.Resources
        {
            standard = ui.standard,
            background = ui.background,
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = ui.knob,
            checkmark = ui.checkmark,
            dropdown = ui.dropdown,
            mask = ui.mask,
        };
        GameObject go = TMP_DefaultControls.CreateDropdown(tmpResources);
        go.name = "QualityDropdown";
        Parent(go, window);
        var rt = (RectTransform)go.transform;
        SetRect(rt, TopRight, TopRight, TopRight, new Vector2(-84f, y - 2f), new Vector2(420f, 94f));

        // UI paketi: koyu buton zemini, krem yazi, altin ok.
        var background = go.GetComponent<Image>();
        background.sprite = Kit.ButtonDark;
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 1.6f;
        background.color = Color.white;

        var dropdown = go.GetComponent<TMP_Dropdown>();
        StyleDropdownText(dropdown.captionText, 42f);
        dropdown.captionText.rectTransform.offsetMin = new Vector2(30f, 8f);
        dropdown.captionText.rectTransform.offsetMax = new Vector2(-70f, 0f);
        StyleDropdownText(dropdown.itemText, 40f);

        var arrow = (RectTransform)go.transform.Find("Arrow");
        arrow.sizeDelta = new Vector2(46f, 46f);
        arrow.anchoredPosition = new Vector2(-38f, 4f);
        arrow.GetComponent<Image>().color = Kit.Gold;

        dropdown.template.sizeDelta = new Vector2(0f, 340f);
        var templateImage = dropdown.template.GetComponent<Image>();
        templateImage.sprite = Kit.Inset;
        templateImage.type = Image.Type.Sliced;
        templateImage.pixelsPerUnitMultiplier = 1.3f;
        templateImage.color = Color.white;

        var content = (RectTransform)dropdown.template.Find("Viewport/Content");
        content.sizeDelta = new Vector2(0f, 84f);
        var item = (RectTransform)content.Find("Item");
        item.sizeDelta = new Vector2(0f, 84f);
        item.Find("Item Background").GetComponent<Image>().color = Color.white; // renk Toggle.colors ile verilir
        item.Find("Item Checkmark").GetComponent<Image>().color = Kit.Gold;
        var itemToggle = item.GetComponent<Toggle>();
        var itemColors = itemToggle.colors;
        itemColors.normalColor = new Color(1f, 1f, 1f, 0f);
        itemColors.highlightedColor = new Color(Kit.Violet.r, Kit.Violet.g, Kit.Violet.b, 0.45f);
        itemColors.selectedColor = new Color(Kit.Violet.r, Kit.Violet.g, Kit.Violet.b, 0.3f);
        itemColors.pressedColor = Kit.Violet;
        itemToggle.colors = itemColors;
        return dropdown;
    }

    // ------------------------------------------------------------ SHARED BUILDERS

    private static void CreateCamera()
    {
        var cameraGo = new GameObject("MainCamera");
        cameraGo.tag = "MainCamera";
        var cam = cameraGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Night;
        cam.orthographic = true;
        cameraGo.transform.position = new Vector3(0f, 0f, -10f);
        cameraGo.AddComponent<AudioListener>();
    }

    // Centikli telefonlar: eleman guvenli alana itilir (SafeAreaShift).
    private static void AddSafeArea(Component target, SafeAreaShift.Mode mode)
    {
        target.gameObject.AddComponent<SafeAreaShift>().SetMode(mode);
    }

    private static Transform CreateCanvas(string name)
    {
        var canvasGo = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.layer = LayerMask.NameToLayer("UI");
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
        // iPad gibi genis ekranlarda yukseklige oturur (AdaptiveCanvas).
        canvasGo.AddComponent<AdaptiveCanvas>();
        return canvasGo.transform;
    }

    private static void CreateEventSystem()
    {
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        // Modul eklenince varsayilan UI aksiyonlarini kendisi baglar; AssignDefaultActions'i
        // ayni build icinde ikinci kez cagirmak InvalidOperationException veriyor.
        eventSystem.AddComponent<InputSystemUIInputModule>();
    }

    private static void CreateBackground(Transform canvas)
    {
        var background = CreateRect("BackgroundImage", canvas);
        Stretch(background, 0f);
        var image = background.gameObject.AddComponent<Image>();
        image.sprite = backgroundSprite;
        image.raycastTarget = false;
        var fitter = background.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = backgroundSprite != null ? backgroundSprite.rect.width / backgroundSprite.rect.height : 9f / 16f;
    }

    // Gitar: ortada dikey sap (RawImage, dokusu asagi akar) ve ekranin altinda govde.
    // GuitarNeck secili gitari uygular; sahnede ilk gitar (MAPLE) gorunur.
    private static GuitarNeck CreateGuitarNeck(Transform parent, float idleSpeed)
    {
        var library = AssetDatabase.LoadAssetAtPath<GuitarLibrary>(LeaplineGuitarArt.LibraryPath);
        GuitarDesign design = library != null ? library.Get(0) : null;

        var root = CreateRect("Guitar", parent);
        Stretch(root, 0f);

        var neckRect = CreateRect("Neck", root);
        SetStripe(neckRect, 0f, LeaplineGuitarArt.NeckWidth);
        var neckImage = neckRect.gameObject.AddComponent<RawImage>();
        neckImage.raycastTarget = false;
        if (design != null) neckImage.texture = design.neckTexture;
        neckImage.uvRect = new Rect(0f, 0f, 1f, 1920f / LeaplineGuitarArt.NeckPeriod);

        var bodyRect = CreateRect("Body", root);
        SetRect(bodyRect, BottomCenter, BottomCenter, BottomCenter, Vector2.zero, new Vector2(1080f, LeaplineGuitarArt.BodyHeight));
        var bodyImage = AddImage(bodyRect, design != null ? design.bodySprite : null, Color.white);

        var neck = root.gameObject.AddComponent<GuitarNeck>();
        var so = new SerializedObject(neck);
        so.FindProperty("neck").objectReferenceValue = neckImage;
        so.FindProperty("body").objectReferenceValue = bodyImage;
        so.FindProperty("idleSpeed").floatValue = idleSpeed;
        so.ApplyModifiedPropertiesWithoutUndo();
        return neck;
    }

    // Ustten asagi saydamlasan koyu golge: baslik, skor ve HUD gitarin ustunde rahat okunur.
    private static void CreateTopShade(Transform parent, float height)
    {
        var shade = CreateRect("TopShade", parent);
        SetRect(shade, new Vector2(0f, 1f), new Vector2(1f, 1f), TopCenter, Vector2.zero, new Vector2(0f, height));
        // Yumusak kakao tonu (eski neredeyse siyah golge yerine): acik sapta tatli bir gecis, yazilar yine okunur.
        AddImage(shade, LeaplineGuitarArt.ShadeSprite, new Color(0.29f, 0.18f, 0.12f, 0.62f));
    }

    private static void SetStripe(RectTransform rt, float x, float width)
    {
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = Center;
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(width, 0f);
    }

    // Menudeki top: ortadaki seritte durur ve secili topu (skin) gosterir.
    // Etrafindaki gorunmez genis alan dokunmayi yakalar (hareketli kucuk bir hedefe dokunmak zor olmasin).
    private static RectTransform CreateMenuOrb(Transform canvas, float yFromTop, out Button button)
    {
        var orb = CreateRect("Orb", canvas);
        SetRect(orb, TopCenter, TopCenter, Center, new Vector2(0f, yFromTop), new Vector2(104f, 104f));
        var glow = CreateRect("OrbGlow", orb);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(300f, 300f));
        var glowImage = AddImage(glow, glowSprite, new Color(Mint.r, Mint.g, Mint.b, 0.4f));
        glow.gameObject.AddComponent<TitleBreathe>();
        var core = CreateRect("OrbCore", orb);
        Stretch(core, 0f);
        var coreImage = AddImage(core, circleSprite, Mint);
        AddSkinView(orb.gameObject, coreImage, glowImage, 0.4f, -1);

        var hit = CreateRect("OrbHitArea", orb);
        SetRect(hit, Center, Center, Center, Vector2.zero, new Vector2(280f, 280f));
        hit.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        button = hit.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        return orb;
    }

    // Guclendirme kutusu: koyu cerceve, sure halkasi (dolan), ortada ikon, altta yazi.
    private static PowerBadge CreatePowerBadge(Transform parent, string name, Sprite iconSprite, Color fallback, string text)
    {
        var root = CreateRect(name, parent);
        root.sizeDelta = new Vector2(156f, 188f);
        AddSliced(root, Kit.Inset, Color.white, 1.4f);
        var track = CreateRect("RingTrack", root);
        SetRect(track, TopCenter, TopCenter, Center, new Vector2(0f, -74f), new Vector2(128f, 128f));
        AddImage(track, ringSprite, new Color(0f, 0f, 0f, 0.4f));
        var ringRect = CreateRect("Ring", root);
        SetRect(ringRect, TopCenter, TopCenter, Center, new Vector2(0f, -74f), new Vector2(128f, 128f));
        var ring = AddImage(ringRect, ringSprite, Kit.Gold);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.fillClockwise = false;
        ring.fillAmount = 1f;
        var icon = CreateRect("Icon", root);
        SetRect(icon, TopCenter, TopCenter, Center, new Vector2(0f, -74f), new Vector2(92f, 92f));
        AddImage(icon, iconSprite != null ? iconSprite : circleSprite, iconSprite != null ? Color.white : fallback);
        var label = CreateText("Label", text, root, 34f, FontStyles.Normal, Kit.Cream);
        label.fontSharedMaterial = Kit.FontOutline;
        SetRect(label.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 8f), new Vector2(150f, 44f));

        var badge = root.gameObject.AddComponent<PowerBadge>();
        var so = new SerializedObject(badge);
        so.FindProperty("ring").objectReferenceValue = ring;
        so.FindProperty("icon").objectReferenceValue = icon;
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("ringColor").colorValue = Kit.Gold;
        so.FindProperty("lowColor").colorValue = Kit.Hex("#FF6E7A");
        so.ApplyModifiedPropertiesWithoutUndo();
        root.gameObject.SetActive(false);
        return badge;
    }

    private static SkinView AddSkinView(GameObject go, Image core, Image glow, float glowAlpha, int skinIndex)
    {
        var view = go.AddComponent<SkinView>();
        var so = new SerializedObject(view);
        so.FindProperty("core").objectReferenceValue = core;
        so.FindProperty("glow").objectReferenceValue = glow;
        so.FindProperty("glowAlpha").floatValue = glowAlpha;
        so.FindProperty("skinIndex").intValue = skinIndex;
        so.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    // Kivilcim sayaci: oyun ici HUD ve menudeki kasa ayni gorunur (koyu hap, mucevher ikonu, altin sayi).
    private static RectTransform CreateSparkPill(string name, Transform parent, float fontSize, out TextMeshProUGUI text, out Image background)
    {
        var pill = CreateWalletPill(name, parent, fontSize, out text);
        background = pill.GetComponent<Image>();
        return pill;
    }

    // Teller: tek bir GuitarString sablonu. LaneField bundan 1-6 tel uretir (kalinlik, renk, sarim tele gore).
    // buildOnStart > 0 ise sahne acilinca o kadar tel kurulur (menude 3).
    private static LaneField CreateLaneField(Transform parent, int buildOnStart)
    {
        var root = CreateRect("Strings", parent);
        Stretch(root, 0f);
        var template = CreateRect("StringTemplate", root);
        SetStripe(template, 0f, 40f);
        // Kendi Graphic sinifimiz CanvasRenderer'i kendiliginden eklemiyor: o olmadan hicbir sey cizilmez.
        template.gameObject.AddComponent<CanvasRenderer>();
        var view = template.gameObject.AddComponent<GuitarString>();
        view.raycastTarget = false;
        var viewSo = new SerializedObject(view);
        viewSo.FindProperty("texture").objectReferenceValue = LeaplineGuitarArt.PlainTexture;
        viewSo.ApplyModifiedPropertiesWithoutUndo();

        var field = root.gameObject.AddComponent<LaneField>();
        var so = new SerializedObject(field);
        so.FindProperty("stringTemplate").objectReferenceValue = view;
        so.FindProperty("woundTexture").objectReferenceValue = LeaplineGuitarArt.WoundTexture;
        so.FindProperty("plainTexture").objectReferenceValue = LeaplineGuitarArt.PlainTexture;
        so.FindProperty("buildOnStart").intValue = buildOnStart;
        so.ApplyModifiedPropertiesWithoutUndo();
        return field;
    }

    private class ShopButtons
    {
        public Button[] Orbs;
        public Button[] Guitars;
        public Button[] Tabs;
        public StoreItems Store;
    }

    // Top karti: suzulen top onizlemesi (SkinView).
    private static ShopCard CreateOrbCard(Transform page, int index, Vector2 position, out Button button)
    {
        var card = CreateShopCard(page, $"OrbCard{index + 1}", position, out button, out RectTransform body);
        var preview = CreateRect("Preview", body);
        SetRect(preview, TopCenter, TopCenter, Center, new Vector2(0f, -92f), new Vector2(124f, 124f));
        var glow = CreateRect("PreviewGlow", preview);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(230f, 230f));
        var glowImage = AddImage(glow, glowSprite, new Color(Mint.r, Mint.g, Mint.b, 0.35f));
        var core = CreateRect("PreviewCore", preview);
        Stretch(core, 0f);
        var coreImage = AddImage(core, circleSprite, Mint);
        var view = AddSkinView(preview.gameObject, coreImage, glowImage, 0.35f, index);

        var so = new SerializedObject(card);
        so.FindProperty("previewRoot").objectReferenceValue = preview;
        so.FindProperty("orbPreview").objectReferenceValue = view;
        so.ApplyModifiedPropertiesWithoutUndo();
        return card;
    }

    // Gitar karti: yatay mini gitar resmi.
    private static ShopCard CreateGuitarCard(Transform page, int index, GuitarDesign design, Vector2 position, out Button button)
    {
        var card = CreateShopCard(page, $"GuitarCard{index + 1}", position, out button, out RectTransform body);
        var preview = CreateRect("Preview", body);
        SetRect(preview, TopCenter, TopCenter, Center, new Vector2(0f, -88f), new Vector2(288f, 144f));
        var image = AddImage(preview, design != null ? design.previewSprite : null, Color.white);
        image.preserveAspect = true;

        var so = new SerializedObject(card);
        so.FindProperty("previewRoot").objectReferenceValue = preview;
        so.FindProperty("guitarPreview").objectReferenceValue = image;
        so.ApplyModifiedPropertiesWithoutUndo();
        return card;
    }

    // Kart iskeleti: kok obje (sallanir) > Body (buton, punch) > isim, durum/fiyat. Onizlemeyi cagiran ekler.
    private static ShopCard CreateShopCard(Transform page, string name, Vector2 position, out Button button, out RectTransform body)
    {
        var slot = CreateRect(name, page);
        SetRect(slot, TopCenter, TopCenter, TopCenter, position, new Vector2(410f, 280f));

        body = CreateRect("Body", slot);
        Stretch(body, 0f);
        var background = body.gameObject.AddComponent<Image>();
        background.sprite = Kit.Tile;
        background.type = Image.Type.Sliced;
        // Secili kartin cevresi yesil yanar (ShopCard rengini ayarlar).
        var outline = body.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0f);
        outline.effectDistance = new Vector2(3f, -3f);
        button = body.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        body.gameObject.AddComponent<ButtonPunch>();

        var nameText = CreateText("NameText", "ITEM", body, 42f, FontStyles.Normal, Kit.Cream);
        nameText.fontSharedMaterial = Kit.FontOutline;
        SetRect(nameText.rectTransform, TopCenter, TopCenter, Center, new Vector2(0f, -186f), new Vector2(380f, 58f));
        var status = CreateText("StatusText", "SELECT", body, 38f, FontStyles.Normal, Kit.Cream);
        status.fontSharedMaterial = Kit.FontOutline;
        SetRect(status.rectTransform, TopCenter, TopCenter, Center, new Vector2(0f, -238f), new Vector2(300f, 52f));
        var icon = CreateRect("PriceIcon", body);
        SetRect(icon, TopCenter, TopCenter, Center, new Vector2(-54f, -238f), new Vector2(46f, 46f));
        AddImage(icon, Kit.IconGem, Color.white);

        var card = slot.gameObject.AddComponent<ShopCard>();
        var so = new SerializedObject(card);
        so.FindProperty("nameText").objectReferenceValue = nameText;
        so.FindProperty("statusText").objectReferenceValue = status;
        so.FindProperty("priceIcon").objectReferenceValue = icon.gameObject;
        so.FindProperty("outline").objectReferenceValue = outline;
        so.FindProperty("equippedColor").colorValue = Kit.Hex("#A2EC5E");
        so.FindProperty("selectColor").colorValue = Kit.Cream;
        so.FindProperty("priceColor").colorValue = Kit.Gold;
        so.FindProperty("lockedColor").colorValue = new Color(Kit.Gold.r, Kit.Gold.g, Kit.Gold.b, 0.45f);
        so.ApplyModifiedPropertiesWithoutUndo();
        return card;
    }

    private static Image AddImage(RectTransform rt, Sprite sprite, Color color)
    {
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // UI paketi butonu: renkli 9-slice buton (yesil, altin, mavi, kirmizi, mor, koyu) + kalin konturlu krem yazi.
    private static Button CreateButton(string name, string label, Transform parent, Sprite style, float fontSize = 56f)
    {
        var rt = CreateRect(name, parent);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = style;
        image.type = Image.Type.Sliced;

        var button = rt.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        rt.gameObject.AddComponent<ButtonPunch>();

        var text = CreateText(name.Replace("Button", "Label"), label, rt, fontSize, FontStyles.Normal, Kit.Cream);
        text.fontSharedMaterial = Kit.FontOutline;
        AutoSize(text, Mathf.Min(26f, fontSize));
        Stretch(text.rectTransform, 0f);
        // Butonun yuzu alttaki dudagin ustunde: yazi yuzun ortasinda dursun.
        text.rectTransform.offsetMin = new Vector2(26f, 14f);
        text.rectTransform.offsetMax = new Vector2(-26f, -6f);
        return button;
    }

    // Tum yazilar UI paketinin yazi tipiyle (Lilita One, yumusak ince kontur). Kalin kontur isteyen
    // basliklar ve butonlar fontSharedMaterial = Kit.FontOutline yapar.
    private static TextMeshProUGUI CreateText(string name, string text, Transform parent, float size, FontStyles style, Color color)
    {
        var rt = CreateRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (Kit.Font != null)
        {
            tmp.font = Kit.Font;
            tmp.fontSharedMaterial = Kit.FontSoft;
            style &= ~FontStyles.Bold; // yazi tipi zaten kalin; sahte bold harfleri birbirine yapistirir
        }
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        // Ingilizce yazi Strings.txt'te varsa secili dile cevrilir.
        if (Loc.Has(text)) rt.gameObject.AddComponent<LocText>().SetKey(text);
        return tmp;
    }

    // ------------------------------------------------------------ SPRITES + IMPORT SETTINGS

    private static void PrepareSprites()
    {
        Directory.CreateDirectory("Assets/Art/UI");
        if (!File.Exists(BackgroundPath)) WriteGradient(BackgroundPath);
        if (!File.Exists(ButtonSpritePath)) WriteRoundedRect(ButtonSpritePath, 128, 40);
        if (!File.Exists(PanelSpritePath)) WriteRoundedRect(PanelSpritePath, 128, 28);
        if (!File.Exists(BarFillPath)) WriteSolid(BarFillPath, 8);
        if (!File.Exists(GlowSpritePath)) WriteGlow(GlowSpritePath, 128);
        if (!File.Exists(CircleSpritePath)) WriteRoundedRect(CircleSpritePath, 64, 32);
        if (!File.Exists(HeartSpritePath)) WriteHeart(HeartSpritePath, 64);
        if (!File.Exists(RingSpritePath)) WriteRing(RingSpritePath, 128, 9f);
        if (!File.Exists(DiamondSpritePath)) WriteShape(DiamondSpritePath, 128, (x, y) => Mathf.Abs(x) + Mathf.Abs(y) <= 0.96f);
        if (!File.Exists(SquareSpritePath)) WriteRoundedRect(SquareSpritePath, 128, 30);
        if (!File.Exists(HexSpritePath)) { var hex = PolygonPoints(6, 0.97f, 0f); WriteShape(HexSpritePath, 128, (x, y) => InsidePolygon(hex, x, y)); }
        if (!File.Exists(StarSpritePath)) { var star = PolygonPoints(5, 0.98f, 0.45f); WriteShape(StarSpritePath, 128, (x, y) => InsidePolygon(star, x, y)); }
        AssetDatabase.Refresh();

        backgroundSprite = ConfigureSprite(BackgroundPath, 512, Vector4.zero);
        glowSprite = ConfigureSprite(GlowSpritePath, 128, Vector4.zero);
        circleSprite = ConfigureSprite(CircleSpritePath, 64, Vector4.zero);
        buttonSprite = ConfigureSprite(ButtonSpritePath, 128, new Vector4(48f, 48f, 48f, 48f));
        panelSprite = ConfigureSprite(PanelSpritePath, 128, new Vector4(36f, 36f, 36f, 36f));
        barFillSprite = ConfigureSprite(BarFillPath, 32, Vector4.zero);
        heartSprite = ConfigureSprite(HeartSpritePath, 64, Vector4.zero);
        ringSprite = ConfigureSprite(RingSpritePath, 128, Vector4.zero);
        diamondSprite = ConfigureSprite(DiamondSpritePath, 128, Vector4.zero);
        squareSprite = ConfigureSprite(SquareSpritePath, 128, Vector4.zero);
        hexSprite = ConfigureSprite(HexSpritePath, 128, Vector4.zero);
        starSprite = ConfigureSprite(StarSpritePath, 128, Vector4.zero);
    }

    // ------------------------------------------------------------ MAGAZA (SKIN LIBRARY)

    // Magazadaki 6 pena (boyali gorseller, Assets/Art/Painted/UI_Pick_*). Renk alani arkadaki isigin rengidir.
    private static void BuildSkinLibrary()
    {
        Directory.CreateDirectory("Assets/Resources");
        var library = AssetDatabase.LoadAssetAtPath<SkinLibrary>(SkinLibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<SkinLibrary>();
            AssetDatabase.CreateAsset(library, SkinLibraryPath);
        }

        library.skins = new[]
        {
            new SkinData { name = "CORAL", price = 0, sprite = Kit.PlayerPicks[0], color = Hex("#E8573C"), fullColor = true }, // bej sapta hemen gorunen mercan
            new SkinData { name = "MINT", price = 40, sprite = Kit.PlayerPicks[1], color = Hex("#58F6E1"), fullColor = true },
            new SkinData { name = "FROST", price = 80, sprite = Kit.PlayerPicks[2], color = Hex("#BFF6FF"), fullColor = true },
            new SkinData { name = "TORTOISE", price = 150, sprite = Kit.PlayerPicks[3], color = Hex("#FF8A3D"), fullColor = true },
            new SkinData { name = "VOLT", price = 250, sprite = Kit.PlayerPicks[4], color = Hex("#A66BFF"), fullColor = true },
            new SkinData { name = "PEARL", price = 400, sprite = Kit.PlayerPicks[5], color = Color.white, rainbow = true, fullColor = true },
        };
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }

    // Top sekilleri: [-1, 1] araliginda "icinde mi" testi, 4x4 ornekleme ile yumusak kenar.
    private static void WriteShape(string path, int size, System.Func<float, float, bool> inside)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int s = 0; s < 16; s++)
                {
                    float fx = (x + (s % 4 + 0.5f) / 4f) / size * 2f - 1f;
                    float fy = (y + (s / 4 + 0.5f) / 4f) / size * 2f - 1f;
                    if (inside(fx, fy)) hits++;
                }
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, hits / 16f));
            }
        }
        SavePng(texture, path);
    }

    // Duzgun cokgen ya da yildiz koseleri (ilk kose tepede).
    private static Vector2[] PolygonPoints(int points, float outer, float inner)
    {
        bool star = inner > 0f;
        int count = star ? points * 2 : points;
        var result = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float angle = Mathf.PI / 2f + i * Mathf.PI * 2f / count;
            float radius = star && i % 2 == 1 ? inner : outer;
            result[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        return result;
    }

    private static bool InsidePolygon(Vector2[] polygon, float x, float y)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            Vector2 a = polygon[i], b = polygon[j];
            if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) inside = !inside;
        }
        return inside;
    }

    // Ince halka (kalkan gorseli). Kenarlar yumusak.
    private static void WriteRing(string path, int size, float thickness)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size / 2f;
        float outer = half - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                float alpha = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - (outer - thickness) + 0.5f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        SavePng(texture, path);
    }

    // Kalp sekli: (x^2 + y^2 - 1)^3 - x^2 y^3 <= 0, kenarlari 4x ornekleme ile yumusatilir.
    private static void WriteHeart(string path, int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int inside = 0;
                for (int s = 0; s < 4; s++)
                {
                    float fx = ((x + 0.25f + (s % 2) * 0.5f) / size - 0.5f) * 2.6f;
                    float fy = ((y + 0.25f + (s / 2) * 0.5f) / size - 0.45f) * 2.6f;
                    float a = fx * fx + fy * fy - 1f;
                    if (a * a * a - fx * fx * fy * fy * fy <= 0f) inside++;
                }
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, inside / 4f));
            }
        }
        SavePng(texture, path);
    }

    // Max Size resmin kendi boyutundan buyuk olmasin: 256'lik ikon 256, 1024'luk arka plan 1024 (ust sinir maxSize).
    public static int FitMaxSize(TextureImporter importer, int maxSize)
    {
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        int size = 32;
        while (size < Mathf.Max(width, height) && size < 8192) size *= 2;
        return Mathf.Min(size, maxSize);
    }

    // Texture Type = Sprite, mipmap kapali, mantikli Max Size, 9-slice border.
    private static Sprite ConfigureSprite(string path, int maxSize, Vector4 border)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = LeaplineSceneBuilder.FitMaxSize(importer, maxSize);
        importer.spriteBorder = border;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void WriteRoundedRect(string path, int size, int radius)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = Mathf.Clamp(px, radius, size - radius);
                float cy = Mathf.Clamp(py, radius, size - radius);
                float distance = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        SavePng(texture, path);
    }

    private static void WriteSolid(string path, int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, Color.white);
        SavePng(texture, path);
    }

    // Merkezden disari yumusakca solan beyaz daire (glow icin, Image rengiyle boyanir).
    private static void WriteGlow(string path, int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - d), 2f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        SavePng(texture, path);
    }

    private static void WriteGradient(string path)
    {
        const int size = 512;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color top = new Color(0.42f, 0.17f, 0.1f);
        Color bottom = new Color(0.1f, 0.04f, 0.02f);
        for (int y = 0; y < size; y++)
        {
            float t = y / (size - 1f);
            for (int x = 0; x < size; x++)
            {
                float dx = (x / (size - 1f) - 0.5f) * 2f;
                float dy = (t - 0.5f) * 2f;
                float vignette = 1f - 0.45f * Mathf.Clamp01((dx * dx + dy * dy) / 2f);
                Color color = Color.Lerp(bottom, top, t) * vignette;
                color.a = 1f;
                texture.SetPixel(x, y, color);
            }
        }
        SavePng(texture, path);
    }

    private static void SavePng(Texture2D texture, string path)
    {
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
    }

    // ------------------------------------------------------------ BUILD ORDER

    private static void SetBuildOrder()
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        // Ilk sahne ZINGAMES intro videosu, sonra yukleme ekrani.
        if (File.Exists(IntroPath)) scenes.Add(new EditorBuildSettingsScene(IntroPath, true));
        scenes.AddRange(new[]
        {
            new EditorBuildSettingsScene(SplashPath, true),
            new EditorBuildSettingsScene(MainMenuPath, true),
        });
        if (File.Exists(GamePath)) scenes.Add(new EditorBuildSettingsScene(GamePath, true));
        if (File.Exists(PuzzlePath)) scenes.Add(new EditorBuildSettingsScene(PuzzlePath, true));
        if (File.Exists(StageShowPath)) scenes.Add(new EditorBuildSettingsScene(StageShowPath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // Settings'teki kalite menusu en az 2 secenek gostersin: URP sablonundaki "Mobile" seviyesi
    // PC'de kapaliydi. Iki seviyeyi de her platformda acar ve Low / High diye adlandirir.
    private static void ConfigureQualityLevels()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
        if (assets.Length == 0) return;

        var so = new SerializedObject(assets[0]);
        var levels = so.FindProperty("m_QualitySettings");
        if (levels == null || levels.arraySize < 2) return;

        string[] names = { "Low", "High" };
        for (int i = 0; i < 2; i++)
        {
            var level = levels.GetArrayElementAtIndex(i);
            level.FindPropertyRelative("name").stringValue = names[i];
            level.FindPropertyRelative("excludedTargetPlatforms").ClearArray();
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------ RECT HELPERS

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = new Vector2(1f, 1f);
    private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
    private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
    private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Parent(GameObject go, Transform parent)
    {
        go.transform.SetParent(parent, false);
        foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = LayerMask.NameToLayer("UI");
    }

    private static void Stretch(RectTransform rt, float padding)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = Center;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }
}
