using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Onizleme ekran goruntuleri: sahneleri oyuna girmeden acar, sonuc panellerini ve Puzzle ust panelini
// 1080x1920 PNG olarak Builds/Preview altina kaydeder. Sahneler kaydedilmez (sadece bakmak icin).
[InitializeOnLoad]
public static class LeaplinePreviewShots
{
    private const string OutDir = "Builds/Preview";
    // Bu dosya varsa editor kod yuklendikten sonra bir kez sahneleri kurup fotograflar, sonra dosyayi siler.
    private const string RequestFile = "Builds/Preview/.request";

    static LeaplinePreviewShots()
    {
        if (Application.isBatchMode || !File.Exists(RequestFile)) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(RequestFile)) return;
            bool captureOnly = File.ReadAllText(RequestFile).Trim() == "capture";
            File.Delete(RequestFile);
            LeaplineSceneBuilder.Unattended = true;
            try { if (captureOnly) CaptureAll(); else BuildAndCapture(); }
            finally { LeaplineSceneBuilder.Unattended = false; }
        };
    }

    [MenuItem("Tools/LEAPLINE/Capture Preview Screens")]
    public static void CaptureAll()
    {
        Directory.CreateDirectory(OutDir);
        CapturePuzzle();
        CaptureGame();
        // Editorde Play'e basinca oyun acilis ekraniyla baslasin: fotograf sahnesi kapatilir (kaydedilmez).
        EditorSceneManager.OpenScene("Assets/Scenes/Splash.unity", OpenSceneMode.Single);
        Debug.Log("[Preview] kaydedildi: " + Path.GetFullPath(OutDir));
    }

    // Komut satirindan: once sahneleri kurar, sonra fotograflar.
    public static void BuildAndCapture()
    {
        LeaplineSceneBuilder.BuildAll();
        CaptureAll();
    }

    private static void CapturePuzzle()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Puzzle.unity", OpenSceneMode.Single);
        var hud = Object.FindAnyObjectByType<PuzzleHud>(FindObjectsInactive.Include);
        var board = Object.FindAnyObjectByType<PuzzleBoardView>(FindObjectsInactive.Include);
        Show("MascotGuide", false); // oyunda ilk acilista gizli; editorde ekrani kapatiyor
        PuzzleLevel level = PuzzleCatalog.Get(10);
        if (hud != null && board != null && level != null) hud.Setup(level, board.Art);
        Shot("Puzzle_Hud");

        var result = Find("ResultPanel");
        Open(result);
        SetText("ResultRibbon", Loc.F("LEVEL {0} CLEAR!", 10));
        SetText("ResultScoreText", "4250");
        SetText("ResultRewardText", "+20     " + Loc.F("TOTAL {0}", 340));
        Face("ResultMascot", true);
        Shot("Puzzle_Win");

        SetText("ResultRibbon", Loc.T("OUT OF MOVES"));
        Show("ResultStarRow", false);
        Show("ResultRewardRow", false);
        Face("ResultMascot", false);
        Shot("Puzzle_Lose");
    }

    private static void CaptureGame()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        var result = Find("ResultPanel");
        Open(result);
        SetText("ResultRibbon", Loc.T("GAME OVER"));
        SetText("ResultScoreText", "612");
        SetText("ResultStatsText", Loc.F("BEST {0}", 780) + "    " + Loc.F("TODAY {0}", "320 / 500"));
        SetText("ResultSparksText", "+48     " + Loc.F("TOTAL {0}", 388));
        Show("ResultNewBestText", false);
        Face("ResultMascot", false);
        Shot("Adventure_GameOver");

        SetText("ResultScoreText", "905");
        SetText("ResultStatsText", Loc.F("BEST {0}", 905) + "    " + Loc.F("TODAY {0}", "500 / 500"));
        Show("ResultNewBestText", true);
        SetText("ResultNewBestText", Loc.T("NEW BEST!"));
        Face("ResultMascot", true);
        Shot("Adventure_NewBest");
    }

    private static GameObject Find(string name)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == name) return t.gameObject;
        return null;
    }

    private static void Open(GameObject panel)
    {
        if (panel == null) return;
        panel.SetActive(true);
        var g = panel.GetComponent<CanvasGroup>();
        if (g != null) g.alpha = 1f;
    }

    private static void Show(string name, bool on)
    {
        var go = Find(name);
        if (go != null) go.SetActive(on);
    }

    private static void SetText(string name, string text)
    {
        var go = Find(name);
        if (go == null) return;
        var tmp = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null) tmp.text = text;
    }

    private static void Face(string name, bool happy)
    {
        var go = Find(name);
        if (go == null) return;
        var so = new SerializedObject(go.GetComponent<ResultMascot>());
        go.GetComponent<Image>().sprite = (Sprite)so.FindProperty(happy ? "happy" : "sad").objectReferenceValue;
        var glow = Find(name + "Glow");
        if (glow != null)
            glow.GetComponent<Image>().color = happy ? new Color(1f, 0.82f, 0.35f, 0.55f) : new Color(0.75f, 0.8f, 0.95f, 0.3f);
    }

    // Tum ekran-ustu canvaslari gecici bir kameraya baglayip 1080x1920 cizer.
    private static void Shot(string file)
    {
        const int w = 1080, h = 1920;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var camGo = new GameObject("PreviewCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        cam.targetTexture = rt;
        cam.transform.position = new Vector3(0f, 0f, -500f);

        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var c in canvases)
        {
            if (!c.isRootCanvas) continue;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 100f;
        }
        var old = RenderTexture.active;
        for (int i = 0; i < 3; i++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var c in canvases)
                foreach (var l in c.GetComponentsInChildren<LayoutGroup>(true))
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)l.transform);
            cam.Render();
        }
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = old;
        File.WriteAllBytes(Path.Combine(OutDir, file + ".png"), tex.EncodeToPNG());

        foreach (var c in canvases)
        {
            if (!c.isRootCanvas) continue;
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.worldCamera = null;
        }
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
    }
}
