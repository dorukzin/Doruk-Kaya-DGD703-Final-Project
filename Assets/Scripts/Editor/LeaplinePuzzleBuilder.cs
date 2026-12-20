using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Kit = LeaplineUiKit;

// NORMAL mod eslestirme sahnesi (Assets/Scenes/Puzzle.unity): ust panel (hamle, hedefler, puan),
// 8 genis tahta, duraklat / ayarlar / sonuc panelleri. Build All Scenes ile kurulur.
public static partial class LeaplineSceneBuilder
{
    private const string PuzzlePath = "Assets/Scenes/Puzzle.unity";

    // Ogretici katmani: tam ekran karartma (dokununca ilerler), ROKO ve konusma balonu.
    private static void CreateMascotGuide(Transform canvas, GameObject manager)
    {
        var root = CreateRect("MascotGuide", canvas);
        Stretch(root, 0f);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0.07f, 0.03f, 0.02f, 0.78f);
        var tap = root.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;

        var mascot = CreateRect("Roko", root);
        SetRect(mascot, BottomLeft, BottomLeft, BottomCenter, new Vector2(300f, 150f), new Vector2(560f, 560f));
        var mascotImage = AddImage(mascot, Kit.MascotCute, Color.white);
        mascotImage.preserveAspect = true;
        mascotImage.raycastTarget = false;

        var bubble = CreateRect("Bubble", root);
        SetRect(bubble, Center, Center, BottomCenter, new Vector2(60f, -150f), new Vector2(860f, 400f));
        var bubbleImage = AddSliced(bubble, Kit.Tile, Color.white, 1.2f);
        bubbleImage.raycastTarget = false;
        var bubbleText = CreateText("BubbleText", "", bubble, 50f, FontStyles.Normal, Kit.Cream);
        bubbleText.fontSharedMaterial = Kit.FontOutline;
        AutoSize(bubbleText, 28f);
        Stretch(bubbleText.rectTransform, 40f);
        bubbleText.raycastTarget = false;
        var name = CreateText("NameTag", "ROKO", bubble, 44f, FontStyles.Normal, Kit.Gold);
        name.fontSharedMaterial = Kit.FontOutline;
        SetRect(name.rectTransform, TopLeft, TopLeft, Center, new Vector2(110f, 6f), new Vector2(200f, 64f));

        var hint = CreateText("TapHint", "TAP TO CONTINUE", root, 38f, FontStyles.Normal, Kit.Cream);
        SetRect(hint.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(200f, 540f), new Vector2(620f, 60f));
        hint.gameObject.AddComponent<TitleBreathe>();

        var guide = manager.AddComponent<MascotGuide>();
        var so = new SerializedObject(guide);
        so.FindProperty("root").objectReferenceValue = group;
        so.FindProperty("mascot").objectReferenceValue = mascot;
        so.FindProperty("bubble").objectReferenceValue = bubble;
        so.FindProperty("bubbleText").objectReferenceValue = bubbleText;
        so.FindProperty("hintText").objectReferenceValue = hint;
        so.FindProperty("tapArea").objectReferenceValue = tap;
        SetObjects(so.FindProperty("faces"), new[] { Kit.MascotHappy, Kit.MascotCute });
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildPuzzle()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        Transform canvas = CreateCanvas("PuzzleCanvas");
        CreateEventSystem();
        CreateBackground(canvas);
        var locationBg = canvas.Find("BackgroundImage").GetComponent<Image>();
        var bgShade = CreateRect("BackgroundShade", canvas);
        Stretch(bgShade, 0f);
        AddImage(bgShade, null, new Color(0.08f, 0.03f, 0.02f, 0.28f)).raycastTarget = false;
        var manager = new GameObject("PuzzleManager");

