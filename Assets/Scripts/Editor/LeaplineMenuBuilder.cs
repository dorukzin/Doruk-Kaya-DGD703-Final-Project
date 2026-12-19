using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Kit = LeaplineUiKit;

// LeaplineSceneBuilder'in ana menu kismi (Tools > LEAPLINE > Build All Scenes bunu da cagirir).
// Yerlesim (1080 genislik):
//   Ust cubuk : [ayarlar] [kasa]            [arkadaslar] [REGULAR | ADVENTURE]
//   Sayfalar  : LEADERBOARD | ADVENTURE | HOME (50 bolum) | SHOP | SOON   (saga/sola kaydirilir)
//   Alt cubuk : 5 sekme, aktif olan yukari kalkar
// Arkada secili gitarin sapi ve uc tel durur; bolum haritasi bu tellerin ustune oturur.
public static partial class LeaplineSceneBuilder
{
    private const float PageWidth = 1080f;
    private const float NavBarHeight = 250f;

    private static readonly string[] PageNames = { "LeaderboardPage", "AdventurePage", "HomePage", "SoonPage", "ShopPage" };
    private static readonly string[] TabLabels = { "LEADERBOARD", "ADVENTURE", "HOME", "STORY", "SHOP" };

    private static void BuildMainMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        Transform canvas = CreateCanvas("MainMenuCanvas");
        CreateEventSystem();
        CreateBackground(canvas);
        // Arka plan: secili gitar (sap yavasca akar) ve uc tel. Ust cubuk okunsun diye ustte koyu golge.
        var menuNeck = CreateGuitarNeck(canvas, 26f);
        var menuLanes = CreateLaneField(canvas, 3);
        // Sicak muzik odasi (yapay zeka ile cizildi); gitar sadece magazada onizleme icin gorunur.
        var backdrop = CreateRect("MenuBackdrop", canvas);
        Stretch(backdrop, 0f);
        var backdropImage = AddImage(backdrop, Kit.BgMenu, Color.white);
        backdropImage.raycastTarget = false;
        var backdropFit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
        backdropFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        backdropFit.aspectRatio = Kit.BgMenu != null ? Kit.BgMenu.rect.width / Kit.BgMenu.rect.height : 9f / 16f;
        var backdropGroup = backdrop.gameObject.AddComponent<CanvasGroup>();
        backdropGroup.blocksRaycasts = false;
        if (Kit.BgMenu == null) backdrop.gameObject.SetActive(false);
        CreateTopShade(canvas, 480f);

        var manager = new GameObject("MainMenuManager");
        var controller = manager.AddComponent<MainMenuController>();

