using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Android geri tusu (Input System'de Escape olarak gelir):
// 1) Acik bir pencere varsa en ustteki kapanir (kendi X / BACK / RESUME butonuna basilmis gibi).
// 2) Pencere yoksa: bulmacada oyun duraklar, sahne sovunda geri cikilir,
//    ana menude baska sekmedeysen ANA SAYFA'ya donulur, ana sayfada iki kez basinca oyundan cikilir.
// Macera (Game sahnesi) geri tusunu GameManager'da kendisi isler.
public class BackKey : MonoBehaviour
{
    private static BackKey instance;
    private float lastHomePress = BackKeyRules.NeverPressed;
    private TextMeshProUGUI toast;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("BackKey");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BackKey>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
        if (Ads.Showing) return;

        string scene = SceneManager.GetActiveScene().name;
        if (scene == "Game" || scene == "Splash" || scene == "Intro") return;

        PanelAnimator panel = TopOpenPanel();
        if (panel != null)
        {
            Button close = FindButton(panel.transform, true);
            if (close != null) close.onClick.Invoke();
            return;
        }

        switch (scene)
        {
            case "Puzzle":
                Click("PauseButton");
                break;
            case "StageShow":
                Click("BackButton");
                break;
            case "MainMenu":
                OnMenuBack();
                break;
        }
    }

    private void OnMenuBack()
    {
        var pager = FindFirstObjectByType<MenuPager>();
        if (pager != null && pager.Page != MainMenuController.PageHome)
        {
            pager.GoTo(MainMenuController.PageHome);
            return;
        }

        float now = Time.unscaledTime;
        if (BackKeyRules.ShouldQuit(lastHomePress, now))
        {
            Application.Quit();
            return;
        }
        lastHomePress = now;
        ShowToast(Loc.T("PRESS BACK AGAIN TO EXIT"));
    }

    // ------------------------------------------------------------ PENCERELER

    private static PanelAnimator TopOpenPanel()
    {
        PanelAnimator best = null;
        List<int> bestPath = null;
        foreach (PanelAnimator panel in FindObjectsByType<PanelAnimator>(FindObjectsSortMode.None))
        {
            if (!panel.IsOpen) continue;
            List<int> path = HierarchyPath(panel.transform);
            if (best == null || ComparePaths(path, bestPath) > 0)
            {
                best = panel;
                bestPath = path;
            }
        }
        return best;
    }

    // Kok'ten bu objeye kadar kardes sira numaralari: hiyerarside sonra gelen ustte cizilir.
    private static List<int> HierarchyPath(Transform t)
    {
        var path = new List<int>();
        for (Transform p = t; p != null; p = p.parent) path.Insert(0, p.GetSiblingIndex());
        return path;
    }

    private static int ComparePaths(List<int> a, List<int> b)
    {
        for (int i = 0; i < a.Count && i < b.Count; i++)
            if (a[i] != b[i]) return a[i].CompareTo(b[i]);
        return a.Count.CompareTo(b.Count);
    }

    private static Button FindButton(Transform root, bool closeOnly, string exactName = null)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(false))
        {
            if (!button.interactable) continue;
            string name = button.gameObject.name;
            if (exactName != null ? name == exactName : closeOnly && BackKeyRules.IsCloseButton(name)) return button;
        }
        return null;
    }

    private static void Click(string buttonName)
    {
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas) continue;
            Button button = FindButton(canvas.transform, false, buttonName);
            if (button != null)
            {
                button.onClick.Invoke();
                return;
            }
        }
    }

    // ------------------------------------------------------------ "TEKRAR BAS" YAZISI

    private void ShowToast(string text)
    {
        if (toast == null)
        {
            var canvasGo = new GameObject("BackKeyToast", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0f;
            canvasGo.AddComponent<AdaptiveCanvas>();

            var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(canvasGo.transform, false);
            var boxRect = (RectTransform)box.transform;
            boxRect.anchorMin = boxRect.anchorMax = new Vector2(0.5f, 0f);
            boxRect.pivot = new Vector2(0.5f, 0f);
            boxRect.anchoredPosition = new Vector2(0f, 320f);
            boxRect.sizeDelta = new Vector2(760f, 110f);
            var image = box.GetComponent<Image>();
            image.color = new Color(0.08f, 0.04f, 0.12f, 0.9f);
            image.raycastTarget = false;

            var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(box.transform, false);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(20f, 0f);
            labelRect.offsetMax = new Vector2(-20f, 0f);
            toast = label.GetComponent<TextMeshProUGUI>();
            toast.alignment = TextAlignmentOptions.Center;
            toast.fontSize = 40f;
            toast.color = Color.white;
            toast.raycastTarget = false;
            // Oyunun yazi tipi (menude bir yazidan alinir); yoksa TMP varsayilani kalir.
            var sample = FindFirstObjectByType<TextMeshProUGUI>();
            if (sample != null && sample != toast && sample.font != null) toast.font = sample.font;
        }

        toast.text = text;
        Transform box2 = toast.transform.parent;
        box2.gameObject.SetActive(true);
        // Unity nesnelerinde ?? calismaz (yok olan bilesen "sahte null" doner), TryGetComponent kullan.
        if (!box2.TryGetComponent(out CanvasGroup group)) group = box2.gameObject.AddComponent<CanvasGroup>();
        group.DOKill();
        group.alpha = 1f;
        group.DOFade(0f, 0.4f).SetDelay(BackKeyRules.QuitWindow - 0.4f).SetUpdate(true).SetLink(box2.gameObject);
    }
}