        // ---- Tahta (ekranin ortasi, biraz asagida)
        var boardRoot = CreateRect("Board", canvas);
        SetRect(boardRoot, Center, Center, Center, new Vector2(0f, -100f), new Vector2(992f, 992f));
        // Cerceve artik PuzzleBoardView'da tahtanin sekline gore ciziliyor (BoardShapeArt).
        var boardHit = boardRoot.gameObject.AddComponent<Image>();
        boardHit.color = new Color(0f, 0f, 0f, 0f);
        var cellLayer = CreateRect("CellLayer", boardRoot);
        var pieceLayer = CreateRect("PieceLayer", boardRoot);
        pieceLayer.gameObject.AddComponent<RectMask2D>();
        var curtainLayer = CreateRect("CurtainLayer", boardRoot);
        var effectLayer = CreateRect("EffectLayer", boardRoot);

        var pieceTemplate = CreateRect("PieceTemplate", pieceLayer);
        pieceTemplate.sizeDelta = new Vector2(112f, 112f);
        var body = CreateRect("Body", pieceTemplate);
        Stretch(body, 0f);
        var bodyImage = AddImage(body, Kit.PieceColors[0], Color.white);
        bodyImage.raycastTarget = false;
        var overlay = CreateRect("Overlay", pieceTemplate);
        Stretch(overlay, 10f);
        var overlayImage = AddImage(overlay, null, Color.white);
        overlayImage.raycastTarget = false;
        var pieceView = pieceTemplate.gameObject.AddComponent<PieceView>();
        var pvSo = new SerializedObject(pieceView);
        pvSo.FindProperty("body").objectReferenceValue = bodyImage;
        pvSo.FindProperty("overlay").objectReferenceValue = overlayImage;
        pvSo.ApplyModifiedPropertiesWithoutUndo();
        pieceTemplate.gameObject.SetActive(false);

        var fxLayer = CreateRect("FxLayer", canvas);
        Stretch(fxLayer, 0f);

        var boardView = boardRoot.gameObject.AddComponent<PuzzleBoardView>();
        var bvSo = new SerializedObject(boardView);
        bvSo.FindProperty("cellLayer").objectReferenceValue = cellLayer;
        bvSo.FindProperty("pieceLayer").objectReferenceValue = pieceLayer;
        bvSo.FindProperty("curtainLayer").objectReferenceValue = curtainLayer;
        bvSo.FindProperty("effectLayer").objectReferenceValue = effectLayer;
        bvSo.FindProperty("fxLayer").objectReferenceValue = fxLayer;
        bvSo.FindProperty("pieceTemplate").objectReferenceValue = pieceView;
        var art = bvSo.FindProperty("art");
        SetObjects(art.FindPropertyRelative("Colors"), Kit.PieceColors);
        var tints = art.FindPropertyRelative("Tints");
        tints.arraySize = 6;
        for (int i = 0; i < 6; i++) tints.GetArrayElementAtIndex(i).colorValue = Kit.PieceTints[i];
        art.FindPropertyRelative("SpeakerRow").objectReferenceValue = Kit.PieceSpeakerRow;
        art.FindPropertyRelative("SpeakerColumn").objectReferenceValue = Kit.PieceSpeakerColumn;
        art.FindPropertyRelative("Amp").objectReferenceValue = Kit.PieceAmp;
        art.FindPropertyRelative("Pick").objectReferenceValue = Kit.PiecePick;
        art.FindPropertyRelative("Cell").objectReferenceValue = Kit.TileCell;
        art.FindPropertyRelative("Curtain1").objectReferenceValue = Kit.TileCurtain1;
        art.FindPropertyRelative("Curtain2").objectReferenceValue = Kit.TileCurtain2;
        art.FindPropertyRelative("Burst").objectReferenceValue = barFillSprite;
        art.FindPropertyRelative("Beam").objectReferenceValue = Kit.FxBeam;
        art.FindPropertyRelative("Ring").objectReferenceValue = ringSprite;
        art.FindPropertyRelative("SuperPick").objectReferenceValue = Kit.PieceSuperPick;
        art.FindPropertyRelative("Firework").objectReferenceValue = Kit.PieceFirework;
        art.FindPropertyRelative("Smoke").objectReferenceValue = Kit.PieceSmoke;
        art.FindPropertyRelative("Ice1").objectReferenceValue = Kit.TileIce1;
        art.FindPropertyRelative("Ice2").objectReferenceValue = Kit.TileIce2;
        art.FindPropertyRelative("Chain").objectReferenceValue = Kit.TileChain;
        art.FindPropertyRelative("ChainLink").objectReferenceValue = Kit.TileChainLink;
        art.FindPropertyRelative("Box1").objectReferenceValue = Kit.TileBox1;
        art.FindPropertyRelative("Box2").objectReferenceValue = Kit.TileBox2;
        art.FindPropertyRelative("Crate1").objectReferenceValue = Kit.TileCrate1;
        art.FindPropertyRelative("Crate2").objectReferenceValue = Kit.TileCrate2;
        art.FindPropertyRelative("Crate3").objectReferenceValue = Kit.TileCrate3;
        art.FindPropertyRelative("Drum").objectReferenceValue = Kit.TileDrum;
        art.FindPropertyRelative("Cable").objectReferenceValue = Kit.TileCable;
        art.FindPropertyRelative("ConveyorArrow").objectReferenceValue = Kit.TileConveyor;
        art.FindPropertyRelative("Teleport").objectReferenceValue = Kit.TileTeleport;
        art.FindPropertyRelative("SmokeCloud").objectReferenceValue = Kit.FxSmoke;
        // Alttaki karakter cubuguna yer kalsin diye tahta en fazla 1000 boy olur.
        bvSo.FindProperty("maxBoardHeight").floatValue = 1000f;
        bvSo.ApplyModifiedPropertiesWithoutUndo();

