using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Tools > Build Main Menu : MainMenu sahnesini Canvas, arka plan, baslik,
// butonlar ve Settings paneliyle (hepsi anchor'li) otomatik kurar.
public static class MainMenuBuilder
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string BgPath = "Assets/Art/MenuBackground.png";
    const string GameTitle = "LEAPLINE";

    [MenuItem("Tools/Build Main Menu")]
    public static void Build()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro gerekli",
                "Once Window > TextMeshPro > Import TMP Essential Resources yap,\nsonra tekrar Tools > Build Main Menu.", "Tamam");
            return;
        }
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Main Menu", "MainMenu.unity zaten var. Uzerine yazilsin mi?", "Evet", "Hayir"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Sprite bgSprite = CreateBackgroundSprite();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // --- Camera ---
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGO.transform.position = new Vector3(0f, 0f, -10f);
        camGO.AddComponent<AudioListener>();

        // --- Canvas (Screen Space Overlay + Scale With Screen Size 1080x1920 portrait, match width) ---
        var canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.layer = LayerMask.NameToLayer("UI");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f); // dikey (portrait) mobil
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f; // dikeyde genislige gore olcekle: uzun telefonlarda yanlar tasmaz
        Transform canvas = canvasGO.transform;

        // --- EventSystem (Input System) ---
        var esGO = new GameObject("EventSystem", typeof(EventSystem));
        esGO.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

        // --- Background: tum ekrana stretch ---
        var bg = CreateRect("Background", canvas);
        Stretch(bg);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = bgSprite;
        bgImg.color = Color.white;
        bgImg.raycastTarget = false;
        // Envelope Parent: her ekran oraninda ekrani doldurur, gorsel basiklasmaz (fazlasi kirpilir).
        var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = bgSprite != null ? bgSprite.rect.width / bgSprite.rect.height : 9f / 16f;

        // --- Title: ust-orta anchor ---
        var title = CreateText("Title", GameTitle, canvas, 120f, FontStyles.Bold);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -220f), new Vector2(980f, 260f));
        title.enableAutoSizing = true;
        title.fontSizeMin = 60f;
        title.fontSizeMax = 120f;
        title.characterSpacing = 8f;

        // --- Butonlar: alt-orta anchor (tek elle basparmak bolgesi), butonlar container'in ustune anchor'li ---
        var group = CreateRect("Buttons", canvas);
        SetRect(group, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 260f), new Vector2(720f, 560f));

        var playBtn = CreateButton("PlayButton", "PLAY", group, 0);
        var settingsBtn = CreateButton("SettingsButton", "SETTINGS", group, 1);
        var quitBtn = CreateButton("QuitButton", "QUIT", group, 2);

        // --- Versiyon yazisi: sag-alt anchor ---
        var version = CreateText("VersionText", "v0.1", canvas, 28f, FontStyles.Normal);
        version.alignment = TextAlignmentOptions.BottomRight;
        version.color = new Color(1f, 1f, 1f, 0.5f);
        SetRect(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-30f, 20f), new Vector2(300f, 50f));

        // --- Settings Panel: tam ekran karartma + ortada pencere ---
        var settingsPanel = CreateRect("SettingsPanel", canvas);
        Stretch(settingsPanel);
        settingsPanel.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        var window = CreateRect("Window", settingsPanel);
        window.anchorMin = new Vector2(0.08f, 0.3f);
        window.anchorMax = new Vector2(0.92f, 0.7f);
        window.offsetMin = Vector2.zero;
        window.offsetMax = Vector2.zero;
        window.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.13f, 0.2f, 0.95f);

        var settingsTitle = CreateText("SettingsTitle", "SETTINGS", window, 64f, FontStyles.Bold);
        SetRect(settingsTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f), new Vector2(600f, 100f));

        var closeBtn = CreateButton("CloseButton", "CLOSE", window, -1);
        SetRect((RectTransform)closeBtn.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 50f), new Vector2(440f, 140f));

        // --- Controller + OnClick baglantilari ---
        var managerGO = new GameObject("MainMenuManager");
        var controller = managerGO.AddComponent<MainMenuController>();
        var so = new SerializedObject(controller);
        so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(playBtn.onClick, new UnityAction(controller.Play));
        UnityEventTools.AddPersistentListener(settingsBtn.onClick, new UnityAction(controller.OpenSettings));
        UnityEventTools.AddPersistentListener(quitBtn.onClick, new UnityAction(controller.Quit));
        UnityEventTools.AddPersistentListener(closeBtn.onClick, new UnityAction(controller.CloseSettings));

        settingsPanel.gameObject.SetActive(false);

        // Oyun dikey: Player Settings yonunu Portrait yap.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        // --- Kaydet + Build Profiles'ta en basa koy ---
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();

        Selection.activeGameObject = canvasGO;
        Debug.Log("Main Menu hazir: " + ScenePath);
    }

    // ---------- yardimcilar ----------

    static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static TextMeshProUGUI CreateText(string name, string text, Transform parent, float size, FontStyles style)
    {
        var rt = CreateRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    // index >= 0 ise container'in ustune (stretch genislik) anchor'lanip alt alta dizilir.
    static Button CreateButton(string name, string label, Transform parent, int index)
    {
        var rt = CreateRect(name, parent);
        if (index >= 0)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -index * 200f);
            rt.sizeDelta = new Vector2(0f, 160f); // parmakla rahat basilacak yukseklik
        }

        var img = rt.gameObject.AddComponent<Image>();
        img.color = Color.white;
        var btn = rt.gameObject.AddComponent<Button>();
        var c = btn.colors;
        c.normalColor = new Color(1f, 1f, 1f, 0.12f);
        c.highlightedColor = new Color(1f, 1f, 1f, 0.28f);
        c.pressedColor = new Color(1f, 1f, 1f, 0.42f);
        c.selectedColor = new Color(1f, 1f, 1f, 0.28f);
        btn.colors = c;

        var label_ = CreateText("Text", label, rt, 56f, FontStyles.Bold);
        Stretch(label_.rectTransform);
        label_.characterSpacing = 4f;
        return btn;
    }

    static Sprite CreateBackgroundSprite()
    {
        if (!File.Exists(BgPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(BgPath));
            const int w = 512, h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color top = new Color(0.16f, 0.18f, 0.36f);
            Color bottom = new Color(0.02f, 0.02f, 0.07f);
            for (int y = 0; y < h; y++)
            {
                float t = y / (h - 1f);
                for (int x = 0; x < w; x++)
                {
                    float dx = (x / (w - 1f) - 0.5f) * 2f;
                    float dy = (t - 0.5f) * 2f;
                    float vignette = 1f - 0.45f * Mathf.Clamp01((dx * dx + dy * dy) / 2f);
                    Color col = Color.Lerp(bottom, top, t) * vignette;
                    col.a = 1f;
                    tex.SetPixel(x, y, col);
                }
            }
            File.WriteAllBytes(BgPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(BgPath);
        }

        // Gorsel hazir gelse de Sprite olarak import edildiginden emin ol.
        var importer = (TextureImporter)AssetImporter.GetAtPath(BgPath);
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(BgPath);
    }
}
