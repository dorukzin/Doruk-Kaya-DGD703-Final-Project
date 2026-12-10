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

// Tools > LEAPLINE > Build Splash + Main Menu
// Splash ve MainMenu sahnelerini, UI sprite'larini (9-slice dahil) ve Build sirasini otomatik kurar.
// Dikey (portrait) mobil: referans cozunurluk 1080x1920, Match = 0 (genislik).
public static class LeaplineSceneBuilder
{
    private const string GameTitle = "LEAPLINE";
    private const string Tagline = "tap. leap. glow.";

    private const string SplashPath = "Assets/Scenes/Splash.unity";
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string GamePath = "Assets/Scenes/Game.unity";

    private const string BackgroundPath = "Assets/Art/UI/UI_Background_Gradient.png";
    private const string ButtonSpritePath = "Assets/Art/UI/UI_Button_Rounded.png";
    private const string PanelSpritePath = "Assets/Art/UI/UI_Panel_Rounded.png";
    private const string BarFillPath = "Assets/Art/UI/UI_Bar_Fill.png";
    private const string GlowSpritePath = "Assets/Art/UI/UI_Glow_Soft.png";
    private const string CircleSpritePath = "Assets/Art/UI/UI_Circle.png";
    private const string HeartSpritePath = "Assets/Art/UI/UI_Heart.png";
    private const string RingSpritePath = "Assets/Art/UI/UI_Ring.png";
    private const string TitleGlowMaterialPath = "Assets/Fonts/TitleGlow.mat";

    // Serit x konumlari (1080 genislikte 3 serit), Figma hi-fi ile ayni.
    private const float LaneSpacing = 270f;

    // Style guide paleti (menude kullanilanlar). Oyun ici: Pink #FF4F9A (can/tehlike), Spark #FFD23F (kivilcim/skor).
    private static readonly Color Night = Hex("#0B0D1F");
    private static readonly Color Panel = Hex("#1C2147");
    private static readonly Color Mint = Hex("#2EF2D0");
    private static readonly Color Soft = Hex("#F5F7FF");
    private static readonly Color Spark = Hex("#FFD23F");
    private static readonly Color Pink = Hex("#FF4F99");
    private static readonly Color Violet = Hex("#9B7BFF");

    private static Sprite buttonSprite;
    private static Sprite panelSprite;
    private static Sprite barFillSprite;
    private static Sprite backgroundSprite;
    private static Sprite glowSprite;
    private static Sprite circleSprite;
    private static Sprite heartSprite;
    private static Sprite ringSprite;