        PuzzleBoosterBar boosterBar = BuildBoosterBar(canvas);

        // ---- Ust panel: [HAMLE] [hedefler + puan cubugu] [pause]
        var hudRoot = CreateRect("PuzzleHud", canvas);
        SetRect(hudRoot, TopCenter, TopCenter, TopCenter, new Vector2(0f, -36f), new Vector2(1030f, 320f));
        AddSafeArea(hudRoot, SafeAreaShift.Mode.Top);
        AddSliced(hudRoot, Kit.Tile, Color.white, 1.2f);
        var hud = hudRoot.gameObject.AddComponent<PuzzleHud>();

        var movesBox = CreateRect("MovesBox", hudRoot);
        SetRect(movesBox, TopLeft, TopLeft, TopLeft, new Vector2(30f, -34f), new Vector2(210f, 236f));
        AddSliced(movesBox, Kit.Inset, Color.white, 1.6f);
        var movesLabel = CreateText("MovesLabel", "MOVES", movesBox, 34f, FontStyles.Normal, Kit.Muted);
        SetRect(movesLabel.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -18f), new Vector2(190f, 50f));
        AutoSize(movesLabel, 22f);
        var movesText = CreateText("MovesText", "20", movesBox, 108f, FontStyles.Normal, Kit.Cream);
        movesText.fontSharedMaterial = Kit.FontOutline;
        SetRect(movesText.rectTransform, Center, Center, Center, new Vector2(0f, -22f), new Vector2(200f, 140f));

        // Orta kutu: bolum adi, hedef kutulari (ikon + kalan sayi) ve yildiz cubugu. Puan yazisi yok.
        var goalBox = CreateRect("GoalBox", hudRoot);
        SetRect(goalBox, TopCenter, TopCenter, TopCenter, new Vector2(10f, -18f), new Vector2(612f, 284f));
        AddSliced(goalBox, Kit.Frame, Color.white, 2.2f);

        var levelText = CreateText("LevelText", "LEVEL 1", goalBox, 34f, FontStyles.Normal, Kit.Gold);
        levelText.fontSharedMaterial = Kit.FontOutline;
        SetRect(levelText.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -16f), new Vector2(500f, 46f));

        var goalRow = CreateRect("GoalRow", goalBox);
        SetRect(goalRow, TopCenter, TopCenter, TopCenter, new Vector2(0f, -62f), new Vector2(560f, 146f));
        var goalLayout = goalRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        goalLayout.childAlignment = TextAnchor.MiddleCenter;
        goalLayout.spacing = 22f;
        goalLayout.childControlWidth = false;
        goalLayout.childControlHeight = false;
        goalLayout.childForceExpandWidth = false;
        goalLayout.childForceExpandHeight = false;

        // Hedef kutusu: ustte sembol, altta "kac tane lazim".
        var goalTemplate = CreateRect("GoalTemplate", goalRow);
        goalTemplate.sizeDelta = new Vector2(150f, 146f);
        AddSliced(goalTemplate, Kit.Inset, Color.white, 1.8f);
        var goalIcon = CreateRect("Icon", goalTemplate);
        SetRect(goalIcon, Center, Center, Center, new Vector2(0f, 20f), new Vector2(84f, 84f));
        AddImage(goalIcon, Kit.PieceColors[0], Color.white);
        var goalCount = CreateText("Count", "10", goalTemplate, 42f, FontStyles.Normal, Kit.Cream);
        goalCount.fontSharedMaterial = Kit.FontOutline;
        SetRect(goalCount.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 6f), new Vector2(140f, 52f));
        var goalCheck = CreateRect("Check", goalTemplate);
        SetRect(goalCheck, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 4f), new Vector2(54f, 54f));
        AddImage(goalCheck, Kit.IconCheck, Color.white);
        goalTemplate.gameObject.SetActive(false);

        var scoreTrack = CreateRect("ScoreTrack", goalBox);
        SetRect(scoreTrack, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 30f), new Vector2(500f, 30f));
        AddImage(scoreTrack, barFillSprite, new Color(0f, 0f, 0f, 0.45f));
        var scoreFillRect = CreateRect("ScoreFill", scoreTrack);
        Stretch(scoreFillRect, 4f);
        var scoreFill = AddImage(scoreFillRect, barFillSprite, Kit.Gold);
        scoreFill.type = Image.Type.Filled;
        scoreFill.fillMethod = Image.FillMethod.Horizontal;
        scoreFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        scoreFill.fillAmount = 0f;
        var starMarks = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var mark = CreateRect("StarMark" + (i + 1), scoreTrack);
            SetRect(mark, Center, Center, Center, new Vector2(-100f + i * 100f, 0f), new Vector2(58f, 58f));
            starMarks[i] = AddImage(mark, Kit.IconStarEmpty, Color.white);
        }

        var pauseButton = CreateIconButton("PauseButton", hudRoot, Kit.ButtonDark, Kit.IconPause, 120f, 78f);
        SetRect((RectTransform)pauseButton.transform, TopRight, TopRight, TopRight, new Vector2(-30f, -34f), new Vector2(120f, 120f));

        var hudSo = new SerializedObject(hud);
        hudSo.FindProperty("levelText").objectReferenceValue = levelText;
        hudSo.FindProperty("movesText").objectReferenceValue = movesText;
        hudSo.FindProperty("scoreFill").objectReferenceValue = scoreFill;
        hudSo.FindProperty("scoreTrack").objectReferenceValue = scoreTrack;
        SetObjects(hudSo.FindProperty("starMarks"), starMarks);
        hudSo.FindProperty("starFull").objectReferenceValue = Kit.IconStar;
        hudSo.FindProperty("starEmpty").objectReferenceValue = Kit.IconStarEmpty;
        hudSo.FindProperty("goalRow").objectReferenceValue = goalRow;
        hudSo.FindProperty("goalTemplate").objectReferenceValue = goalTemplate;
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        // ---- Orta yazilar
        var goalIntro = CreateText("GoalIntroText", "COLLECT 10 RED", canvas, 76f, FontStyles.Normal, Kit.Cream);
        goalIntro.fontSharedMaterial = Kit.FontOutline;
        AutoSize(goalIntro, 40f);
        SetRect(goalIntro.rectTransform, Center, Center, Center, new Vector2(0f, -150f), new Vector2(1000f, 360f));
        goalIntro.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        goalIntro.gameObject.SetActive(false);

        var banner = CreateText("BannerText", "NICE!", canvas, 110f, FontStyles.Normal, Kit.Gold);
        banner.fontSharedMaterial = Kit.FontOutline;
        AutoSize(banner, 56f);
        SetRect(banner.rectTransform, Center, Center, Center, new Vector2(0f, 120f), new Vector2(1020f, 160f));
        banner.gameObject.SetActive(false);

        // ---- Pause
        var pausePanel = CreatePanel(canvas, "PausePanel", new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.7f), out RectTransform pauseWindow);
        AddRibbon(pauseWindow, "PausedRibbon", "PAUSED", new Vector2(0f, 34f), 600f, out _, out _);
        var resumeButton = CreateButton("ResumeButton", "RESUME", pauseWindow, Kit.ButtonGreen, 62f);
        PlaceInWindow(resumeButton, -130f, 580f);
        var pauseSettingsButton = CreateButton("PauseSettingsButton", "SETTINGS", pauseWindow, Kit.ButtonPurple, 54f);
        PlaceInWindow(pauseSettingsButton, -290f, 580f);
        var pauseMenuButton = CreateButton("PauseMainMenuButton", "MAIN MENU", pauseWindow, Kit.ButtonDark, 54f);
        PlaceInWindow(pauseMenuButton, -450f, 580f);
        var pauseNote = CreateText("PauseNoteText", "LEAVING COSTS A LIFE", pauseWindow, 34f, FontStyles.Normal, Kit.Muted);
        AutoSize(pauseNote, 22f);
        SetRect(pauseNote.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -604f), new Vector2(700f, 56f));

        var settings = CreateSettingsPanel(canvas, manager);

        // ---- Sonuc paneli
        var resultPanel = CreatePanel(canvas, "ResultPanel", new Vector2(0.07f, 0.06f), new Vector2(0.93f, 0.69f), out RectTransform resultWindow);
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
        AddRibbon(resultWindow, "ResultRibbon", "LEVEL 1 CLEAR!", new Vector2(0f, 34f), 820f, out TextMeshProUGUI resultTitle, out _);
        var resultInfo = CreateText("ResultInfoText", "", resultWindow, 40f, FontStyles.Normal, Kit.Muted);
        AutoSize(resultInfo, 24f);
        SetRect(resultInfo.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -116f), new Vector2(840f, 56f));
        var resultScore = CreateText("ResultScoreText", "0", resultWindow, 96f, FontStyles.Normal, Kit.Gold);
        resultScore.fontSharedMaterial = Kit.FontOutline;
        var resultMascot = CreateResultMascot(resultWindow, -162f, 466f, resultScore);

        var rewardRow = CreateRect("ResultRewardRow", resultWindow);
        SetRect(rewardRow, TopCenter, TopCenter, TopCenter, new Vector2(0f, -644f), new Vector2(860f, 74f));
        var rowLayout = rewardRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.spacing = 16f;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = false;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        var rowIcon = CreateRect("ResultNoteIcon", rewardRow);
        rowIcon.sizeDelta = new Vector2(66f, 66f);
        AddImage(rowIcon, Kit.IconGem, Color.white);
        var rowIconLayout = rowIcon.gameObject.AddComponent<LayoutElement>();
        rowIconLayout.minWidth = 66f;
        rowIconLayout.preferredWidth = 66f;
        var resultReward = CreateText("ResultRewardText", "+20     TOTAL 0", rewardRow, 46f, FontStyles.Normal, Kit.Gold);
        resultReward.fontSharedMaterial = Kit.FontOutline;
        resultReward.rectTransform.sizeDelta = new Vector2(0f, 74f);

        // Kaybedince: ALTIN PLAK ile +5 hamle (odul satirinin yerinde durur, sadece devam teklifinde gorunur).
        var plateButton = CreateButton("PlateContinueButton", "+5 MOVES   25", resultWindow, Kit.ButtonGold, 50f);
        SetRect((RectTransform)plateButton.transform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -640f), new Vector2(600f, 140f));
        var plateLabel = plateButton.GetComponentInChildren<TextMeshProUGUI>();
        plateLabel.rectTransform.offsetMin += new Vector2(80f, 0f);
        var plateIcon = CreateRect("PlateContinueIcon", plateButton.transform);
        SetRect(plateIcon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(80f, 6f), new Vector2(84f, 84f));
        AddImage(plateIcon, Kit.IconPlate, Color.white);
        plateButton.gameObject.SetActive(false);

        var buttonRow = CreateRect("ResultButtonRow", resultWindow);
        SetRect(buttonRow, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 214f), new Vector2(860f, 156f));
        var buttonLayout = buttonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        buttonLayout.childAlignment = TextAnchor.MiddleCenter;
        buttonLayout.spacing = 24f;
        buttonLayout.childControlWidth = true;
        buttonLayout.childControlHeight = true;
        buttonLayout.childForceExpandWidth = false;
        buttonLayout.childForceExpandHeight = false;
        var secondaryButton = CreateButton("SecondaryButton", "REPLAY", buttonRow, Kit.ButtonPurple, 54f);
        SetLayoutSize(secondaryButton, 400f, 156f);
        var primaryButton = CreateButton("PrimaryButton", "NEXT", buttonRow, Kit.ButtonGreen, 64f);
        SetLayoutSize(primaryButton, 400f, 156f);
        var resultMenuButton = CreateButton("ResultMainMenuButton", "MAIN MENU", resultWindow, Kit.ButtonDark, 46f);
        SetRect((RectTransform)resultMenuButton.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 56f), new Vector2(480f, 132f));

        // ---- Kontrolcu baglantilari
        var controller = manager.AddComponent<PuzzleGameController>();
        var so = new SerializedObject(controller);
        so.FindProperty("view").objectReferenceValue = boardView;
        so.FindProperty("boosterBar").objectReferenceValue = boosterBar;
        so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("bannerText").objectReferenceValue = banner;
        so.FindProperty("goalIntroText").objectReferenceValue = goalIntro;
        so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        so.FindProperty("settingsPanel").objectReferenceValue = settings.Panel;
        so.FindProperty("resultPanel").objectReferenceValue = resultPanel;
        so.FindProperty("resultTitle").objectReferenceValue = resultTitle;
        so.FindProperty("resultInfo").objectReferenceValue = resultInfo;
        so.FindProperty("resultScore").objectReferenceValue = resultScore;
        so.FindProperty("resultReward").objectReferenceValue = resultReward;
        so.FindProperty("rewardRow").objectReferenceValue = rewardRow.gameObject;
        so.FindProperty("starRow").objectReferenceValue = starRow.gameObject;
        SetObjects(so.FindProperty("resultStars"), resultStars);
        so.FindProperty("starFull").objectReferenceValue = Kit.IconStar;
        so.FindProperty("starEmpty").objectReferenceValue = Kit.IconStarEmpty;
        so.FindProperty("primaryButton").objectReferenceValue = primaryButton;
        so.FindProperty("primaryLabel").objectReferenceValue = primaryButton.GetComponentInChildren<TextMeshProUGUI>();
        so.FindProperty("secondaryButton").objectReferenceValue = secondaryButton;
        so.FindProperty("secondaryLabel").objectReferenceValue = secondaryButton.GetComponentInChildren<TextMeshProUGUI>();
        so.FindProperty("plateButton").objectReferenceValue = plateButton;
        so.FindProperty("plateLabel").objectReferenceValue = plateLabel;
        so.FindProperty("resultMascot").objectReferenceValue = resultMascot;
        so.FindProperty("locationBackground").objectReferenceValue = locationBg;
        SetObjects(so.FindProperty("locationSprites"), new[] { Kit.BgMusicShop, Kit.BgConcertHall });
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(pauseButton.onClick, new UnityAction(controller.Pause));
        UnityEventTools.AddPersistentListener(resumeButton.onClick, new UnityAction(controller.Resume));
        UnityEventTools.AddPersistentListener(pauseSettingsButton.onClick, new UnityAction(controller.OpenSettings));
        UnityEventTools.AddPersistentListener(pauseMenuButton.onClick, new UnityAction(controller.GoToMainMenu));
        UnityEventTools.AddPersistentListener(settings.BackButton.onClick, new UnityAction(settings.Panel.Hide));
        UnityEventTools.AddPersistentListener(primaryButton.onClick, new UnityAction(controller.PrimaryButton));
        UnityEventTools.AddPersistentListener(secondaryButton.onClick, new UnityAction(controller.SecondaryButton));
        UnityEventTools.AddPersistentListener(plateButton.onClick, new UnityAction(controller.ContinueWithPlates));
        UnityEventTools.AddPersistentListener(resultMenuButton.onClick, new UnityAction(controller.GoToMainMenu));

        CreateMascotGuide(canvas, manager);

        pausePanel.gameObject.SetActive(false);
        settings.Panel.gameObject.SetActive(false);
        resultPanel.gameObject.SetActive(false);

        EditorSceneManager.SaveScene(scene, PuzzlePath);
    }

    // Tahtanin altindaki 4 karakter karti: DJ (remiks), Cadi (tek kare), Saksafoncu (2 satir), Korgi (2 sutun).
    private static PuzzleBoosterBar BuildBoosterBar(Transform canvas)
    {
        string[] labels = { "REMIX", "ZAP", "2 ROWS", "2 COLUMNS" };
        var bar = CreateRect("BoosterBar", canvas);
        SetRect(bar, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 26f), new Vector2(1040f, 250f));
        var group = bar.gameObject.AddComponent<CanvasGroup>();
        var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 18f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        var buttons = new Button[4];
        var icons = new RectTransform[4];
        var counts = new TextMeshProUGUI[4];
        var glows = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            var slot = CreateRect("Booster_" + Kit.BoosterFaceNames[i], bar);
            var bg = AddSliced(slot, Kit.Tile, Color.white);
            var button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            buttons[i] = button;

            var glow = CreateRect("Glow", slot);
            Stretch(glow, -10f);
            glows[i] = AddSliced(glow, Kit.Round, new Color(1f, 0.85f, 0.35f, 0f));
            glows[i].raycastTarget = false;

            var icon = CreateRect("Icon", slot);
            SetRect(icon, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(196f, 196f));
            var iconImage = AddImage(icon, Kit.BoosterFaces[i], Color.white);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            icons[i] = icon;

            var label = CreateText("Label", labels[i], slot, 34f, FontStyles.Bold, Kit.Cream);
            SetRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-12f, 46f));
            label.alignment = TextAlignmentOptions.Center;
            AutoSize(label, 20f);
            label.raycastTarget = false;

            var badge = CreateRect("CountBadge", slot);
            SetRect(badge, new Vector2(1f, 1f), new Vector2(1f, 1f), Center, new Vector2(-24f, -24f), new Vector2(64f, 64f));
            var badgeImage = AddImage(badge, Kit.Round, new Color(0.9f, 0.25f, 0.3f));
            badgeImage.raycastTarget = false;
            var count = CreateText("Count", "1", badge, 40f, FontStyles.Bold, Color.white);
            Stretch(count.rectTransform, 0f);
            count.alignment = TextAlignmentOptions.Center;
            count.raycastTarget = false;
            counts[i] = count;
        }

        var component = bar.gameObject.AddComponent<PuzzleBoosterBar>();
        var so = new SerializedObject(component);
        SetObjects(so.FindProperty("buttons"), buttons);
        SetObjects(so.FindProperty("icons"), icons);
        SetObjects(so.FindProperty("counts"), counts);
        SetObjects(so.FindProperty("glows"), glows);
        so.FindProperty("group").objectReferenceValue = group;
        so.ApplyModifiedPropertiesWithoutUndo();
        return component;
    }
}
