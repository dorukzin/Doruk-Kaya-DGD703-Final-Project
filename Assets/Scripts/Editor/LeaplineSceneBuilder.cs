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
    private const string TitleGlowMaterialPath = "Assets/Fonts/TitleGlow.mat";

    // Serit x konumlari (1080 genislikte 3 serit), Figma hi-fi ile ayni.
    private const float LaneSpacing = 270f;

    // Style guide paleti (menude kullanilanlar). Oyun ici: Pink #FF4F9A (can/tehlike), Spark #FFD23F (kivilcim/skor).
    private static readonly Color Night = Hex("#0B0D1F");
    private static readonly Color Panel = Hex("#1C2147");
    private static readonly Color Mint = Hex("#2EF2D0");
    private static readonly Color Soft = Hex("#F5F7FF");

    private static Sprite buttonSprite;
    private static Sprite panelSprite;
    private static Sprite barFillSprite;
    private static Sprite backgroundSprite;
    private static Sprite glowSprite;
    private static Sprite circleSprite;

    [MenuItem("Tools/LEAPLINE/Build Splash + Main Menu")]
    public static void BuildAll()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro gerekli",
                "Once Window > TextMeshPro > Import TMP Essential Resources yap, sonra tekrar dene.", "Tamam");
            return;
        }
        if (!EditorUtility.DisplayDialog("LEAPLINE",
                "Splash.unity ve MainMenu.unity bastan kurulacak (varsa uzerine yazilir). Devam?", "Evet", "Hayir"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        titleGlow = null;
        PrepareSprites();
        BuildSplash();
        BuildMainMenu();
        SetBuildOrder();

        EditorSceneManager.OpenScene(MainMenuPath);
        Debug.Log("LEAPLINE: Splash + MainMenu hazir. Build sirasi: Splash, MainMenu, Game.");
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

        // Settings paneli
        var settingsPanel = CreateRect("SettingsPanel", canvas);
        Stretch(settingsPanel, 0f);
        settingsPanel.gameObject.AddComponent<Image>().color = new Color(Night.r, Night.g, Night.b, 0.75f);

        var window = CreateRect("SettingsWindow", settingsPanel);
        window.anchorMin = new Vector2(0.06f, 0.26f);
        window.anchorMax = new Vector2(0.94f, 0.74f);
        window.offsetMin = Vector2.zero;
        window.offsetMax = Vector2.zero;
        var windowImage = window.gameObject.AddComponent<Image>();
        windowImage.sprite = panelSprite;
        windowImage.type = Image.Type.Sliced;
        windowImage.color = Panel;
        var windowOutline = window.gameObject.AddComponent<Outline>();
        windowOutline.effectColor = Mint;
        windowOutline.effectDistance = new Vector2(3f, -3f);

        var settingsTitle = CreateText("SettingsTitleText", "SETTINGS", window, 64f, FontStyles.Bold, Mint);
        SetRect(settingsTitle.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -50f), new Vector2(700f, 100f));

        var volumeSlider = CreateVolumeSlider(window, -220f);
        var musicToggle = CreateMusicToggle(window, -360f);
        var qualityDropdown = CreateQualityDropdown(window, -500f);

        var backButton = CreateButton("BackButton", "BACK", window, false);
        SetRect((RectTransform)backButton.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 60f), new Vector2(440f, 140f));

        // Manager + baglantilar
        var manager = new GameObject("MainMenuManager");
        var controller = manager.AddComponent<MainMenuController>();
        var so = new SerializedObject(controller);
        so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel.gameObject;
        so.FindProperty("settingsWindow").objectReferenceValue = window;
        so.FindProperty("buttonGroup").objectReferenceValue = buttonGroup;
        so.FindProperty("gameSceneName").stringValue = "Game";
        so.ApplyModifiedPropertiesWithoutUndo();

        var settingsMenu = manager.AddComponent<SettingsMenu>();
        var settingsSo = new SerializedObject(settingsMenu);
        settingsSo.FindProperty("volumeSlider").objectReferenceValue = volumeSlider;
        settingsSo.FindProperty("musicToggle").objectReferenceValue = musicToggle;
        settingsSo.FindProperty("qualityDropdown").objectReferenceValue = qualityDropdown;
        settingsSo.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(playButton.onClick, new UnityAction(controller.Play));
        UnityEventTools.AddPersistentListener(settingsButton.onClick, new UnityAction(controller.OpenSettings));
        UnityEventTools.AddPersistentListener(quitButton.onClick, new UnityAction(controller.Quit));
        UnityEventTools.AddPersistentListener(backButton.onClick, new UnityAction(controller.CloseSettings));

        settingsPanel.gameObject.SetActive(false);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        EditorSceneManager.SaveScene(scene, MainMenuPath);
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

        var dropdown = go.GetComponent<TMP_Dropdown>();
        dropdown.captionText.fontSize = 38f;
        dropdown.itemText.fontSize = 36f;

        var arrow = (RectTransform)go.transform.Find("Arrow");
        arrow.sizeDelta = new Vector2(44f, 44f);
        arrow.anchoredPosition = new Vector2(-36f, 0f);

        dropdown.template.sizeDelta = new Vector2(0f, 330f);
        var content = (RectTransform)dropdown.template.Find("Viewport/Content");
        content.sizeDelta = new Vector2(0f, 80f);
        var item = (RectTransform)content.Find("Item");
        item.sizeDelta = new Vector2(0f, 80f);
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
        eventSystem.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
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
    private static void CreateLanes(Transform canvas, float topOffset)
    {
        var lanes = CreateRect("Lanes", canvas);
        lanes.anchorMin = Vector2.zero;
        lanes.anchorMax = Vector2.one;
        lanes.offsetMin = Vector2.zero;
        lanes.offsetMax = new Vector2(0f, -topOffset);

        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * LaneSpacing;
            var glow = CreateRect($"Lane{i + 1}Glow", lanes);
            SetStripe(glow, x, 70f);
            AddImage(glow, glowSprite, new Color(Mint.r, Mint.g, Mint.b, 0.10f)).type = Image.Type.Simple;

            var line = CreateRect($"Lane{i + 1}", lanes);
            SetStripe(line, x, 6f);
            AddImage(line, barFillSprite, new Color(Mint.r, Mint.g, Mint.b, 0.35f));
        }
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
        AssetDatabase.Refresh();

        backgroundSprite = ConfigureSprite(BackgroundPath, 512, Vector4.zero);
        glowSprite = ConfigureSprite(GlowSpritePath, 128, Vector4.zero);
        circleSprite = ConfigureSprite(CircleSpritePath, 64, Vector4.zero);
        buttonSprite = ConfigureSprite(ButtonSpritePath, 128, new Vector4(48f, 48f, 48f, 48f));
        panelSprite = ConfigureSprite(PanelSpritePath, 128, new Vector4(36f, 36f, 36f, 36f));
        barFillSprite = ConfigureSprite(BarFillPath, 32, Vector4.zero);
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