    [MenuItem("Tools/LEAPLINE/Build All Scenes")]
    public static void BuildAll()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro gerekli",
                "Once Window > TextMeshPro > Import TMP Essential Resources yap, sonra tekrar dene.", "Tamam");
            return;
        }
        if (!EditorUtility.DisplayDialog("LEAPLINE",
                "Splash.unity, MainMenu.unity ve Game.unity bastan kurulacak (varsa uzerine yazilir). Devam?", "Evet", "Hayir"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        titleGlow = null;
        PrepareSprites();
        LeaplineAudioBuilder.BuildAudio();
        BuildSplash();
        BuildMainMenu();
        BuildGame();
        SetBuildOrder();
        ConfigureQualityLevels();

        EditorSceneManager.OpenScene(SplashPath);
        Debug.Log("LEAPLINE: Splash, MainMenu ve Game hazir. Build sirasi: Splash, MainMenu, Game.");
    }

    // ------------------------------------------------------------ SPLASH

    private static void BuildSplash()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        Transform canvas = CreateCanvas("SplashCanvas");
        CreateBackground(canvas);

        var logo = CreateText("LogoText", GameTitle, canvas, 150f, FontStyles.Bold, Mint);
        logo.characterSpacing = 10f;
        logo.fontSharedMaterial = TitleGlowMaterial(logo);
        SetRect(logo.rectTransform, Center, Center, Center, new Vector2(0f, 120f), new Vector2(1000f, 220f));

        var tagline = CreateText("TaglineText", Tagline, canvas, 44f, FontStyles.Normal, Soft);
        SetRect(tagline.rectTransform, Center, Center, Center, new Vector2(0f, -10f), new Vector2(900f, 80f));

        // Yukleme cubugu: alt-orta
        var barBackground = CreateRect("LoadingBarBackground", canvas);
        SetRect(barBackground, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 320f), new Vector2(720f, 44f));
        var barBgImage = barBackground.gameObject.AddComponent<Image>();
        barBgImage.sprite = panelSprite;
        barBgImage.type = Image.Type.Sliced;
        barBgImage.pixelsPerUnitMultiplier = 2f;
        barBgImage.color = Panel;

        var barFill = CreateRect("LoadingBarFill", barBackground);
        Stretch(barFill, 8f);
        var fillImage = barFill.gameObject.AddComponent<Image>();
        fillImage.sprite = barFillSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 0f;
        fillImage.color = Mint;

        var loadingText = CreateText("LoadingText", "LOADING", canvas, 34f, FontStyles.Bold, new Color(Soft.r, Soft.g, Soft.b, 0.7f));
        loadingText.characterSpacing = 12f;
        SetRect(loadingText.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 380f), new Vector2(600f, 60f));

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

    // ------------------------------------------------------------ MAIN MENU

    private static void BuildMainMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        Transform canvas = CreateCanvas("MainMenuCanvas");
        CreateEventSystem();
        CreateBackground(canvas);
        CreateLanes(canvas, 630f);
        CreateOrb(canvas, -930f);

        // Baslik: ust-orta, glow'lu, nefes alir
        var title = CreateText("TitleText", GameTitle, canvas, 138f, FontStyles.Bold, Mint);
        SetRect(title.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -230f), new Vector2(1000f, 220f));
        title.characterSpacing = 8f;
        title.fontSharedMaterial = TitleGlowMaterial(title);
        title.gameObject.AddComponent<TitleBreathe>();

        var tagline = CreateText("TaglineText", Tagline, canvas, 44f, FontStyles.Normal, new Color(Soft.r, Soft.g, Soft.b, 0.8f));
        SetRect(tagline.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -440f), new Vector2(900f, 80f));

        var best = CreateText("BestScoreText", "BEST 0", canvas, 44f, FontStyles.Bold, Spark);
        best.characterSpacing = 6f;
        SetRect(best.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -520f), new Vector2(900f, 70f));

        // Butonlar: alt-orta (basparmak bolgesi)
        var buttonGroup = CreateRect("ButtonGroup", canvas);
        SetRect(buttonGroup, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 100f), new Vector2(720f, 560f));

        var playButton = CreateButton("PlayButton", "PLAY", buttonGroup, true);
        StackInGroup(playButton, 0);
        var settingsButton = CreateButton("SettingsButton", "SETTINGS", buttonGroup, false);
        StackInGroup(settingsButton, 1);
        var quitButton = CreateButton("QuitButton", "QUIT", buttonGroup, false);
        StackInGroup(quitButton, 2);

        var version = CreateText("VersionText", "v0.1", canvas, 28f, FontStyles.Normal, new Color(1f, 1f, 1f, 0.5f));
        version.alignment = TextAlignmentOptions.BottomRight;
        SetRect(version.rectTransform, BottomRight, BottomRight, BottomRight, new Vector2(-30f, 20f), new Vector2(300f, 50f));

        // Settings paneli + manager
        var manager = new GameObject("MainMenuManager");
        var settings = CreateSettingsPanel(canvas, manager);

        var controller = manager.AddComponent<MainMenuController>();
        var so = new SerializedObject(controller);
        so.FindProperty("settingsPanel").objectReferenceValue = settings.Panel;
        so.FindProperty("buttonGroup").objectReferenceValue = buttonGroup;
        so.FindProperty("bestText").objectReferenceValue = best;
        so.FindProperty("gameSceneName").stringValue = "Game";
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(playButton.onClick, new UnityAction(controller.Play));
        UnityEventTools.AddPersistentListener(settingsButton.onClick, new UnityAction(controller.OpenSettings));
        UnityEventTools.AddPersistentListener(quitButton.onClick, new UnityAction(controller.Quit));
        UnityEventTools.AddPersistentListener(settings.BackButton.onClick, new UnityAction(controller.CloseSettings));

        settings.Panel.gameObject.SetActive(false);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        EditorSceneManager.SaveScene(scene, MainMenuPath);
    }

    // ------------------------------------------------------------ GAME

    private static void BuildGame()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        Transform canvas = CreateCanvas("GameCanvas");
        CreateEventSystem();
        CreateBackground(canvas);
        var laneLines = CreateLanes(canvas, 0f);

        // Pist: engeller, kivilcimlar ve guclendirmeler bunun icinde asagi akar. Sablonlar kapali durur.
        var track = CreateRect("Track", canvas);
        Stretch(track, 0f);
        var sparkTemplate = CreateSparkTemplate(track);
        var barrierTemplate = CreateBarrierTemplate(track);
        var shieldTemplate = CreatePowerUpTemplate(track, "ShieldTemplate", "S", Mint);
        var magnetTemplate = CreatePowerUpTemplate(track, "MagnetTemplate", "M", Violet);

        // Oyuncu topu: alt-orta (basparmak bolgesinin ustu)
        var player = CreateRect("PlayerOrb", canvas);
        SetRect(player, BottomCenter, BottomCenter, Center, new Vector2(0f, 390f), new Vector2(76f, 76f));
        var magnetAura = CreateRect("MagnetAura", player);
        SetRect(magnetAura, Center, Center, Center, Vector2.zero, new Vector2(420f, 420f));
        var magnetAuraImage = AddImage(magnetAura, glowSprite, new Color(Violet.r, Violet.g, Violet.b, 0.55f));
        var playerGlow = CreateRect("PlayerGlow", player);
        SetRect(playerGlow, Center, Center, Center, Vector2.zero, new Vector2(300f, 300f));
        AddImage(playerGlow, glowSprite, new Color(Mint.r, Mint.g, Mint.b, 0.6f));
        playerGlow.gameObject.AddComponent<TitleBreathe>();
        var shieldRing = CreateRect("ShieldRing", player);
        SetRect(shieldRing, Center, Center, Center, Vector2.zero, new Vector2(136f, 136f));
        var shieldRingImage = AddImage(shieldRing, ringSprite, Mint);
        var playerCore = CreateRect("PlayerCore", player);
        Stretch(playerCore, 0f);
        var playerCoreImage = AddImage(playerCore, circleSprite, Mint);
        var orb = player.gameObject.AddComponent<PlayerOrb>();
        var orbSo = new SerializedObject(orb);
        orbSo.FindProperty("laneSpacing").floatValue = LaneSpacing;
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

        var dim = new Color(Soft.r, Soft.g, Soft.b, 0.35f);
        var bottomHint = CreateText("SwipeHintText", "<   SWIPE   >", canvas, 34f, FontStyles.Bold, dim);
        bottomHint.characterSpacing = 6f;
        SetRect(bottomHint.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 50f), new Vector2(700f, 60f));

        // HUD
        var hudRoot = CreateRect("Hud", canvas);
        Stretch(hudRoot, 0f);
        var hud = hudRoot.gameObject.AddComponent<GameHud>();
        var counter = CreateRect("ScoreCounter", hudRoot);
        SetRect(counter, TopLeft, TopLeft, TopLeft, new Vector2(48f, -54f), new Vector2(330f, 100f));
        var counterImage = AddImage(counter, panelSprite, Panel);
        counterImage.type = Image.Type.Sliced;
        var counterOutline = counter.gameObject.AddComponent<Outline>();
        counterOutline.effectColor = Spark;
        counterOutline.effectDistance = new Vector2(2f, -2f);
        var counterIcon = CreateRect("SparkIcon", counter);
        SetRect(counterIcon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(62f, 0f), new Vector2(34f, 34f));
        counterIcon.localEulerAngles = new Vector3(0f, 0f, 45f);
        AddImage(counterIcon, barFillSprite, Spark);
        var counterText = CreateText("ScoreText", "0", counter, 52f, FontStyles.Bold, Spark);
        counterText.alignment = TextAlignmentOptions.MidlineLeft;
        Stretch(counterText.rectTransform, 0f);
        counterText.rectTransform.offsetMin = new Vector2(112f, 0f);

        var timer = CreateText("TimerText", "0:00", hudRoot, 52f, FontStyles.Bold, Soft);
        SetRect(timer.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -64f), new Vector2(300f, 80f));

        var heartRow = CreateRect("Hearts", hudRoot);
        SetRect(heartRow, TopLeft, TopLeft, TopLeft, new Vector2(52f, -176f), new Vector2(240f, 64f));
        var hearts = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var heart = CreateRect($"Heart{i + 1}", heartRow);
            SetRect(heart, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * 76f, 0f), new Vector2(60f, 56f));
            hearts[i] = AddImage(heart, heartSprite, Pink);
        }

        var comboText = CreateText("ComboText", "x2", hudRoot, 60f, FontStyles.Bold, Spark);
        comboText.alignment = TextAlignmentOptions.MidlineLeft;
        SetRect(comboText.rectTransform, TopLeft, TopLeft, new Vector2(0f, 0.5f), new Vector2(300f, -208f), new Vector2(200f, 80f));

        var magnetBarRoot = CreateRect("MagnetBar", hudRoot);
        SetRect(magnetBarRoot, TopLeft, TopLeft, TopLeft, new Vector2(52f, -262f), new Vector2(212f, 22f));
        var magnetBarBg = AddImage(magnetBarRoot, panelSprite, Panel);
        magnetBarBg.type = Image.Type.Sliced;
        magnetBarBg.pixelsPerUnitMultiplier = 4f;
        var magnetFill = CreateRect("MagnetBarFill", magnetBarRoot);
        Stretch(magnetFill, 4f);
        var magnetFillImage = AddImage(magnetFill, barFillSprite, Violet);
        magnetFillImage.type = Image.Type.Filled;
        magnetFillImage.fillMethod = Image.FillMethod.Horizontal;

        var pauseButton = CreateIconButton("PauseButton", hudRoot);
        SetRect((RectTransform)pauseButton.transform, TopRight, TopRight, TopRight, new Vector2(-48f, -48f), new Vector2(112f, 112f));

        var hudSo = new SerializedObject(hud);
        hudSo.FindProperty("scoreText").objectReferenceValue = counterText;
        hudSo.FindProperty("scoreCounter").objectReferenceValue = counter;
        hudSo.FindProperty("scoreCounterBackground").objectReferenceValue = counterImage;
        hudSo.FindProperty("timerText").objectReferenceValue = timer;
        hudSo.FindProperty("comboText").objectReferenceValue = comboText;
        hudSo.FindProperty("magnetBar").objectReferenceValue = magnetFillImage;
        var heartsProp = hudSo.FindProperty("hearts");
        heartsProp.arraySize = hearts.Length;
        for (int i = 0; i < hearts.Length; i++)
            heartsProp.GetArrayElementAtIndex(i).objectReferenceValue = hearts[i];
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        // Sayim, ipucu ve bildirim yazilari (ekranin ortasi)
        var countdown = CreateText("CountdownText", "3", canvas, 240f, FontStyles.Bold, Soft);
        countdown.fontSharedMaterial = TitleGlowMaterial(countdown);
        SetRect(countdown.rectTransform, Center, Center, Center, new Vector2(0f, 220f), new Vector2(800f, 320f));

        var hint = CreateRect("HintGroup", canvas);
        SetRect(hint, Center, Center, Center, new Vector2(0f, -90f), new Vector2(1000f, 300f));
        var hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        hintGroup.blocksRaycasts = false;
        var hintSwipe = CreateText("HintSwipeText", "SWIPE LEFT / RIGHT", hint, 58f, FontStyles.Bold, Soft);
        SetRect(hintSwipe.rectTransform, TopCenter, TopCenter, TopCenter, Vector2.zero, new Vector2(1000f, 80f));
        var hintKeys = CreateText("HintKeysText", "PC:  A / D  or  ARROW KEYS", hint, 38f, FontStyles.Bold, new Color(Soft.r, Soft.g, Soft.b, 0.6f));
        SetRect(hintKeys.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -90f), new Vector2(1000f, 60f));
        var hintGoal = CreateText("HintGoalText", "COLLECT SPARKS  -  DODGE PINK", hint, 42f, FontStyles.Bold, Spark);
        SetRect(hintGoal.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -180f), new Vector2(1000f, 60f));

        var banner = CreateText("BannerText", "SPEED UP!", canvas, 96f, FontStyles.Bold, Mint);
        banner.characterSpacing = 6f;
        SetRect(banner.rectTransform, Center, Center, Center, new Vector2(0f, 360f), new Vector2(1000f, 140f));

        var manager = new GameObject("GameManager");

        // Pause paneli
        var pausePanel = CreatePanel(canvas, "PausePanel", new Vector2(0.12f, 0.32f), new Vector2(0.88f, 0.68f), out RectTransform pauseWindow);
        var pausedText = CreateText("PausedTitleText", "PAUSED", pauseWindow, 72f, FontStyles.Bold, Mint);
        pausedText.characterSpacing = 8f;
        SetRect(pausedText.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -50f), new Vector2(700f, 110f));
        var resumeButton = CreateButton("ResumeButton", "RESUME", pauseWindow, true);
        PlaceInWindow(resumeButton, -190f, 600f);
        var pauseSettingsButton = CreateButton("PauseSettingsButton", "SETTINGS", pauseWindow, false);
        PlaceInWindow(pauseSettingsButton, -350f, 600f);
        var pauseMenuButton = CreateButton("PauseMainMenuButton", "MAIN MENU", pauseWindow, false);
        PlaceInWindow(pauseMenuButton, -510f, 600f);

        // Settings paneli (Pause ustunde acilir)
        var settings = CreateSettingsPanel(canvas, manager);

        // Sonuc paneli (Game Over)
        var resultPanel = CreatePanel(canvas, "ResultPanel", new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.76f), out RectTransform resultWindow);
        var resultTitle = CreateText("ResultTitleText", "GAME OVER", resultWindow, 104f, FontStyles.Bold, Pink);
        resultTitle.characterSpacing = 4f;
        SetRect(resultTitle.rectTransform, TopCenter, TopCenter, Center, new Vector2(0f, -110f), new Vector2(860f, 150f));
        var resultScore = CreateText("ResultScoreText", "0", resultWindow, 130f, FontStyles.Bold, Spark);
        SetRect(resultScore.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -185f), new Vector2(700f, 140f));
        var resultNewBest = CreateText("ResultNewBestText", "NEW BEST!", resultWindow, 54f, FontStyles.Bold, Mint);
        resultNewBest.characterSpacing = 6f;
        SetRect(resultNewBest.rectTransform, TopCenter, TopCenter, Center, new Vector2(0f, -360f), new Vector2(700f, 70f));
        var resultStats = CreateText("ResultStatsText", "BEST 0    TIME 0:00", resultWindow, 38f, FontStyles.Bold, new Color(Soft.r, Soft.g, Soft.b, 0.8f));
        SetRect(resultStats.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -405f), new Vector2(800f, 60f));
        var restartButton = CreateButton("RestartButton", "RESTART", resultWindow, true);
        PlaceInWindow(restartButton, -495f, 640f);
        var resultMenuButton = CreateButton("ResultMainMenuButton", "MAIN MENU", resultWindow, false);
        PlaceInWindow(resultMenuButton, -660f, 640f);

        // GameManager baglantilari
        var game = manager.AddComponent<GameManager>();
        var gameSo = new SerializedObject(game);
        gameSo.FindProperty("player").objectReferenceValue = orb;
        gameSo.FindProperty("track").objectReferenceValue = track;
        gameSo.FindProperty("fxLayer").objectReferenceValue = fxLayer;
        gameSo.FindProperty("sparkTemplate").objectReferenceValue = sparkTemplate;
        gameSo.FindProperty("barrierTemplate").objectReferenceValue = barrierTemplate;
        gameSo.FindProperty("shieldTemplate").objectReferenceValue = shieldTemplate;
        gameSo.FindProperty("magnetTemplate").objectReferenceValue = magnetTemplate;
        gameSo.FindProperty("hud").objectReferenceValue = hud;
        gameSo.FindProperty("burstSprite").objectReferenceValue = barFillSprite;
        var lanesProp = gameSo.FindProperty("laneLines");
        lanesProp.arraySize = laneLines.Length;
        for (int i = 0; i < laneLines.Length; i++)
            lanesProp.GetArrayElementAtIndex(i).objectReferenceValue = laneLines[i];
        gameSo.FindProperty("countdownText").objectReferenceValue = countdown;
        gameSo.FindProperty("hintGroup").objectReferenceValue = hintGroup;
        gameSo.FindProperty("speedUpText").objectReferenceValue = banner;
        gameSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        gameSo.FindProperty("settingsPanel").objectReferenceValue = settings.Panel;
        gameSo.FindProperty("resultPanel").objectReferenceValue = resultPanel;
        gameSo.FindProperty("resultTitle").objectReferenceValue = resultTitle;
        gameSo.FindProperty("resultScore").objectReferenceValue = resultScore;
        gameSo.FindProperty("resultNewBest").objectReferenceValue = resultNewBest;
        gameSo.FindProperty("resultStats").objectReferenceValue = resultStats;
        gameSo.FindProperty("laneSpacing").floatValue = LaneSpacing;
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
        UnityEventTools.AddPersistentListener(resultMenuButton.onClick, new UnityAction(game.GoToMainMenu));

        pausePanel.gameObject.SetActive(false);
        settings.Panel.gameObject.SetActive(false);
        resultPanel.gameObject.SetActive(false);

        EditorSceneManager.SaveScene(scene, GamePath);
    }

    private static RectTransform CreateSparkTemplate(Transform track)
    {
        var spark = CreateRect("SparkTemplate", track);
        SetRect(spark, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(56f, 56f));
        var glow = CreateRect("SparkGlow", spark);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(190f, 190f));
        AddImage(glow, glowSprite, new Color(Spark.r, Spark.g, Spark.b, 0.55f));
        var core = CreateRect("SparkCore", spark);
        Stretch(core, 0f);
        core.localEulerAngles = new Vector3(0f, 0f, 45f);
        AddImage(core, barFillSprite, Spark);
        return spark;
    }

    private static RectTransform CreateBarrierTemplate(Transform track)
    {
        var barrier = CreateRect("BarrierTemplate", track);
        SetRect(barrier, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(210f, 46f));
        var glow = CreateRect("BarrierGlow", barrier);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(380f, 200f));
        AddImage(glow, glowSprite, new Color(Pink.r, Pink.g, Pink.b, 0.4f));
        var core = CreateRect("BarrierCore", barrier);
        Stretch(core, 0f);
        var coreImage = AddImage(core, buttonSprite, Pink);
        coreImage.type = Image.Type.Sliced;
        coreImage.pixelsPerUnitMultiplier = 2.2f;
        return barrier;
    }

    // Guclendirme: parlayan renkli daire + ortasinda harf (S = Shield, M = Magnet).
    private static RectTransform CreatePowerUpTemplate(Transform track, string name, string letter, Color color)
    {
        var item = CreateRect(name, track);
        SetRect(item, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(84f, 84f));
        var glow = CreateRect(name.Replace("Template", "Glow"), item);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(240f, 240f));
        AddImage(glow, glowSprite, new Color(color.r, color.g, color.b, 0.6f));
        glow.gameObject.AddComponent<TitleBreathe>();
        var core = CreateRect(name.Replace("Template", "Core"), item);
        Stretch(core, 0f);
        AddImage(core, circleSprite, color);
        var label = CreateText(name.Replace("Template", "Letter"), letter, core, 52f, FontStyles.Bold, Night);
        Stretch(label.rectTransform, 0f);
        return item;
    }

    // Yuvarlak Pause butonu: koyu daire + mint cerceve + iki mint cubuk.
    private static Button CreateIconButton(string name, Transform parent)
    {
        var rt = CreateRect(name, parent);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = circleSprite;
        image.color = Panel;
        var outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = Mint;
        outline.effectDistance = new Vector2(3f, -3f);
        var button = rt.gameObject.AddComponent<Button>();
        rt.gameObject.AddComponent<ButtonPunch>();

        for (int i = 0; i < 2; i++)
        {
            var bar = CreateRect($"PauseBar{i + 1}", rt);
            SetRect(bar, Center, Center, Center, new Vector2(i == 0 ? -14f : 14f, 0f), new Vector2(14f, 44f));
            AddImage(bar, barFillSprite, Mint);
        }
        return button;
    }

    // Tam ekran karartma + ortada pencere. PanelAnimator ile fade + pop acilir.
    private static PanelAnimator CreatePanel(Transform canvas, string name, Vector2 anchorMin, Vector2 anchorMax, out RectTransform window)
    {
        var panel = CreateRect(name, canvas);
        Stretch(panel, 0f);
        panel.gameObject.AddComponent<Image>().color = new Color(Night.r, Night.g, Night.b, 0.75f);

        window = CreateRect(name.Replace("Panel", "Window"), panel);
        window.anchorMin = anchorMin;
        window.anchorMax = anchorMax;
        window.offsetMin = Vector2.zero;
        window.offsetMax = Vector2.zero;
        var windowImage = window.gameObject.AddComponent<Image>();
        windowImage.sprite = panelSprite;
        windowImage.type = Image.Type.Sliced;
        windowImage.color = Panel;
        var outline = window.gameObject.AddComponent<Outline>();
        outline.effectColor = Mint;
        outline.effectDistance = new Vector2(3f, -3f);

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
    }

    // Settings paneli: ses, muzik, kalite + Back. SettingsMenu scripti verilen manager objesine eklenir.
    private static SettingsRefs CreateSettingsPanel(Transform canvas, GameObject manager)
    {
        var panel = CreatePanel(canvas, "SettingsPanel", new Vector2(0.06f, 0.26f), new Vector2(0.94f, 0.74f), out RectTransform window);

        var settingsTitle = CreateText("SettingsTitleText", "SETTINGS", window, 64f, FontStyles.Bold, Mint);
        SetRect(settingsTitle.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -50f), new Vector2(700f, 100f));

        var volumeSlider = CreateVolumeSlider(window, -220f);
        var musicToggle = CreateMusicToggle(window, -360f);
        var qualityDropdown = CreateQualityDropdown(window, -500f);

        var backButton = CreateButton("BackButton", "BACK", window, false);
        SetRect((RectTransform)backButton.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 60f), new Vector2(440f, 140f));

        var settingsMenu = manager.AddComponent<SettingsMenu>();
        var settingsSo = new SerializedObject(settingsMenu);
        settingsSo.FindProperty("volumeSlider").objectReferenceValue = volumeSlider;
        settingsSo.FindProperty("musicToggle").objectReferenceValue = musicToggle;
        settingsSo.FindProperty("qualityDropdown").objectReferenceValue = qualityDropdown;
        settingsSo.ApplyModifiedPropertiesWithoutUndo();

        return new SettingsRefs { Panel = panel, BackButton = backButton };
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

    private static void CreateRowLabel(string name, string text, Transform parent, float y)
    {
        var label = CreateText(name, text, parent, 44f, FontStyles.Bold, Soft);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        SetRect(label.rectTransform, TopLeft, TopLeft, TopLeft, new Vector2(70f, y), new Vector2(330f, 90f));
    }

    private static void StyleDropdownText(TMP_Text text, float size)
    {
        text.enableAutoSizing = false;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.color = Soft;
        text.alignment = TextAlignmentOptions.MidlineLeft;
    }

    private static Slider CreateVolumeSlider(Transform window, float y)
    {
        CreateRowLabel("VolumeLabel", "VOLUME", window, y);
        GameObject go = DefaultControls.CreateSlider(UiResources());
        go.name = "VolumeSlider";
        Parent(go, window);
        var rt = (RectTransform)go.transform;
        SetRect(rt, TopRight, TopRight, TopRight, new Vector2(-70f, y - 25f), new Vector2(430f, 40f));

        go.transform.Find("Background").GetComponent<Image>().color = Night;
        go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = Mint;
        var handleArea = (RectTransform)go.transform.Find("Handle Slide Area");
        handleArea.offsetMin = new Vector2(25f, 0f);
        handleArea.offsetMax = new Vector2(-25f, 0f);
        var handle = (RectTransform)handleArea.Find("Handle");
        handle.sizeDelta = new Vector2(56f, 20f);
        handle.GetComponent<Image>().color = Soft;

        var slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;
        return slider;
    }

    private static Toggle CreateMusicToggle(Transform window, float y)
    {
        CreateRowLabel("MusicLabel", "MUSIC", window, y);
        GameObject go = DefaultControls.CreateToggle(UiResources());
        go.name = "MusicToggle";
        Parent(go, window);
        Object.DestroyImmediate(go.transform.Find("Label").gameObject); // eski Text etiketi; satir etiketi TMP
        var rt = (RectTransform)go.transform;
        SetRect(rt, TopRight, TopRight, TopRight, new Vector2(-70f, y), new Vector2(90f, 90f));

        var background = (RectTransform)go.transform.Find("Background");
        Stretch(background, 0f);
        background.GetComponent<Image>().color = Night;
        var checkmark = (RectTransform)background.Find("Checkmark");
        Stretch(checkmark, 14f);
        checkmark.GetComponent<Image>().color = Mint;

        var toggle = go.GetComponent<Toggle>();
        toggle.isOn = true;
        return toggle;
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
        SetRect(rt, TopRight, TopRight, TopRight, new Vector2(-70f, y), new Vector2(430f, 90f));

        // Menu stiline uydur: koyu panel + mint cerceve, beyaz yazi, mint ok.
        var background = go.GetComponent<Image>();
        background.sprite = buttonSprite;
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 2f;
        background.color = Night;
        var outline = go.AddComponent<Outline>();
        outline.effectColor = Mint;
        outline.effectDistance = new Vector2(2f, -2f);

        var dropdown = go.GetComponent<TMP_Dropdown>();
        StyleDropdownText(dropdown.captionText, 40f);
        dropdown.captionText.rectTransform.offsetMin = new Vector2(28f, 0f);
        dropdown.captionText.rectTransform.offsetMax = new Vector2(-70f, 0f);
        StyleDropdownText(dropdown.itemText, 38f);

        var arrow = (RectTransform)go.transform.Find("Arrow");
        arrow.sizeDelta = new Vector2(44f, 44f);
        arrow.anchoredPosition = new Vector2(-36f, 0f);
        arrow.GetComponent<Image>().color = Mint;

        dropdown.template.sizeDelta = new Vector2(0f, 330f);
        var templateImage = dropdown.template.GetComponent<Image>();
        templateImage.sprite = panelSprite;
        templateImage.type = Image.Type.Sliced;
        templateImage.color = Panel;

        var content = (RectTransform)dropdown.template.Find("Viewport/Content");
        content.sizeDelta = new Vector2(0f, 80f);
        var item = (RectTransform)content.Find("Item");
        item.sizeDelta = new Vector2(0f, 80f);
        item.Find("Item Background").GetComponent<Image>().color = Color.white; // renk Toggle.colors ile verilir
        item.Find("Item Checkmark").GetComponent<Image>().color = Mint;
        var itemToggle = item.GetComponent<Toggle>();
        var itemColors = itemToggle.colors;
        itemColors.normalColor = Panel;
        itemColors.highlightedColor = new Color(Mint.r, Mint.g, Mint.b, 0.35f);
        itemColors.selectedColor = new Color(Mint.r, Mint.g, Mint.b, 0.25f);
        itemColors.pressedColor = Mint;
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

    // 3 neon serit: ince cizgi + arkasinda yumusak glow. topOffset = ekranin ustunden baslangic.
    private static Image[] CreateLanes(Transform canvas, float topOffset)
    {
        var lanes = CreateRect("Lanes", canvas);
        lanes.anchorMin = Vector2.zero;
        lanes.anchorMax = Vector2.one;
        lanes.offsetMin = Vector2.zero;
        lanes.offsetMax = new Vector2(0f, -topOffset);

        var lines = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * LaneSpacing;
            var glow = CreateRect($"Lane{i + 1}Glow", lanes);
            SetStripe(glow, x, 70f);
            AddImage(glow, glowSprite, new Color(Mint.r, Mint.g, Mint.b, 0.10f)).type = Image.Type.Simple;

            var line = CreateRect($"Lane{i + 1}", lanes);
            SetStripe(line, x, 6f);
            lines[i] = AddImage(line, barFillSprite, new Color(Mint.r, Mint.g, Mint.b, 0.35f));
        }
        return lines;
    }

    private static void SetStripe(RectTransform rt, float x, float width)
    {
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = Center;
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(width, 0f);
    }

    // Parlayan top: serit ortasinda, seritler arasinda ziplar (OrbHop), glow'u nefes alir.
    private static void CreateOrb(Transform canvas, float yFromTop)
    {
        var orb = CreateRect("Orb", canvas);
        SetRect(orb, TopCenter, TopCenter, Center, new Vector2(0f, yFromTop), new Vector2(64f, 64f));
        orb.gameObject.AddComponent<OrbHop>();
        var hop = new SerializedObject(orb.GetComponent<OrbHop>());
        hop.FindProperty("laneSpacing").floatValue = LaneSpacing;
        hop.ApplyModifiedPropertiesWithoutUndo();

        var glow = CreateRect("OrbGlow", orb);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(260f, 260f));
        AddImage(glow, glowSprite, new Color(Mint.r, Mint.g, Mint.b, 0.55f));
        glow.gameObject.AddComponent<TitleBreathe>();

        var core = CreateRect("OrbCore", orb);
        Stretch(core, 0f);
        AddImage(core, circleSprite, Mint);
    }

    private static Image AddImage(RectTransform rt, Sprite sprite, Color color)
    {
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // TMP glow malzemesi: font materyalinin kopyasi + mint Glow. BuildAll basina bir kez uretilir.
    private static Material titleGlow;

    private static Material TitleGlowMaterial(TextMeshProUGUI tmp)
    {
        if (titleGlow != null) return titleGlow;
        AssetDatabase.DeleteAsset(TitleGlowMaterialPath);
        var material = new Material(tmp.fontSharedMaterial) { name = "TitleGlow" };
        material.EnableKeyword("GLOW_ON");
        material.SetColor("_GlowColor", new Color(Mint.r, Mint.g, Mint.b, 0.75f));
        material.SetFloat("_GlowOffset", 0f);
        material.SetFloat("_GlowInner", 0.1f);
        material.SetFloat("_GlowOuter", 0.55f);
        material.SetFloat("_GlowPower", 0.6f);
        AssetDatabase.CreateAsset(material, TitleGlowMaterialPath);
        titleGlow = material;
        return material;
    }

    private static Button CreateButton(string name, string label, Transform parent, bool primary)
    {
        var rt = CreateRect(name, parent);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = buttonSprite;
        image.type = Image.Type.Sliced;
        image.color = primary ? Mint : Panel;
        if (!primary)
        {
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = Mint;
            outline.effectDistance = new Vector2(3f, -3f);
        }

        var button = rt.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        rt.gameObject.AddComponent<ButtonPunch>();

        var text = CreateText(name.Replace("Button", "Label"), label, rt, 56f, FontStyles.Bold, primary ? Night : Soft);
        Stretch(text.rectTransform, 0f);
        text.characterSpacing = 4f;
        return button;
    }

    private static void StackInGroup(Button button, int index)
    {
        var rt = (RectTransform)button.transform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -index * 200f);
        rt.sizeDelta = new Vector2(0f, 160f);
    }

    private static TextMeshProUGUI CreateText(string name, string text, Transform parent, float size, FontStyles style, Color color)
    {
        var rt = CreateRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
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
        AssetDatabase.Refresh();

        backgroundSprite = ConfigureSprite(BackgroundPath, 512, Vector4.zero);
        glowSprite = ConfigureSprite(GlowSpritePath, 128, Vector4.zero);
        circleSprite = ConfigureSprite(CircleSpritePath, 64, Vector4.zero);
        buttonSprite = ConfigureSprite(ButtonSpritePath, 128, new Vector4(48f, 48f, 48f, 48f));
        panelSprite = ConfigureSprite(PanelSpritePath, 128, new Vector4(36f, 36f, 36f, 36f));
        barFillSprite = ConfigureSprite(BarFillPath, 32, Vector4.zero);
        heartSprite = ConfigureSprite(HeartSpritePath, 64, Vector4.zero);
        ringSprite = ConfigureSprite(RingSpritePath, 128, Vector4.zero);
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

    // Texture Type = Sprite, mipmap kapali, mantikli Max Size, 9-slice border.
    private static Sprite ConfigureSprite(string path, int maxSize, Vector4 border)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = maxSize;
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
        Color top = new Color(0.16f, 0.18f, 0.36f);
        Color bottom = new Color(0.02f, 0.02f, 0.07f);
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
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(SplashPath, true),
            new EditorBuildSettingsScene(MainMenuPath, true),
        };
        if (File.Exists(GamePath)) scenes.Add(new EditorBuildSettingsScene(GamePath, true));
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