        // ---- Sayfalar: tam ekran; yatay seritte yan yana 5 sayfa. Seffaf resim bos alanda da kaydirmayi yakalar.
        var pagesRoot = CreateRect("Pages", canvas);
        Stretch(pagesRoot, 0f);
        pagesRoot.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        var pagesGroup = pagesRoot.gameObject.AddComponent<CanvasGroup>();
        AddSafeArea(pagesRoot, SafeAreaShift.Mode.Stretch);
        var strip = CreateRect("PageStrip", pagesRoot);
        SetRect(strip, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(PageWidth * PageNames.Length, 0f));
        var pages = new RectTransform[PageNames.Length];
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i] = CreateRect(PageNames[i], strip);
            SetRect(pages[i], new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(i * PageWidth, 0f), new Vector2(PageWidth, 0f));
        }
        var pager = pagesRoot.gameObject.AddComponent<MenuPager>();
        var pagerSo = new SerializedObject(pager);
        pagerSo.FindProperty("content").objectReferenceValue = strip;
        pagerSo.FindProperty("pageWidth").floatValue = PageWidth;
        pagerSo.FindProperty("startPage").intValue = MainMenuController.PageHome;
        pagerSo.ApplyModifiedPropertiesWithoutUndo();

        // ---- Ust cubuk
        var topBar = CreateRect("TopBar", canvas);
        SetRect(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), TopCenter, Vector2.zero, new Vector2(0f, 220f));
        AddSafeArea(topBar, SafeAreaShift.Mode.Top);
        var settingsButton = CreateIconButton("SettingsButton", topBar, Kit.ButtonDark, Kit.IconGear, 112f, 74f);
        SetRect((RectTransform)settingsButton.transform, TopLeft, TopLeft, TopLeft, new Vector2(36f, -56f), new Vector2(112f, 112f));
        var walletPill = CreateWalletPill("WalletPill", topBar, 48f, out TextMeshProUGUI walletText);
        SetRect(walletPill, TopLeft, TopLeft, TopLeft, new Vector2(166f, -64f), new Vector2(250f, 96f));
        var friendsButton = CreateIconButton("FriendsButton", topBar, Kit.ButtonBlue, Kit.IconFriends, 112f, 80f);
        SetRect((RectTransform)friendsButton.transform, TopRight, TopRight, TopRight, new Vector2(-514f, -56f), new Vector2(112f, 112f));
        var badge = CreateRect("FriendBadge", friendsButton.transform);
        SetRect(badge, TopRight, TopRight, Center, new Vector2(-6f, -6f), new Vector2(52f, 52f));
        AddImage(badge, Kit.Round, Kit.Hex("#E3463C"));
        var badgeText = CreateText("FriendBadgeText", "1", badge, 30f, FontStyles.Normal, Kit.Cream);
        Stretch(badgeText.rectTransform, 0f);
        badge.gameObject.SetActive(false);
        var toggle = CreateModeToggle(topBar, out Image knobImage, out TextMeshProUGUI regularLabel, out TextMeshProUGUI adventureLabel,
            out Button regularHit, out Button adventureHit);

        // ---- Alt cubuk
        var navBar = CreateNavBar(canvas, pager, out Button[] tabButtons, out MenuNavBar nav);

        // ---- Popuplar (sayfalarin ve cubuklarin ustunde)
        var levelPopup = CreateLevelPopup(canvas, manager, controller, out LevelPopupButtons popupButtons);
        var noLivesPanel = CreateNoLivesPanel(canvas, out Button noLivesShop, out Button noLivesClose);
        var friends = CreateFriendsPanel(canvas, manager, out FriendsButtons friendsButtons);
        var settings = CreateSettingsPanel(canvas, manager, true);
        var account = CreateAccountPanel(canvas, manager);
        var fameRoad = CreateFameRoadPanel(canvas, manager, out FameButtons fameButtons);
        var chestPanel = CreateChestPanel(canvas, manager, out _);
        AddRewardIcons(manager);

        // ---- Sayfa icerikleri
        var leaderboard = CreateLeaderboardPage(pages[MainMenuController.PageLeaderboard], out Button[] boardTabs, out Button retryButton);
        CreateAdventurePage(pages[MainMenuController.PageAdventure], out Button adventurePlay, out TextMeshProUGUI bestText,
            out TextMeshProUGUI rankText, out RectTransform emblem);
        var levelMap = CreateHomePage(pages[MainMenuController.PageHome], levelPopup, out Button levelButton, out TextMeshProUGUI levelText,
            out TextMeshProUGUI starsText, out SkinView marker);
        CreateLivesPill(pages[MainMenuController.PageHome]);
        var homeGold = CreateGoldPill("HomeGoldPill", pages[MainMenuController.PageHome], TopRight, new Vector2(-24f, -232f), new Vector2(250f, 92f));
        var fameBubble = CreateFameBubble(pages[MainMenuController.PageHome]);
        var shop = CreateShopPage(pages[MainMenuController.PageShop], manager, walletText, walletPill, marker, menuNeck, menuLanes, out ShopButtons shopButtons);
        CreateStoryPage(pages[MainMenuController.PageSoon], canvas, walletText);

        // ---- Oyuna gecis topu (normalde gizli) ve parcacik katmani
        var orb = CreateMenuOrb(canvas, -880f, out Button orbButton);
        Object.DestroyImmediate(orbButton.gameObject);
        orb.SetSiblingIndex(navBar.GetSiblingIndex() + 1);
        var fxLayer = CreateRect("FxLayer", canvas);
        Stretch(fxLayer, 0f);

        var shopSo = new SerializedObject(shop);
        shopSo.FindProperty("fxLayer").objectReferenceValue = fxLayer;
        shopSo.FindProperty("burstSprite").objectReferenceValue = barFillSprite;
        shopSo.ApplyModifiedPropertiesWithoutUndo();
        foreach (Object target in new Object[] { shopButtons.Store, chestPanel })
        {
            var fxSo = new SerializedObject(target);
            fxSo.FindProperty("fxLayer").objectReferenceValue = fxLayer;
            fxSo.ApplyModifiedPropertiesWithoutUndo();
        }

        var so = new SerializedObject(controller);
        so.FindProperty("pager").objectReferenceValue = pager;
        so.FindProperty("levelMap").objectReferenceValue = levelMap;
        so.FindProperty("fameRoad").objectReferenceValue = fameRoad;
        so.FindProperty("storeItems").objectReferenceValue = shopButtons.Store;
        so.FindProperty("levelPopup").objectReferenceValue = levelPopup;
        so.FindProperty("leaderboard").objectReferenceValue = leaderboard;
        so.FindProperty("shop").objectReferenceValue = shop;
        so.FindProperty("friends").objectReferenceValue = friends;
        so.FindProperty("settingsPanel").objectReferenceValue = settings.Panel;
        so.FindProperty("noLivesPanel").objectReferenceValue = noLivesPanel;
        so.FindProperty("walletText").objectReferenceValue = walletText;
        so.FindProperty("modeKnob").objectReferenceValue = knobImage.rectTransform;
        so.FindProperty("modeKnobImage").objectReferenceValue = knobImage;
        so.FindProperty("knobRegular").objectReferenceValue = Kit.ButtonGreen;
        so.FindProperty("knobAdventure").objectReferenceValue = Kit.ButtonGold;
        so.FindProperty("regularLabel").objectReferenceValue = regularLabel;
        so.FindProperty("adventureLabel").objectReferenceValue = adventureLabel;
        so.FindProperty("knobRegularX").floatValue = -112f;
        so.FindProperty("knobAdventureX").floatValue = 112f;
        so.FindProperty("friendBadge").objectReferenceValue = badge.gameObject;
        so.FindProperty("friendBadgeText").objectReferenceValue = badgeText;
        so.FindProperty("levelButtonText").objectReferenceValue = levelText;
        so.FindProperty("starsText").objectReferenceValue = starsText;
        so.FindProperty("adventureBestText").objectReferenceValue = bestText;
        so.FindProperty("adventureRankText").objectReferenceValue = rankText;
        so.FindProperty("adventureEmblem").objectReferenceValue = emblem;
        so.FindProperty("topBar").objectReferenceValue = topBar;
        so.FindProperty("navBar").objectReferenceValue = navBar;
        so.FindProperty("pagesGroup").objectReferenceValue = pagesGroup;
        so.FindProperty("lanes").objectReferenceValue = menuLanes;
        so.FindProperty("menuBackdrop").objectReferenceValue = backdropGroup;
        so.FindProperty("orb").objectReferenceValue = orb;
        so.FindProperty("fxLayer").objectReferenceValue = fxLayer;
        so.FindProperty("burstSprite").objectReferenceValue = barFillSprite;
        so.FindProperty("landColor").colorValue = Mint;
        so.FindProperty("gameSceneName").stringValue = "Game";
        so.FindProperty("gameOrbY").floatValue = PlayerY;
        so.ApplyModifiedPropertiesWithoutUndo();

        // ---- Buton baglantilari (Inspector'daki OnClick listelerinde gorunur)
        UnityEventTools.AddPersistentListener(settingsButton.onClick, new UnityAction(controller.OpenSettings));
        UnityEventTools.AddPersistentListener(friendsButton.onClick, new UnityAction(controller.OpenFriends));
        UnityEventTools.AddPersistentListener(regularHit.onClick, new UnityAction(controller.SelectRegular));
        UnityEventTools.AddPersistentListener(adventureHit.onClick, new UnityAction(controller.SelectAdventure));
        for (int i = 0; i < tabButtons.Length; i++)
            UnityEventTools.AddIntPersistentListener(tabButtons[i].onClick, new UnityAction<int>(nav.Tap), i);

        UnityEventTools.AddPersistentListener(levelButton.onClick, new UnityAction(controller.OpenCurrentLevel));
        UnityEventTools.AddPersistentListener(adventurePlay.onClick, new UnityAction(controller.PlayAdventure));
        for (int i = 0; i < boardTabs.Length; i++)
            UnityEventTools.AddIntPersistentListener(boardTabs[i].onClick, new UnityAction<int>(leaderboard.ShowTab), i);
        UnityEventTools.AddPersistentListener(retryButton.onClick, new UnityAction(leaderboard.Retry));

        for (int i = 0; i < shopButtons.Orbs.Length; i++)
            UnityEventTools.AddIntPersistentListener(shopButtons.Orbs[i].onClick, new UnityAction<int>(shop.Select), i);
        for (int i = 0; i < shopButtons.Guitars.Length; i++)
            UnityEventTools.AddIntPersistentListener(shopButtons.Guitars[i].onClick, new UnityAction<int>(shop.SelectGuitar), i);
        for (int i = 0; i < shopButtons.Tabs.Length; i++)
            UnityEventTools.AddIntPersistentListener(shopButtons.Tabs[i].onClick, new UnityAction<int>(shop.ShowTab), i);

        UnityEventTools.AddPersistentListener(homeGold.onClick, new UnityAction(controller.OpenPlateShop));
        UnityEventTools.AddPersistentListener(fameBubble.onClick, new UnityAction(controller.OpenFameRoad));
        UnityEventTools.AddPersistentListener(fameButtons.Close.onClick, new UnityAction(fameRoad.Close));
        UnityEventTools.AddPersistentListener(fameButtons.Superstar.onClick, new UnityAction(fameRoad.BuySuperstar));
        UnityEventTools.AddPersistentListener(fameButtons.Bonus.onClick, new UnityAction(fameRoad.ClaimBonus));
        UnityEventTools.AddPersistentListener(noLivesShop.onClick, new UnityAction(controller.OpenLivesShop));
        UnityEventTools.AddPersistentListener(noLivesClose.onClick, new UnityAction(controller.CloseNoLives));
        UnityEventTools.AddPersistentListener(popupButtons.Play.onClick, new UnityAction(levelPopup.Play));
        UnityEventTools.AddPersistentListener(popupButtons.Close.onClick, new UnityAction(levelPopup.Close));
        UnityEventTools.AddPersistentListener(friendsButtons.Close.onClick, new UnityAction(friends.Close));
        UnityEventTools.AddPersistentListener(friendsButtons.Copy.onClick, new UnityAction(friends.CopyName));
        UnityEventTools.AddPersistentListener(friendsButtons.Save.onClick, new UnityAction(friends.SaveName));
        UnityEventTools.AddPersistentListener(friendsButtons.Add.onClick, new UnityAction(friends.AddFriend));
        UnityEventTools.AddPersistentListener(settings.BackButton.onClick, new UnityAction(controller.CloseSettings));
        UnityEventTools.AddPersistentListener(settings.QuitButton.onClick, new UnityAction(controller.Quit));

        UnityEventTools.AddPersistentListener(settings.AccountButton.onClick, new UnityAction(account.Open));

        settings.Panel.gameObject.SetActive(false);
        noLivesPanel.gameObject.SetActive(false);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        // ROKO: ilk acilis turu ve sekme anlatimlari (her seyin ustunde).
        CreateMascotGuide(canvas, manager);
        var tourSo = new SerializedObject(controller);
        tourSo.FindProperty("guide").objectReferenceValue = manager.GetComponent<MascotGuide>();
        tourSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, MainMenuPath);
    }

    // ------------------------------------------------------------ UST CUBUK

    // Kivilcim kasasi: koyu hap, solda mucevher ikonu, sagda sayi.
    private static RectTransform CreateWalletPill(string name, Transform parent, float fontSize, out TextMeshProUGUI text)
    {
        var pill = CreateRect(name, parent);
        AddSliced(pill, Kit.Pill, Color.white);
        var icon = CreateRect(name + "Icon", pill);
        SetRect(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(44f, 2f), new Vector2(74f, 74f));
        AddImage(icon, Kit.IconGem, Color.white);
        text = CreateText(name + "Text", "0", pill, fontSize, FontStyles.Normal, Kit.Gold);
        text.fontSharedMaterial = Kit.FontOutline;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        Stretch(text.rectTransform, 0f);
        text.rectTransform.offsetMin = new Vector2(92f, 0f);
        text.rectTransform.offsetMax = new Vector2(-16f, 4f);
        return pill;
    }

    // REGULAR | ADVENTURE secici: gomulu kutu, icinde kayan buton (yesil / altin) ve iki gorunmez yarim.
    private static RectTransform CreateModeToggle(RectTransform topBar, out Image knobImage, out TextMeshProUGUI regularLabel,
        out TextMeshProUGUI adventureLabel, out Button regularHit, out Button adventureHit)
    {
        var toggle = CreateRect("ModeToggle", topBar);
        SetRect(toggle, TopRight, TopRight, TopRight, new Vector2(-36f, -60f), new Vector2(460f, 104f));
        AddSliced(toggle, Kit.Inset, Color.white);

        var knob = CreateRect("ModeKnob", toggle);
        SetRect(knob, Center, Center, Center, new Vector2(-112f, 0f), new Vector2(224f, 94f));
        knobImage = AddSliced(knob, Kit.ButtonGreen, Color.white, 1.4f);

        regularLabel = CreateText("RegularLabel", "REGULAR", toggle, 34f, FontStyles.Normal, Kit.Cream);
        regularLabel.fontSharedMaterial = Kit.FontOutline;
        SetRect(regularLabel.rectTransform, Center, Center, Center, new Vector2(-112f, 5f), new Vector2(214f, 70f));
        adventureLabel = CreateText("AdventureLabel", "ADVENTURE", toggle, 34f, FontStyles.Normal, Kit.Cream);
        adventureLabel.fontSharedMaterial = Kit.FontOutline;
        adventureLabel.alpha = 0.6f;
        SetRect(adventureLabel.rectTransform, Center, Center, Center, new Vector2(112f, 5f), new Vector2(214f, 70f));

        regularHit = CreateHitArea("RegularHit", toggle, new Vector2(0f, 0f), new Vector2(0.5f, 1f));
        adventureHit = CreateHitArea("AdventureHit", toggle, new Vector2(0.5f, 0f), new Vector2(1f, 1f));
        return toggle;
    }

    // Gorunmez tiklama alani (tiklama sesi ButtonPunch'tan gelir).
    private static Button CreateHitArea(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        var rt = CreateRect(name, parent);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        var button = rt.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        rt.gameObject.AddComponent<ButtonPunch>();
        return button;
    }

    // ------------------------------------------------------------ ALT CUBUK

    private static RectTransform CreateNavBar(Transform canvas, MenuPager pager, out Button[] tabButtons, out MenuNavBar nav)
    {
        var navBar = CreateRect("NavBar", canvas);
        SetRect(navBar, new Vector2(0f, 0f), new Vector2(1f, 0f), BottomCenter, Vector2.zero, new Vector2(0f, NavBarHeight));
        AddSafeArea(navBar, SafeAreaShift.Mode.Bottom);
        var background = CreateRect("NavBarBackground", navBar);
        Stretch(background, 0f);
        background.offsetMin = new Vector2(-24f, -60f);
        background.offsetMax = new Vector2(24f, 0f);
        var backgroundImage = AddSliced(background, Kit.NavBar, Color.white);
        backgroundImage.raycastTarget = true; // alt cubuga dokunus arkadaki sayfaya gecmesin

        var highlight = CreateRect("ActiveTabHighlight", navBar);
        SetRect(highlight, BottomCenter, BottomCenter, Center, new Vector2(0f, 136f), new Vector2(206f, 236f));
        AddSliced(highlight, Kit.ButtonPurple, Color.white);

        Sprite[] icons = { Kit.IconTrophy, Kit.IconInfinity, Kit.IconGuitar, Kit.IconStory ?? Kit.IconLock, Kit.IconBag };
        tabButtons = new Button[TabLabels.Length];
        var tabs = new RectTransform[TabLabels.Length];
        var iconRects = new RectTransform[TabLabels.Length];
        var labels = new TextMeshProUGUI[TabLabels.Length];
        for (int i = 0; i < TabLabels.Length; i++)
        {
            string id = PageNames[i].Replace("Page", "");
            var tab = CreateRect(id + "Tab", navBar);
            SetRect(tab, BottomCenter, BottomCenter, Center, new Vector2(-432f + i * 216f, 124f), new Vector2(216f, 240f));
            tab.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            tabButtons[i] = tab.gameObject.AddComponent<Button>();
            tabButtons[i].transition = Selectable.Transition.None;
            tabs[i] = tab;

            var icon = CreateRect(id + "Icon", tab);
            SetRect(icon, Center, Center, Center, new Vector2(0f, 6f), new Vector2(108f, 108f));
            AddImage(icon, icons[i], Color.white);
            iconRects[i] = icon;

            labels[i] = CreateText(id + "Label", TabLabels[i], tab, 32f, FontStyles.Normal, Kit.Cream);
            labels[i].fontSharedMaterial = Kit.FontOutline;
            AutoSize(labels[i], 18f);
            SetRect(labels[i].rectTransform, Center, Center, Center, new Vector2(0f, -82f), new Vector2(184f, 46f));
        }

        nav = navBar.gameObject.AddComponent<MenuNavBar>();
        var so = new SerializedObject(nav);
        so.FindProperty("pager").objectReferenceValue = pager;
        so.FindProperty("highlight").objectReferenceValue = highlight;
        SetObjects(so.FindProperty("tabs"), tabs);
        SetObjects(so.FindProperty("icons"), iconRects);
        SetObjects(so.FindProperty("labels"), labels);
        so.FindProperty("iconY").floatValue = 6f;
        so.FindProperty("activeLift").floatValue = 44f;
        so.FindProperty("activeScale").floatValue = 1.3f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return navBar;
    }

    // ------------------------------------------------------------ SAYFALAR

    // HOME: 50 bolumluk harita (dikey kaydirilir) + ustte yildiz sayaci + altta buyuk LEVEL butonu.
    private static LevelMap CreateHomePage(RectTransform page, LevelPopup popup, out Button levelButton, out TextMeshProUGUI levelText,
        out TextMeshProUGUI starsText, out SkinView marker)
    {
        var scrollRect = CreateRect("LevelScroll", page);
        Stretch(scrollRect, 0f);
        scrollRect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        var scroll = scrollRect.gameObject.AddComponent<NestedScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 40f;

        var content = CreateRect("LevelContent", scrollRect);
        SetRect(content, new Vector2(0f, 1f), new Vector2(1f, 1f), TopCenter, Vector2.zero, new Vector2(0f, 2000f));
        scroll.content = content;
        scroll.viewport = scrollRect;

        var dot = CreateRect("PathDotTemplate", content);
        SetRect(dot, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(24f, 24f));
        AddImage(dot, circleSprite, Color.white);
        dot.gameObject.SetActive(false);

        // Sahne etiketi sablonu (LevelMap her 10 bolumde bir kopyalar).
        var stage = CreateRect("StageLabelTemplate", content);
        SetRect(stage, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(330f, 132f));
        AddSliced(stage, Kit.Pill, Color.white);
        stage.gameObject.AddComponent<CanvasGroup>();
        var stageText = CreateText("StageLabelText", "STAGE 2\nGROOVE", stage, 54f, FontStyles.Normal, Kit.Gold);
        stageText.fontSharedMaterial = Kit.FontOutline;
        stageText.lineSpacing = -18f;
        Stretch(stageText.rectTransform, 0f);
        stageText.rectTransform.offsetMin = new Vector2(20f, 8f);
        stageText.rectTransform.offsetMax = new Vector2(-20f, -6f);
        stage.gameObject.SetActive(false);

        var node = CreateLevelNodeTemplate(content);

        // Siradaki bolumun ustunde ziplayan top (secili skin).
        var markerRect = CreateRect("CurrentLevelOrb", content);
        SetRect(markerRect, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(88f, 88f));
        var glow = CreateRect("CurrentLevelOrbGlow", markerRect);
        SetRect(glow, Center, Center, Center, Vector2.zero, new Vector2(240f, 240f));
        var glowImage = AddImage(glow, glowSprite, new Color(Mint.r, Mint.g, Mint.b, 0.45f));
        var core = CreateRect("CurrentLevelOrbCore", markerRect);
        Stretch(core, 0f);
        var coreImage = AddImage(core, circleSprite, Mint);
        marker = AddSkinView(markerRect.gameObject, coreImage, glowImage, 0.45f, -1);

        // Ustte toplam yildiz
        var starsPill = CreateRect("StarsPill", page);
        SetRect(starsPill, TopCenter, TopCenter, TopCenter, new Vector2(0f, -232f), new Vector2(290f, 92f));
        AddSliced(starsPill, Kit.Pill, Color.white);
        var starIcon = CreateRect("StarsIcon", starsPill);
        SetRect(starIcon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(46f, 2f), new Vector2(70f, 70f));
        AddImage(starIcon, Kit.IconStar, Color.white);
        starsText = CreateText("StarsText", "0 / 150", starsPill, 40f, FontStyles.Normal, Kit.Cream);
        starsText.fontSharedMaterial = Kit.FontOutline;
        Stretch(starsText.rectTransform, 0f);
        starsText.rectTransform.offsetMin = new Vector2(70f, 0f);
        starsText.rectTransform.offsetMax = new Vector2(-10f, 4f);

        // Buyuk LEVEL butonu: nefes alan bir kabin icinde (punch ile nefes birbirini bozmasin).
        var breathe = CreateRect("LevelButtonBreathe", page);
        SetRect(breathe, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, NavBarHeight + 34f), new Vector2(580f, 164f));
        var breatheComp = breathe.gameObject.AddComponent<TitleBreathe>();
        var breatheSo = new SerializedObject(breatheComp);
        breatheSo.FindProperty("scaleAmount").floatValue = 1.04f;
        breatheSo.FindProperty("duration").floatValue = 0.9f;
        breatheSo.ApplyModifiedPropertiesWithoutUndo();
        levelButton = CreateButton("LevelButton", "LEVEL 1", breathe, Kit.ButtonGreen, 76f);
        Stretch((RectTransform)levelButton.transform, 0f);
        levelText = levelButton.GetComponentInChildren<TextMeshProUGUI>();

        var map = scrollRect.gameObject.AddComponent<LevelMap>();
        var so = new SerializedObject(map);
        so.FindProperty("scroll").objectReferenceValue = scroll;
        so.FindProperty("content").objectReferenceValue = content;
        so.FindProperty("nodeTemplate").objectReferenceValue = node;
        so.FindProperty("dotTemplate").objectReferenceValue = dot;
        so.FindProperty("stageTemplate").objectReferenceValue = stage;
        so.FindProperty("marker").objectReferenceValue = markerRect;
        so.FindProperty("popup").objectReferenceValue = popup;
        so.FindProperty("pickDone").objectReferenceValue = Kit.PickGold;
        so.FindProperty("pickCurrent").objectReferenceValue = Kit.PickGreen;
        so.FindProperty("pickLocked").objectReferenceValue = Kit.PickDark;
        so.FindProperty("pickBoss").objectReferenceValue = Kit.PickRed;
        so.FindProperty("starFull").objectReferenceValue = Kit.IconStar;
        so.FindProperty("starEmpty").objectReferenceValue = Kit.IconStarEmpty;
        so.FindProperty("dotOn").colorValue = new Color(Kit.Cream.r, Kit.Cream.g, Kit.Cream.b, 0.95f);
        so.FindProperty("dotOff").colorValue = new Color(1f, 1f, 1f, 0.22f);
        so.FindProperty("spacing").floatValue = 250f;
        so.FindProperty("bottomPad").floatValue = NavBarHeight + 300f;
        so.FindProperty("topPad").floatValue = 380f;
        so.FindProperty("markerHeight").floatValue = 150f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return map;
    }

    // Bolum penasi sablonu: pena (buton) > numara / kilit, ustte tac (BOSS), altta 3 yildiz.
    private static LevelNode CreateLevelNodeTemplate(RectTransform content)
    {
        var root = CreateRect("LevelNodeTemplate", content);
        SetRect(root, BottomCenter, BottomCenter, Center, Vector2.zero, new Vector2(170f, 190f));

        var pickRect = CreateRect("Pick", root);
        SetRect(pickRect, Center, Center, Center, Vector2.zero, new Vector2(160f, 176f));
        var pick = pickRect.gameObject.AddComponent<Image>();
        pick.sprite = Kit.PickGreen;
        var button = pickRect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        pickRect.gameObject.AddComponent<ButtonPunch>();

        var number = CreateText("NumberText", "1", pickRect, 62f, FontStyles.Normal, Kit.Cream);
        number.fontSharedMaterial = Kit.FontOutline;
        SetRect(number.rectTransform, Center, Center, Center, new Vector2(0f, 20f), new Vector2(150f, 90f));

        var lockIcon = CreateRect("LockIcon", pickRect);
        SetRect(lockIcon, Center, Center, Center, new Vector2(0f, 20f), new Vector2(76f, 76f));
        AddImage(lockIcon, Kit.IconLock, Color.white);

        var crown = CreateRect("BossCrown", root);
        SetRect(crown, Center, Center, Center, new Vector2(0f, 104f), new Vector2(84f, 84f));
        AddImage(crown, Kit.IconCrown, Color.white);

        var stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var star = CreateRect($"Star{i + 1}", root);
            SetRect(star, Center, Center, Center, new Vector2((i - 1) * 48f, i == 1 ? -78f : -88f), new Vector2(50f, 50f));
            stars[i] = AddImage(star, Kit.IconStar, Color.white);
        }

        var node = root.gameObject.AddComponent<LevelNode>();
        var so = new SerializedObject(node);
        so.FindProperty("pick").objectReferenceValue = pick;
        so.FindProperty("number").objectReferenceValue = number;
        SetObjects(so.FindProperty("stars"), stars);
        so.FindProperty("lockIcon").objectReferenceValue = lockIcon.gameObject;
        so.FindProperty("crown").objectReferenceValue = crown.gameObject;
        so.FindProperty("button").objectReferenceValue = button;
        so.ApplyModifiedPropertiesWithoutUndo();
        root.gameObject.SetActive(false);
        return node;
    }

    // LEADERBOARD: ALL TIME / FRIENDS sekmeleri, cerceve icinde kayan liste, altta sabit "senin siran".
    private static LeaderboardPage CreateLeaderboardPage(RectTransform page, out Button[] tabs, out Button retry)
    {
        AddRibbon(page, "LeaderboardRibbon", "LEADERBOARD", new Vector2(0f, -250f), 700f, out _, out _);
        var tabImages = new Image[2];
        var tabLabels = new TextMeshProUGUI[2];
        tabs = new Button[2];
        string[] names = { "ALL TIME", "FRIENDS" };
        for (int i = 0; i < 2; i++)
        {
            tabs[i] = CreateButton(i == 0 ? "AllTimeTab" : "FriendsTab", names[i], page, i == 0 ? Kit.ButtonGold : Kit.ButtonDark, 42f);
            SetRect((RectTransform)tabs[i].transform, TopCenter, TopCenter, Center, new Vector2(i == 0 ? -168f : 168f, -404f), new Vector2(320f, 108f));
            tabImages[i] = tabs[i].GetComponent<Image>();
            tabLabels[i] = tabs[i].GetComponentInChildren<TextMeshProUGUI>();
        }

        var frame = CreateRect("BoardFrame", page);
        Stretch(frame, 0f);
        frame.offsetMin = new Vector2(30f, NavBarHeight + 180f);
        frame.offsetMax = new Vector2(-30f, -476f);
        AddSliced(frame, Kit.Frame, Color.white);

        var list = CreateScrollList("BoardList", frame, 30f, 12f, true, out RectTransform listContent);
        var rowTemplate = CreateLeaderboardRow(listContent, "RowTemplate");
        rowTemplate.gameObject.SetActive(false);

        var status = CreateText("BoardStatusText", "CONNECTING...", frame, 44f, FontStyles.Normal, Kit.Cream);
        status.fontSharedMaterial = Kit.FontOutline;
        SetRect(status.rectTransform, Center, Center, Center, new Vector2(0f, 40f), new Vector2(860f, 200f));
        retry = CreateButton("RetryButton", "RETRY", frame, Kit.ButtonBlue, 46f);
        SetRect((RectTransform)retry.transform, Center, Center, Center, new Vector2(0f, -120f), new Vector2(320f, 120f));

        var myRow = CreateLeaderboardRow(page, "MyRow");
        var myRect = (RectTransform)myRow.transform;
        SetRect(myRect, new Vector2(0f, 0f), new Vector2(1f, 0f), BottomCenter, new Vector2(0f, NavBarHeight + 30f), new Vector2(-60f, 124f));
        var hint = CreateText("MyRankHintText", "PLAY ADVENTURE TO GET RANKED", page, 38f, FontStyles.Normal, Kit.Muted);
        SetRect(hint.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, NavBarHeight + 60f), new Vector2(980f, 70f));

        var board = page.gameObject.AddComponent<LeaderboardPage>();
        var so = new SerializedObject(board);
        so.FindProperty("listContent").objectReferenceValue = listContent;
        so.FindProperty("rowTemplate").objectReferenceValue = rowTemplate;
        so.FindProperty("myRow").objectReferenceValue = myRow;
        so.FindProperty("myHint").objectReferenceValue = hint;
        so.FindProperty("status").objectReferenceValue = status;
        so.FindProperty("retryButton").objectReferenceValue = retry.gameObject;
        SetObjects(so.FindProperty("tabImages"), tabImages);
        SetObjects(so.FindProperty("tabLabels"), tabLabels);
        so.FindProperty("tabActive").objectReferenceValue = Kit.ButtonGold;
        so.FindProperty("tabIdle").objectReferenceValue = Kit.ButtonDark;
        so.ApplyModifiedPropertiesWithoutUndo();
        _ = list;
        return board;
    }

    // Tablo satiri: kart > sira rozeti (+ tac) > isim > skor.
    private static LeaderboardRow CreateLeaderboardRow(Transform parent, string name)
    {
        var root = CreateRect(name, parent);
        root.sizeDelta = new Vector2(0f, 112f);
        var layout = root.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 112f;
        layout.preferredHeight = 112f;
        var background = AddSliced(root, Kit.Tile, Color.white);

        var badge = CreateRect("RankBadge", root);
        SetRect(badge, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(70f, 0f), new Vector2(84f, 84f));
        var badgeImage = AddImage(badge, Kit.Round, Kit.Deep);
        var rank = CreateText("RankText", "1", badge, 40f, FontStyles.Normal, Kit.Cream);
        AutoSize(rank, 24f);
        Stretch(rank.rectTransform, 6f);
        var crown = CreateRect("RankCrown", badge);
        SetRect(crown, Center, Center, Center, new Vector2(-26f, 40f), new Vector2(56f, 56f));
        crown.localEulerAngles = new Vector3(0f, 0f, 24f);
        AddImage(crown, Kit.IconCrown, Color.white);

        var playerName = CreateText("NameText", "PLAYER", root, 40f, FontStyles.Normal, Kit.Cream);
        playerName.fontSharedMaterial = Kit.FontOutline;
        playerName.alignment = TextAlignmentOptions.MidlineLeft;
        playerName.overflowMode = TextOverflowModes.Ellipsis;
        AutoSize(playerName, 26f);
        Stretch(playerName.rectTransform, 0f);
        playerName.rectTransform.offsetMin = new Vector2(132f, 10f);
        playerName.rectTransform.offsetMax = new Vector2(-240f, -6f);

        var score = CreateText("ScoreText", "0", root, 46f, FontStyles.Normal, Kit.Gold);
        score.fontSharedMaterial = Kit.FontOutline;
        score.alignment = TextAlignmentOptions.MidlineRight;
        SetRect(score.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 3f), new Vector2(220f, 80f));

        var row = root.gameObject.AddComponent<LeaderboardRow>();
        var so = new SerializedObject(row);
        so.FindProperty("background").objectReferenceValue = background;
        so.FindProperty("rowSprite").objectReferenceValue = Kit.Tile;
        so.FindProperty("meSprite").objectReferenceValue = Kit.ButtonGold;
        so.FindProperty("badge").objectReferenceValue = badgeImage;
        so.FindProperty("rank").objectReferenceValue = rank;
        so.FindProperty("crown").objectReferenceValue = crown.gameObject;
        so.FindProperty("playerName").objectReferenceValue = playerName;
        so.FindProperty("score").objectReferenceValue = score;
        so.FindProperty("goldColor").colorValue = Kit.Gold;
        so.FindProperty("silverColor").colorValue = Kit.Hex("#DDF4F1");
        so.FindProperty("bronzeColor").colorValue = Kit.Hex("#E89B5E");
        so.FindProperty("plainColor").colorValue = Kit.Deep;
        so.FindProperty("medalText").colorValue = Kit.Ink;
        so.FindProperty("plainText").colorValue = Kit.Cream;
        so.ApplyModifiedPropertiesWithoutUndo();
        return row;
    }

    // ADVENTURE: buyuk sonsuzluk amblemi, rekor ve dunya sirasi kartlari, buyuk PLAY.
    private static void CreateAdventurePage(RectTransform page, out Button play, out TextMeshProUGUI best, out TextMeshProUGUI rank,
        out RectTransform emblem)
    {
        AddRibbon(page, "AdventureRibbon", "ADVENTURE", new Vector2(0f, -250f), 640f, out _, out _);

        var glow = CreateRect("EmblemGlow", page);
        SetRect(glow, Center, Center, Center, new Vector2(0f, 300f), new Vector2(760f, 760f));
        AddImage(glow, glowSprite, new Color(Kit.Gold.r, Kit.Gold.g, Kit.Gold.b, 0.35f));
        glow.gameObject.AddComponent<TitleBreathe>();
        var float_ = CreateRect("EmblemFloat", page);
        SetRect(float_, Center, Center, Center, new Vector2(0f, 300f), new Vector2(430f, 430f));
        float_.gameObject.AddComponent<TitleBreathe>();
        emblem = CreateRect("Emblem", float_);
        Stretch(emblem, 0f);
        AddImage(emblem, Kit.IconInfinity, Color.white);

        var subtitle = CreateText("AdventureTitleText", "ENDLESS RUN", page, 70f, FontStyles.Normal, Kit.Cream);
        SetRect(subtitle.rectTransform, Center, Center, Center, new Vector2(0f, 40f), new Vector2(980f, 100f));
        var tagline = CreateText("AdventureTaglineText", "BEAT YOUR RECORD AND CLIMB THE WORLD RANKING", page, 32f, FontStyles.Normal, Kit.Muted);
        SetRect(tagline.rectTransform, Center, Center, Center, new Vector2(0f, -26f), new Vector2(980f, 50f));

        best = CreateStatTile(page, "BestTile", "BEST", new Vector2(-216f, -170f));
        rank = CreateStatTile(page, "RankTile", "WORLD RANK", new Vector2(216f, -170f));

        play = CreateButton("AdventurePlayButton", "PLAY", page, Kit.ButtonGreen, 88f);
        SetRect((RectTransform)play.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, NavBarHeight + 40f), new Vector2(620f, 180f));
    }

    private static TextMeshProUGUI CreateStatTile(RectTransform page, string name, string title, Vector2 position)
    {
        var tile = CreateRect(name, page);
        SetRect(tile, Center, Center, Center, position, new Vector2(412f, 200f));
        AddSliced(tile, Kit.Tile, Color.white);
        var label = CreateText(name + "Title", title, tile, 34f, FontStyles.Normal, Kit.Muted);
        SetRect(label.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -22f), new Vector2(380f, 50f));
        var value = CreateText(name + "Value", "0", tile, 76f, FontStyles.Normal, Kit.Gold);
        value.fontSharedMaterial = Kit.FontOutline;
        AutoSize(value, 40f);
        SetRect(value.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -76f), new Vector2(380f, 100f));
        return value;
    }

    // SHOP: eski magaza paneli artik bir sayfa (ORBS / GUITARS, 2x3 kart). Kasa ust cubukta.
    private static ShopMenu CreateShopPage(RectTransform page, GameObject manager, TextMeshProUGUI walletText, RectTransform walletPill,
        SkinView menuOrb, GuitarNeck menuNeck, LaneField menuLanes, out ShopButtons buttons)
    {
        buttons = new ShopButtons();
        StoreItems storeItems;
        AddRibbon(page, "ShopRibbon", "SHOP", new Vector2(0f, -250f), 520f, out _, out _);

        string[] tabNames = { "PICKS", "GUITARS", "STORE" };
        string[] tabIds = { "TabOrbsButton", "TabGuitarsButton", "TabLivesButton" };
        var tabBackgrounds = new Image[3];
        var tabLabels = new TextMeshProUGUI[3];
        buttons.Tabs = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            buttons.Tabs[i] = CreateButton(tabIds[i], tabNames[i], page, i == 0 ? Kit.ButtonGold : Kit.ButtonDark, 40f);
            SetRect((RectTransform)buttons.Tabs[i].transform, TopCenter, TopCenter, Center, new Vector2((i - 1) * 330f, -404f), new Vector2(310f, 108f));
            tabBackgrounds[i] = buttons.Tabs[i].GetComponent<Image>();
            tabLabels[i] = buttons.Tabs[i].GetComponentInChildren<TextMeshProUGUI>();
        }

        var orbPage = CreateRect("OrbCards", page);
        Stretch(orbPage, 0f);
        var guitarPage = CreateRect("GuitarCards", page);
        Stretch(guitarPage, 0f);

        var skins = AssetDatabase.LoadAssetAtPath<SkinLibrary>(SkinLibraryPath);
        int orbCount = skins != null ? skins.Count : 0;
        var orbCards = new ShopCard[orbCount];
        buttons.Orbs = new Button[orbCount];
        for (int i = 0; i < orbCount; i++)
            orbCards[i] = CreateOrbCard(orbPage, i, ShopCardPosition(i), out buttons.Orbs[i]);

        var guitars = AssetDatabase.LoadAssetAtPath<GuitarLibrary>(LeaplineGuitarArt.LibraryPath);
        int guitarCount = guitars != null ? guitars.Count : 0;
        var guitarCards = new ShopCard[guitarCount];
        buttons.Guitars = new Button[guitarCount];
        for (int i = 0; i < guitarCount; i++)
            guitarCards[i] = CreateGuitarCard(guitarPage, i, guitars.Get(i), ShopCardPosition(i), out buttons.Guitars[i]);
        guitarPage.gameObject.SetActive(false);

        // MAGAZA sekmesi (plak ile can, guclendirici, sandik; TL ile plak paketleri ve Superstar).
        storeItems = CreateStoreList(page, out RectTransform livesPage, out _);
        livesPage.gameObject.SetActive(false);
        CreateGoldPill("ShopGoldPill", page, TopRight, new Vector2(-24f, -232f), new Vector2(240f, 92f));

        var info = CreateText("ShopInfoText", "SPEND YOUR NOTES ON NEW PICKS AND GUITARS", page, 30f, FontStyles.Normal, Kit.Muted);
        SetRect(info.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, NavBarHeight + 24f), new Vector2(980f, 50f));

        var shop = manager.AddComponent<ShopMenu>();
        var so = new SerializedObject(shop);
        so.FindProperty("panel").objectReferenceValue = null;
        SetObjects(so.FindProperty("cards"), orbCards);
        SetObjects(so.FindProperty("guitarCards"), guitarCards);
        so.FindProperty("orbPage").objectReferenceValue = orbPage;
        so.FindProperty("guitarPage").objectReferenceValue = guitarPage;
        so.FindProperty("livesPage").objectReferenceValue = livesPage;
        SetObjects(so.FindProperty("tabBackgrounds"), tabBackgrounds);
        SetObjects(so.FindProperty("tabLabels"), tabLabels);
        so.FindProperty("tabActiveSprite").objectReferenceValue = Kit.ButtonGold;
        so.FindProperty("tabIdleSprite").objectReferenceValue = Kit.ButtonDark;
        so.FindProperty("tabActiveText").colorValue = Kit.Cream;
        so.FindProperty("tabIdleText").colorValue = new Color(Kit.Cream.r, Kit.Cream.g, Kit.Cream.b, 0.7f);
        so.FindProperty("walletText").objectReferenceValue = walletText;
        so.FindProperty("walletPill").objectReferenceValue = walletPill;
        so.FindProperty("menuWalletText").objectReferenceValue = null;
        so.FindProperty("menuOrb").objectReferenceValue = menuOrb;
        so.FindProperty("menuNeck").objectReferenceValue = menuNeck;
        so.FindProperty("menuLanes").objectReferenceValue = menuLanes;
        so.FindProperty("sparkColor").colorValue = Kit.Gold;
        so.FindProperty("denyColor").colorValue = Kit.Hex("#FF6E5E");
        so.ApplyModifiedPropertiesWithoutUndo();
        buttons.Store = storeItems;
        return shop;
    }

    // Can karti: solda buyuk kalp (ustunde 10 / ∞), ortada baslik + aciklama, sagda fiyat butonu.
    private static RectTransform CreateLivesCard(RectTransform parent, string name, string title, string info, string badge, int price,
        Vector2 position, Sprite buttonSprite, out Button buy, out TextMeshProUGUI priceText)
    {
        var card = CreateRect(name, parent);
        SetRect(card, TopCenter, TopCenter, Center, position, new Vector2(960f, 300f));
        AddSliced(card, Kit.Tile, Color.white, 1.2f);
        var heart = CreateRect(name + "Heart", card);
        SetRect(heart, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(140f, 6f), new Vector2(190f, 190f));
        AddImage(heart, Kit.IconHeart, Color.white);
        var badgeText = CreateText(name + "Badge", badge, heart, 76f, FontStyles.Normal, Kit.Cream);
        badgeText.fontSharedMaterial = Kit.FontOutline;
        Stretch(badgeText.rectTransform, 0f);
        badgeText.rectTransform.offsetMin = new Vector2(0f, 10f);
        var titleText = CreateText(name + "Title", title, card, 50f, FontStyles.Normal, Kit.Cream);
        titleText.fontSharedMaterial = Kit.FontOutline;
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        AutoSize(titleText, 30f);
        SetRect(titleText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(262f, 52f), new Vector2(390f, 110f));
        var infoText = CreateText(name + "Info", info, card, 30f, FontStyles.Normal, Kit.Muted);
        infoText.alignment = TextAlignmentOptions.TopLeft;
        AutoSize(infoText, 20f);
        SetRect(infoText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(262f, -46f), new Vector2(390f, 90f));

        buy = CreateButton(name + "BuyButton", price.ToString(), card, buttonSprite, 52f);
        SetRect((RectTransform)buy.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(270f, 140f));
        priceText = buy.GetComponentInChildren<TextMeshProUGUI>();
        priceText.rectTransform.offsetMin += new Vector2(70f, 0f);
        var gem = CreateRect(name + "Gem", buy.transform);
        SetRect(gem, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(62f, 6f), new Vector2(68f, 68f));
        AddImage(gem, Kit.IconGem, Color.white);
        return card;
    }

    // Ana sayfa: kalp + can sayisi + sonraki can sayaci (LivesBadge).
    private static void CreateLivesPill(RectTransform page)
    {
        var pill = CreateRect("LivesPill", page);
        SetRect(pill, TopLeft, TopLeft, TopLeft, new Vector2(30f, -232f), new Vector2(300f, 92f));
        AddSliced(pill, Kit.Pill, Color.white);
        var heart = CreateRect("LivesHeart", pill);
        SetRect(heart, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(48f, 2f), new Vector2(82f, 82f));
        AddImage(heart, Kit.IconHeart, Color.white);
        var count = CreateText("LivesCountText", "10", heart, 40f, FontStyles.Normal, Kit.Cream);
        count.fontSharedMaterial = Kit.FontOutline;
        Stretch(count.rectTransform, 0f);
        count.rectTransform.offsetMin = new Vector2(0f, 6f);
        var timer = CreateText("LivesTimerText", "FULL", pill, 38f, FontStyles.Normal, Kit.Cream);
        timer.fontSharedMaterial = Kit.FontOutline;
        AutoSize(timer, 22f);
        Stretch(timer.rectTransform, 0f);
        timer.rectTransform.offsetMin = new Vector2(96f, 0f);
        timer.rectTransform.offsetMax = new Vector2(-16f, 4f);
        var badge = pill.gameObject.AddComponent<LivesBadge>();
        var so = new SerializedObject(badge);
        so.FindProperty("countText").objectReferenceValue = count;
        so.FindProperty("timerText").objectReferenceValue = timer;
        so.FindProperty("heart").objectReferenceValue = heart;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Can bitince: kalp, sonraki can sayaci, MAGAZA butonu.
    private static PanelAnimator CreateNoLivesPanel(Transform canvas, out Button shopButton, out Button closeButton)
    {
        var panel = CreatePanel(canvas, "NoLivesPanel", new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.7f), out RectTransform window);
        AddRibbon(window, "NoLivesRibbon", "NO LIVES", new Vector2(0f, 34f), 620f, out _, out _);
        closeButton = AddCloseButton(window);
        var heart = CreateRect("NoLivesHeart", window);
        SetRect(heart, TopCenter, TopCenter, Center, new Vector2(0f, -230f), new Vector2(200f, 200f));
        AddImage(heart, Kit.IconHeart, new Color(1f, 1f, 1f, 0.55f));
        var zero = CreateText("NoLivesZero", "0", heart, 90f, FontStyles.Normal, Kit.Cream);
        zero.fontSharedMaterial = Kit.FontOutline;
        Stretch(zero.rectTransform, 0f);
        zero.rectTransform.offsetMin = new Vector2(0f, 12f);
        var timer = CreateText("NoLivesTimerText", "NEXT LIFE IN 44:59", window, 48f, FontStyles.Normal, Kit.Cream);
        AutoSize(timer, 28f);
        SetRect(timer.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -350f), new Vector2(760f, 70f));
        var badge = timer.gameObject.AddComponent<LivesBadge>();
        var so = new SerializedObject(badge);
        so.FindProperty("timerText").objectReferenceValue = timer;
        so.FindProperty("timerFormat").stringValue = "NEXT LIFE IN {0}";
        so.ApplyModifiedPropertiesWithoutUndo();
        shopButton = CreateButton("NoLivesShopButton", "SHOP", window, Kit.ButtonGreen, 64f);
        SetRect((RectTransform)shopButton.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 56f), new Vector2(520f, 150f));
        return panel;
    }

    // 2 sutun x 3 satir, sekmelerin altindan baslar.
    private static Vector2 ShopCardPosition(int index) => new Vector2(index % 2 == 0 ? -222f : 222f, -496f - (index / 2) * 300f);

    // HIKAYE: 10 perde karti (kayan liste) + ROKO'lu okuma paneli.
    private static StoryPage CreateStoryPage(RectTransform page, Transform canvas, TextMeshProUGUI walletText)
    {
        // Ust: ROKO'nun galibiyet resmi (sahne isigi gibi sicak bir parlamanin onunde). Alt: perde listesi.
        var heroGlow = CreateRect("StoryHeroGlow", page);
        SetRect(heroGlow, TopCenter, TopCenter, Center, new Vector2(0f, -470f), new Vector2(900f, 520f));
        AddImage(heroGlow, glowSprite, new Color(1f, 0.82f, 0.45f, 0.45f)).raycastTarget = false;
        heroGlow.gameObject.AddComponent<TitleBreathe>();
        var hero = CreateRect("StoryHero", page);
        SetRect(hero, TopCenter, TopCenter, Center, new Vector2(0f, -470f), new Vector2(980f, 440f));
        var heroImage = AddImage(hero, Kit.MascotVictory, Color.white);
        heroImage.preserveAspect = true;
        heroImage.raycastTarget = false;
        if (Kit.MascotVictory == null) hero.gameObject.SetActive(false);
        AddRibbon(page, "StoryRibbon", "STORY", new Vector2(0f, -250f), 640f, out _, out _);
        var frame = CreateRect("StoryFrame", page);
        Stretch(frame, 0f);
        frame.offsetMin = new Vector2(30f, NavBarHeight + 150f);
        frame.offsetMax = new Vector2(-30f, -700f);
        AddSliced(frame, Kit.Frame, Color.white);
        CreateScrollList("StoryList", frame, 26f, 16f, true, out RectTransform content);

        int n = StoryBook.ActCount;
        var reads = new Button[n];
        var readLabels = new TextMeshProUGUI[n];
        var titles = new TextMeshProUGUI[n];
        var statuses = new TextMeshProUGUI[n];
        var cards = new Image[n];
        var locks = new GameObject[n];
        for (int i = 0; i < n; i++)
        {
            var card = CreateRect($"Act{i + 1}", content);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 190f;
            cards[i] = AddSliced(card, Kit.Tile, Color.white, 1.3f);

            var badge = CreateRect("Badge", card);
            SetRect(badge, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(96f, 0f), new Vector2(140f, 140f));
            AddImage(badge, Kit.IconStory, Color.white);
            var lockIcon = CreateRect("Lock", badge);
            SetRect(lockIcon, BottomRight, BottomRight, Center, new Vector2(-14f, 14f), new Vector2(72f, 72f));
            AddImage(lockIcon, Kit.IconLock, Color.white);
            locks[i] = lockIcon.gameObject;

            titles[i] = CreateText("Title", "ACT 1", card, 44f, FontStyles.Normal, Kit.Cream);
            titles[i].fontSharedMaterial = Kit.FontOutline;
            titles[i].alignment = TextAlignmentOptions.TopLeft;
            AutoSize(titles[i], 26f);
            SetRect(titles[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), TopLeft, new Vector2(186f, -20f), new Vector2(-470f, 110f));

            statuses[i] = CreateText("Status", "", card, 34f, FontStyles.Normal, Kit.Gold);
            statuses[i].alignment = TextAlignmentOptions.BottomLeft;
            AutoSize(statuses[i], 22f);
            SetRect(statuses[i].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), BottomLeft, new Vector2(186f, 18f), new Vector2(-220f, 50f));

            reads[i] = CreateButton("ReadButton", "READ", card, Kit.ButtonGreen, 42f);
            SetRect((RectTransform)reads[i].transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Center, new Vector2(-150f, 0f), new Vector2(250f, 120f));
            readLabels[i] = reads[i].GetComponentInChildren<TextMeshProUGUI>();
        }

        // Okuma paneli: ustte ROKO portresi ve perde basligi, ortada genis krem kagit kart (koyu, buyuk yazi:
        // uzun hikaye de rahat okunur), altta odul ve SOVU BASLAT.
        var panel = CreatePanel(canvas, "StoryPanel", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.88f), out RectTransform window);
        AddRibbon(window, "StoryPanelRibbon", "STORY", new Vector2(0f, 34f), 640f, out _, out _);
        var mascot = CreateRect("StoryMascot", window);
        SetRect(mascot, TopLeft, TopLeft, Center, new Vector2(190f, -250f), new Vector2(280f, 280f));
        var mascotRing = CreateRect("StoryMascotRing", mascot);
        SetRect(mascotRing, Center, Center, Center, Vector2.zero, new Vector2(270f, 270f));
        AddImage(mascotRing, circleSprite, Kit.Hex("#F2C35A")).raycastTarget = false;
        var mascotBack = CreateRect("StoryMascotBack", mascot);
        SetRect(mascotBack, Center, Center, Center, Vector2.zero, new Vector2(252f, 252f));
        AddImage(mascotBack, circleSprite, Kit.Hex("#5A2E22")).raycastTarget = false;
        var mascotFace = CreateRect("StoryMascotFace", mascot);
        SetRect(mascotFace, Center, Center, Center, new Vector2(0f, 6f), new Vector2(268f, 268f));
        var mascotImage = AddImage(mascotFace, Kit.MascotHappy, Color.white);
        mascotImage.preserveAspect = true;
        mascotImage.raycastTarget = false;
        if (Kit.MascotHappy == null) mascot.gameObject.SetActive(false);
        var panelTitle = CreateText("StoryPanelTitle", "ACT 1", window, 54f, FontStyles.Normal, Kit.Gold);
        panelTitle.fontSharedMaterial = Kit.FontOutline;
        panelTitle.alignment = TextAlignmentOptions.MidlineLeft;
        AutoSize(panelTitle, 30f);
        SetRect(panelTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), TopLeft, new Vector2(360f, -170f), new Vector2(-400f, 160f));
        var bubble = CreateRect("StoryBubble", window);
        Stretch(bubble, 0f);
        bubble.offsetMin = new Vector2(40f, 230f);
        bubble.offsetMax = new Vector2(-40f, -420f);
        AddSliced(bubble, Kit.Paper, Color.white, 1.2f);
        var tail = CreateRect("StoryBubbleTail", bubble);
        SetRect(tail, TopLeft, TopLeft, Center, new Vector2(150f, 4f), new Vector2(56f, 56f));
        tail.localEulerAngles = new Vector3(0f, 0f, 45f);
        AddImage(tail, null, Kit.Hex("#FFF8EA")).raycastTarget = false;
        tail.SetAsFirstSibling();
        var panelText = CreateText("StoryPanelText", "", bubble, 44f, FontStyles.Normal, Kit.Ink);
        panelText.fontSharedMaterial = Kit.FontSoft;
        panelText.alignment = TextAlignmentOptions.TopLeft;
        panelText.lineSpacing = 12f;
        AutoSize(panelText, 32f);
        Stretch(panelText.rectTransform, 44f);
        var reward = CreateText("StoryPanelReward", "+50", window, 50f, FontStyles.Normal, Kit.Gold);
        reward.fontSharedMaterial = Kit.FontOutline;
        SetRect(reward.rectTransform, BottomLeft, BottomLeft, Center, new Vector2(190f, 118f), new Vector2(300f, 80f));
        var continueButton = CreateButton("StoryContinueButton", "CONTINUE", window, Kit.ButtonGreen, 56f);
        SetRect((RectTransform)continueButton.transform, BottomRight, BottomRight, BottomCenter, new Vector2(-290f, 48f), new Vector2(460f, 140f));

        var story = page.gameObject.AddComponent<StoryPage>();
        var so = new SerializedObject(story);
        SetObjects(so.FindProperty("readButtons"), reads);
        SetObjects(so.FindProperty("readLabels"), readLabels);
        SetObjects(so.FindProperty("titleTexts"), titles);
        SetObjects(so.FindProperty("statusTexts"), statuses);
        SetObjects(so.FindProperty("cardImages"), cards);
        SetObjects(so.FindProperty("lockIcons"), locks);
        so.FindProperty("storyPanel").objectReferenceValue = panel;
        so.FindProperty("panelTitle").objectReferenceValue = panelTitle;
        so.FindProperty("panelText").objectReferenceValue = panelText;
        so.FindProperty("panelReward").objectReferenceValue = reward;
        so.FindProperty("continueButton").objectReferenceValue = continueButton;
        so.FindProperty("panelMascot").objectReferenceValue = mascot;
        so.FindProperty("walletText").objectReferenceValue = walletText;
        so.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);
        return story;
    }

    // SOON: buyuk kilit ve yakinda gelecek modlar (artik kullanilmiyor; HIKAYE yerini aldi).
    private static void CreateSoonPage(RectTransform page)
    {
        AddRibbon(page, "SoonRibbon", "COMING SOON", new Vector2(0f, -250f), 720f, out _, out _);

        var glow = CreateRect("LockGlow", page);
        SetRect(glow, Center, Center, Center, new Vector2(0f, 330f), new Vector2(640f, 640f));
        AddImage(glow, glowSprite, new Color(Kit.Violet.r, Kit.Violet.g, Kit.Violet.b, 0.4f));
        glow.gameObject.AddComponent<TitleBreathe>();
        var lockRect = CreateRect("BigLock", page);
        SetRect(lockRect, Center, Center, Center, new Vector2(0f, 330f), new Vector2(330f, 330f));
        AddImage(lockRect, Kit.IconLock, Color.white);
        lockRect.gameObject.AddComponent<TitleBreathe>();

        var title = CreateText("SoonTitleText", "NEW MODES ARE TUNING UP", page, 58f, FontStyles.Normal, Kit.Cream);
        SetRect(title.rectTransform, Center, Center, Center, new Vector2(0f, 80f), new Vector2(1000f, 90f));

        string[] teasers = { "DAILY RIFF  -  ONE NEW TRACK EVERY DAY", "DUEL  -  RACE A FRIEND LIVE", "SONG PACKS  -  NEW GUITARS AND BEATS" };
        for (int i = 0; i < teasers.Length; i++)
        {
            var row = CreateRect($"Teaser{i + 1}", page);
            SetRect(row, Center, Center, Center, new Vector2(0f, -60f - i * 136f), new Vector2(880f, 116f));
            AddSliced(row, Kit.Inset, Color.white);
            var icon = CreateRect($"Teaser{i + 1}Lock", row);
            SetRect(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(64f, 0f), new Vector2(60f, 60f));
            AddImage(icon, Kit.IconLock, new Color(1f, 1f, 1f, 0.8f));
            var text = CreateText($"Teaser{i + 1}Text", teasers[i], row, 34f, FontStyles.Normal, Kit.Muted);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            AutoSize(text, 22f);
            Stretch(text.rectTransform, 0f);
            text.rectTransform.offsetMin = new Vector2(116f, 0f);
            text.rectTransform.offsetMax = new Vector2(-30f, 0f);
        }
    }

    // ------------------------------------------------------------ POPUPLAR

    private class LevelPopupButtons
    {
        public Button Play;
        public Button Close;
    }

    // Bolum karti: serit (LEVEL N), sahne + bolum adi, hedef kutusu, kural etiketleri, yildizlar, odul, PLAY.
    private static LevelPopup CreateLevelPopup(Transform canvas, GameObject manager, MainMenuController controller, out LevelPopupButtons buttons)
    {
        buttons = new LevelPopupButtons();
        var panel = CreatePanel(canvas, "LevelPanel", new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.78f), out RectTransform window);
        AddRibbon(window, "LevelRibbon", "LEVEL 1", new Vector2(0f, 34f), 660f, out TextMeshProUGUI title, out Image ribbon);
        buttons.Close = AddCloseButton(window);

        var subtitle = CreateText("LevelSubtitleText", "WARM UP - FIRST PLUCK", window, 36f, FontStyles.Normal, Kit.Muted);
        SetRect(subtitle.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -110f), new Vector2(860f, 56f));

        var goalBox = CreateRect("GoalBox", window);
        SetRect(goalBox, TopCenter, TopCenter, TopCenter, new Vector2(0f, -186f), new Vector2(820f, 180f));
        AddSliced(goalBox, Kit.Inset, Color.white);
        var goalLabel = CreateText("GoalLabel", "GOAL", goalBox, 30f, FontStyles.Normal, Kit.Gold);
        SetRect(goalLabel.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -14f), new Vector2(400f, 44f));
        var goal = CreateText("GoalText", "PLAY THE SONG TO THE FINAL CHORD", goalBox, 54f, FontStyles.Normal, Kit.Cream);
        goal.fontSharedMaterial = Kit.FontOutline;
        AutoSize(goal, 30f);
        Stretch(goal.rectTransform, 0f);
        goal.rectTransform.offsetMin = new Vector2(30f, 14f);
        goal.rectTransform.offsetMax = new Vector2(-30f, -52f);

        // Kural etiketleri: ortalanmis yatay satir, her etiket kendi genisliginde hap.
        var tagRow = CreateRect("TagRow", window);
        SetRect(tagRow, TopCenter, TopCenter, TopCenter, new Vector2(0f, -392f), new Vector2(880f, 66f));
        var rowLayout = tagRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.spacing = 12f;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        var chip = CreateRect("TagTemplate", tagRow);
        AddSliced(chip, Kit.Pill, Color.white, 1.5f);
        var chipLayout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
        chipLayout.padding = new RectOffset(26, 26, 8, 10);
        chipLayout.childControlWidth = true;
        chipLayout.childControlHeight = true;
        var chipFit = chip.gameObject.AddComponent<LayoutElement>();
        chipFit.minHeight = 62f;
        var chipText = CreateText("TagText", "FAST", chip, 28f, FontStyles.Normal, Kit.Gold);
        chipText.textWrappingMode = TextWrappingModes.NoWrap;
        chip.gameObject.SetActive(false);

        var stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var star = CreateRect($"BestStar{i + 1}", window);
            SetRect(star, TopCenter, TopCenter, Center, new Vector2((i - 1) * 130f, i == 1 ? -540f : -556f), new Vector2(i == 1 ? 130f : 112f, i == 1 ? 130f : 112f));
            stars[i] = AddImage(star, Kit.IconStarEmpty, Color.white);
        }

        var rewardPill = CreateRect("RewardPill", window);
        SetRect(rewardPill, TopCenter, TopCenter, Center, new Vector2(330f, -548f), new Vector2(230f, 90f));
        AddSliced(rewardPill, Kit.Pill, Color.white);
        var gem = CreateRect("RewardIcon", rewardPill);
        SetRect(gem, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(44f, 2f), new Vector2(68f, 68f));
        AddImage(gem, Kit.IconGem, Color.white);
        var reward = CreateText("RewardText", "+12", rewardPill, 44f, FontStyles.Normal, Kit.Gold);
        reward.fontSharedMaterial = Kit.FontOutline;
        Stretch(reward.rectTransform, 0f);
        reward.rectTransform.offsetMin = new Vector2(80f, 0f);
        reward.rectTransform.offsetMax = new Vector2(-12f, 4f);

        var picker = CreateBoosterPicker(window, manager, out _);

        buttons.Play = CreateButton("LevelPlayButton", "PLAY", window, Kit.ButtonGreen, 80f);
        SetRect((RectTransform)buttons.Play.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 56f), new Vector2(540f, 166f));

        var popup = manager.AddComponent<LevelPopup>();
        var so = new SerializedObject(popup);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("menu").objectReferenceValue = controller;
        so.FindProperty("ribbon").objectReferenceValue = ribbon;
        so.FindProperty("ribbonNormal").colorValue = Color.white;
        so.FindProperty("ribbonBoss").colorValue = Kit.Hex("#FF7A6E");
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("subtitle").objectReferenceValue = subtitle;
        so.FindProperty("goal").objectReferenceValue = goal;
        so.FindProperty("tagRow").objectReferenceValue = tagRow;
        so.FindProperty("tagTemplate").objectReferenceValue = chip;
        SetObjects(so.FindProperty("stars"), stars);
        so.FindProperty("starFull").objectReferenceValue = Kit.IconStar;
        so.FindProperty("starEmpty").objectReferenceValue = Kit.IconStarEmpty;
        so.FindProperty("reward").objectReferenceValue = reward;
        so.FindProperty("boosters").objectReferenceValue = picker;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.gameObject.SetActive(false);
        return popup;
    }

    private class FriendsButtons
    {
        public Button Close;
        public Button Copy;
        public Button Save;
        public Button Add;
    }

    // Arkadaslar: adin + COPY, isim degistir, NAME#1234 ile ekle, durum yazisi, istekler + arkadas listesi.
    private static FriendsPanel CreateFriendsPanel(Transform canvas, GameObject manager, out FriendsButtons buttons)
    {
        buttons = new FriendsButtons();
        var panel = CreatePanel(canvas, "FriendsPanel", new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.86f), out RectTransform window);
        AddRibbon(window, "FriendsRibbon", "FRIENDS", new Vector2(0f, 34f), 600f, out _, out _);
        buttons.Close = AddCloseButton(window);

        var nameLabel = CreateText("YourNameLabel", "YOUR NAME", window, 32f, FontStyles.Normal, Kit.Muted);
        nameLabel.alignment = TextAlignmentOptions.MidlineLeft;
        SetRect(nameLabel.rectTransform, TopLeft, TopLeft, TopLeft, new Vector2(64f, -104f), new Vector2(600f, 50f));
        var nameBox = CreateRect("YourNameBox", window);
        SetRect(nameBox, TopLeft, TopLeft, TopLeft, new Vector2(50f, -156f), new Vector2(640f, 104f));
        AddSliced(nameBox, Kit.Inset, Color.white);
        var myName = CreateText("YourNameText", "CONNECTING...", nameBox, 42f, FontStyles.Normal, Kit.Gold);
        myName.fontSharedMaterial = Kit.FontOutline;
        myName.alignment = TextAlignmentOptions.MidlineLeft;
        AutoSize(myName, 24f);
        Stretch(myName.rectTransform, 0f);
        myName.rectTransform.offsetMin = new Vector2(28f, 0f);
        myName.rectTransform.offsetMax = new Vector2(-20f, 0f);
        buttons.Copy = CreateButton("CopyNameButton", "COPY", window, Kit.ButtonBlue, 40f);
        SetRect((RectTransform)buttons.Copy.transform, TopRight, TopRight, TopRight, new Vector2(-50f, -154f), new Vector2(210f, 108f));

        var nameInput = CreateInputField("NewNameInput", window, "NEW NAME", 20, true);
        SetRect((RectTransform)nameInput.transform, TopLeft, TopLeft, TopLeft, new Vector2(50f, -280f), new Vector2(640f, 104f));
        buttons.Save = CreateButton("SaveNameButton", "SAVE", window, Kit.ButtonPurple, 40f);
        SetRect((RectTransform)buttons.Save.transform, TopRight, TopRight, TopRight, new Vector2(-50f, -278f), new Vector2(210f, 108f));

        var addLabel = CreateText("AddFriendLabel", "ADD A FRIEND", window, 32f, FontStyles.Normal, Kit.Muted);
        addLabel.alignment = TextAlignmentOptions.MidlineLeft;
        SetRect(addLabel.rectTransform, TopLeft, TopLeft, TopLeft, new Vector2(64f, -410f), new Vector2(600f, 50f));
        var addInput = CreateInputField("AddFriendInput", window, "NAME#1234", 30, false);
        SetRect((RectTransform)addInput.transform, TopLeft, TopLeft, TopLeft, new Vector2(50f, -462f), new Vector2(640f, 104f));
        buttons.Add = CreateButton("AddFriendButton", "ADD", window, Kit.ButtonGreen, 44f);
        SetRect((RectTransform)buttons.Add.transform, TopRight, TopRight, TopRight, new Vector2(-50f, -460f), new Vector2(210f, 108f));

        var status = CreateText("FriendsStatusText", "", window, 34f, FontStyles.Normal, Kit.Cream);
        status.fontSharedMaterial = Kit.FontOutline;
        SetRect(status.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -578f), new Vector2(880f, 54f));

        var listBox = CreateRect("FriendsListBox", window);
        Stretch(listBox, 0f);
        listBox.offsetMin = new Vector2(44f, 44f);
        listBox.offsetMax = new Vector2(-44f, -646f);
        AddSliced(listBox, Kit.Inset, Color.white);
        CreateScrollList("FriendsList", listBox, 16f, 10f, false, out RectTransform listContent);

        var header = CreateText("HeaderTemplate", "FRIENDS", listContent, 32f, FontStyles.Normal, Kit.Gold);
        header.alignment = TextAlignmentOptions.BottomLeft;
        header.margin = new Vector4(14f, 0f, 0f, 4f);
        var headerLayout = header.gameObject.AddComponent<LayoutElement>();
        headerLayout.minHeight = 54f;
        headerLayout.preferredHeight = 54f;
        header.gameObject.SetActive(false);
        var row = CreateFriendRow(listContent);
        row.gameObject.SetActive(false);

        var empty = CreateText("FriendsEmptyText", "NO FRIENDS YET", listBox, 36f, FontStyles.Normal, Kit.Muted);
        SetRect(empty.rectTransform, Center, Center, Center, Vector2.zero, new Vector2(820f, 160f));

        var friends = manager.AddComponent<FriendsPanel>();
        var so = new SerializedObject(friends);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("myName").objectReferenceValue = myName;
        so.FindProperty("nameInput").objectReferenceValue = nameInput;
        so.FindProperty("addInput").objectReferenceValue = addInput;
        so.FindProperty("status").objectReferenceValue = status;
        so.FindProperty("listContent").objectReferenceValue = listContent;
        so.FindProperty("rowTemplate").objectReferenceValue = row;
        so.FindProperty("headerTemplate").objectReferenceValue = header;
        so.FindProperty("emptyText").objectReferenceValue = empty;
        so.FindProperty("goodColor").colorValue = Kit.Hex("#A2EC5E");
        so.FindProperty("badColor").colorValue = Kit.Hex("#FF8474");
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.gameObject.SetActive(false);
        return friends;
    }

    private static FriendRow CreateFriendRow(Transform parent)
    {
        var root = CreateRect("FriendRowTemplate", parent);
        root.sizeDelta = new Vector2(0f, 112f);
        var layout = root.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 112f;
        layout.preferredHeight = 112f;
        AddSliced(root, Kit.Tile, Color.white);

        var dot = CreateRect("OnlineDot", root);
        SetRect(dot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(48f, 0f), new Vector2(28f, 28f));
        var dotImage = AddImage(dot, circleSprite, Color.white);

        var playerName = CreateText("NameText", "PLAYER", root, 40f, FontStyles.Normal, Kit.Cream);
        playerName.fontSharedMaterial = Kit.FontOutline;
        playerName.alignment = TextAlignmentOptions.BottomLeft;
        AutoSize(playerName, 24f);
        Stretch(playerName.rectTransform, 0f);
        playerName.rectTransform.offsetMin = new Vector2(84f, 52f);
        playerName.rectTransform.offsetMax = new Vector2(-230f, -8f);
        var note = CreateText("NoteText", "ONLINE", root, 26f, FontStyles.Normal, Kit.Muted);
        note.alignment = TextAlignmentOptions.TopLeft;
        Stretch(note.rectTransform, 0f);
        note.rectTransform.offsetMin = new Vector2(84f, 8f);
        note.rectTransform.offsetMax = new Vector2(-230f, -62f);

        var accept = CreateIconButton("AcceptButton", root, Kit.ButtonGreen, Kit.IconCheck, 92f, 58f);
        SetRect((RectTransform)accept.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-122f, 0f), new Vector2(92f, 92f));
        var decline = CreateIconButton("DeclineButton", root, Kit.ButtonRed, Kit.IconClose, 92f, 52f);
        SetRect((RectTransform)decline.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(92f, 92f));
        var remove = CreateIconButton("RemoveButton", root, Kit.ButtonDark, Kit.IconClose, 92f, 48f);
        SetRect((RectTransform)remove.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(92f, 92f));

        var row = root.gameObject.AddComponent<FriendRow>();
        var so = new SerializedObject(row);
        so.FindProperty("playerName").objectReferenceValue = playerName;
        so.FindProperty("note").objectReferenceValue = note;
        so.FindProperty("onlineDot").objectReferenceValue = dotImage;
        so.FindProperty("acceptButton").objectReferenceValue = accept;
        so.FindProperty("declineButton").objectReferenceValue = decline;
        so.FindProperty("removeButton").objectReferenceValue = remove;
        so.FindProperty("onlineColor").colorValue = Kit.Hex("#A2EC5E");
        so.FindProperty("offlineColor").colorValue = new Color(1f, 1f, 1f, 0.25f);
        so.ApplyModifiedPropertiesWithoutUndo();
        return row;
    }

    // ------------------------------------------------------------ ORTAK PARCALAR (UI PAKETI)

    // 9-slice resim. ppu > 1 kenarlari inceltir (kucuk butonlarda kenarlar ust uste binmesin).
    private static Image AddSliced(RectTransform rt, Sprite sprite, Color color, float pixelsPerUnit = 1f)
    {
        var image = AddImage(rt, sprite, color);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = pixelsPerUnit;
        return image;
    }

    private static void AutoSize(TextMeshProUGUI text, float min)
    {
        text.enableAutoSizing = true;
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = min;
    }

    // Kare ikon butonu (ayarlar, arkadaslar, pause, kapat...): renkli buton + ortada ikon.
    private static Button CreateIconButton(string name, Transform parent, Sprite background, Sprite icon, float size, float iconSize)
    {
        var rt = CreateRect(name, parent);
        rt.sizeDelta = new Vector2(size, size);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = background;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = Mathf.Max(1f, 150f / size);
        var button = rt.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f);
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        rt.gameObject.AddComponent<ButtonPunch>();

        var iconRect = CreateRect(name + "Icon", rt);
        SetRect(iconRect, Center, Center, Center, new Vector2(0f, size * 0.04f), new Vector2(iconSize, iconSize));
        AddImage(iconRect, icon, Color.white);
        return button;
    }

    // Baslik seridi: altin bant + koyu kontur yazisi.
    private static RectTransform AddRibbon(RectTransform parent, string name, string text, Vector2 position, float width,
        out TextMeshProUGUI label, out Image image)
    {
        var ribbon = CreateRect(name, parent);
        SetRect(ribbon, TopCenter, TopCenter, Center, position, new Vector2(width, 146f));
        image = AddSliced(ribbon, Kit.Ribbon, Color.white);
        label = CreateText(name + "Text", text, ribbon, 66f, FontStyles.Normal, Kit.Cream);
        label.fontSharedMaterial = Kit.FontOutline;
        AutoSize(label, 36f);
        Stretch(label.rectTransform, 0f);
        label.rectTransform.offsetMin = new Vector2(100f, 26f);
        label.rectTransform.offsetMax = new Vector2(-100f, -18f);
        return ribbon;
    }

    // Pencerenin sag ust kosesinde kirmizi X.
    private static Button AddCloseButton(RectTransform window)
    {
        var close = CreateIconButton("CloseButton", window, Kit.ButtonRed, Kit.IconClose, 104f, 58f);
        SetRect((RectTransform)close.transform, TopRight, TopRight, Center, new Vector2(-20f, -20f), new Vector2(104f, 104f));
        return close;
    }

    // Dikey kayan liste: icerik VerticalLayoutGroup + ContentSizeFitter ile buyur.
    // nested = true ise yatay surukleme sayfa degistirir (menu sayfalarinda).
    private static RectTransform CreateScrollList(string name, RectTransform parent, float padding, float spacing, bool nested,
        out RectTransform content)
    {
        var viewport = CreateRect(name, parent);
        Stretch(viewport, padding);
        viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();
        ScrollRect scroll = nested ? viewport.gameObject.AddComponent<NestedScrollRect>() : viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 40f;

        content = CreateRect(name + "Content", viewport);
        SetRect(content, new Vector2(0f, 1f), new Vector2(1f, 1f), TopCenter, Vector2.zero, new Vector2(0f, 0f));
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(4, 4, 6, 6);
        layout.spacing = spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.content = content;
        scroll.viewport = viewport;
        return viewport;
    }

    // HESAP paneli: kullanici adi + sifre ile bulut yedegi (AccountPanel). Ayarlar panelinin ustunde acilir.
    private static AccountPanel CreateAccountPanel(Transform canvas, GameObject manager)
    {
        var panel = CreatePanel(canvas, "AccountPanel", new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.82f), out RectTransform window);
        AddRibbon(window, "AccountRibbon", "ACCOUNT", new Vector2(0f, 34f), 660f, out _, out _);

        var info = CreateText("AccountInfo", "", window, 40f, FontStyles.Normal, Kit.Cream);
        info.alignment = TextAlignmentOptions.Center;
        info.textWrappingMode = TextWrappingModes.Normal;
        SetRect(info.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -120f), new Vector2(860f, 220f));

        var username = CreateInputField("UsernameInput", window, "USERNAME", 20, false);
        SetRect((RectTransform)username.transform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -370f), new Vector2(820f, 120f));
        var password = CreateInputField("PasswordInput", window, "PASSWORD", 30, false);
        password.contentType = TMP_InputField.ContentType.Password;
        SetRect((RectTransform)password.transform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -510f), new Vector2(820f, 120f));

        var rules = CreateText("PasswordRules", "PASSWORD: 8+ CHARACTERS WITH A-Z, a-z, 0-9 AND A SYMBOL", window, 30f, FontStyles.Normal, Kit.Muted);
        rules.alignment = TextAlignmentOptions.Center;
        SetRect(rules.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -640f), new Vector2(860f, 50f));

        var create = CreateButton("CreateAccountButton", "CREATE ACCOUNT", window, Kit.ButtonGreen, 44f);
        SetRect((RectTransform)create.transform, TopCenter, TopCenter, TopCenter, new Vector2(-215f, -720f), new Vector2(410f, 130f));
        var signIn = CreateButton("SignInButton", "SIGN IN", window, Kit.ButtonBlue, 44f);
        SetRect((RectTransform)signIn.transform, TopCenter, TopCenter, TopCenter, new Vector2(215f, -720f), new Vector2(410f, 130f));

        var backup = CreateButton("BackupButton", "BACK UP NOW", window, Kit.ButtonGreen, 44f);
        SetRect((RectTransform)backup.transform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -400f), new Vector2(560f, 130f));
        var delete = CreateButton("DeleteAccountButton", "DELETE ACCOUNT", window, Kit.ButtonRed, 44f);
        SetRect((RectTransform)delete.transform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -560f), new Vector2(560f, 130f));

        var status = CreateText("AccountStatus", "", window, 36f, FontStyles.Normal, Kit.Cream);
        status.alignment = TextAlignmentOptions.Center;
        status.textWrappingMode = TextWrappingModes.Normal;
        SetRect(status.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 210f), new Vector2(860f, 110f));

        var close = CreateButton("AccountCloseButton", "BACK", window, Kit.ButtonGreen, 58f);
        SetRect((RectTransform)close.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 56f), new Vector2(440f, 140f));

        var account = manager.AddComponent<AccountPanel>();
        var so = new SerializedObject(account);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("info").objectReferenceValue = info;
        so.FindProperty("status").objectReferenceValue = status;
        so.FindProperty("usernameInput").objectReferenceValue = username;
        so.FindProperty("passwordInput").objectReferenceValue = password;
        so.FindProperty("createButton").objectReferenceValue = create;
        so.FindProperty("signInButton").objectReferenceValue = signIn;
        so.FindProperty("backupButton").objectReferenceValue = backup;
        so.FindProperty("deleteButton").objectReferenceValue = delete;
        so.FindProperty("deleteLabel").objectReferenceValue = delete.GetComponentInChildren<TextMeshProUGUI>();
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(create.onClick, new UnityAction(account.CreateAccount));
        UnityEventTools.AddPersistentListener(signIn.onClick, new UnityAction(account.SignIn));
        UnityEventTools.AddPersistentListener(backup.onClick, new UnityAction(account.BackupNow));
        UnityEventTools.AddPersistentListener(delete.onClick, new UnityAction(account.DeleteAccount));
        UnityEventTools.AddPersistentListener(close.onClick, new UnityAction(account.Close));
        panel.gameObject.SetActive(false);
        return account;
    }

    // Yazi kutusu (TMP_InputField): gomulu kutu, soluk ipucu yazisi, krem yazi.
    private static TMP_InputField CreateInputField(string name, Transform parent, string placeholder, int limit, bool lettersOnly)
    {
        var rt = CreateRect(name, parent);
        var background = rt.gameObject.AddComponent<Image>();
        background.sprite = Kit.Inset;
        background.type = Image.Type.Sliced;

        var area = CreateRect(name + "TextArea", rt);
        Stretch(area, 0f);
        area.offsetMin = new Vector2(28f, 10f);
        area.offsetMax = new Vector2(-28f, -10f);
        area.gameObject.AddComponent<RectMask2D>();

        var hint = CreateText(name + "Placeholder", placeholder, area, 40f, FontStyles.Normal, new Color(Kit.Muted.r, Kit.Muted.g, Kit.Muted.b, 0.6f));
        hint.alignment = TextAlignmentOptions.MidlineLeft;
        hint.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(hint.rectTransform, 0f);
        var text = CreateText(name + "Text", "", area, 40f, FontStyles.Normal, Kit.Cream);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.richText = false;
        Stretch(text.rectTransform, 0f);

        var input = rt.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = hint;
        input.characterLimit = limit;
        input.contentType = lettersOnly ? TMP_InputField.ContentType.Alphanumeric : TMP_InputField.ContentType.Standard;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.customCaretColor = true;
        input.caretColor = Kit.Cream;
        input.caretWidth = 4;
        input.selectionColor = new Color(Kit.Violet.r, Kit.Violet.g, Kit.Violet.b, 0.6f);
        input.fontAsset = Kit.Font;
        input.pointSize = 40f;
        return input;
    }
}
