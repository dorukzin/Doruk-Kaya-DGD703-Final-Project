using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main Menu: butonlar (Inspector'daki OnClick ile bagli), kivilcim kasasi, en iyi skor ve oyuna gecis.
// Oyuna iki yoldan girilir: PLAY butonu ya da ortadaki topa dokunmak. Ikisi de ayni gecisi oynatir:
// menu dagilir, yan seritler ortadaki cizgiye cekilir, top ziplayip cizginin ustune duser.
// Game sahnesi tam bu goruntuyle (tek cizgi, altta top) acildigi icin gecis kesintisiz gorunur.
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private PanelAnimator settingsPanel;
    [SerializeField] private ShopMenu shop;
    [SerializeField] private RectTransform buttonGroup;
    [SerializeField] private RectTransform header;
    [SerializeField] private CanvasGroup[] fadeOnPlay;
    [SerializeField] private RectTransform lanesRoot;
    [SerializeField] private RectTransform orb;
    [SerializeField] private TextMeshProUGUI tapText;
    [SerializeField] private TextMeshProUGUI bestText;
    [SerializeField] private TextMeshProUGUI walletText;
    [SerializeField] private RectTransform fxLayer;
    [SerializeField] private Sprite burstSprite;
    [SerializeField] private Color landColor = new Color(0.18f, 0.95f, 0.82f);
    [SerializeField] private string gameSceneName = "Game";
    [Tooltip("Oyun sahnesinde topun ekranin altindan yuksekligi (Game sahnesindeki PlayerOrb ile ayni).")]
    [SerializeField] private float gameOrbY = 390f;

    // Menu dusus animasyonunu oynattiysa Game sahnesi ayni dususu tekrar oynatmaz.
    private static bool handoff;

    private bool isLeaving;
    private Tween orbIdle;
    private Tween tapPulse;

    public static bool ConsumeHandoff()
    {
        bool value = handoff;
        handoff = false;
        return value;
    }

    private void Start()
    {
        Time.timeScale = 1f; // oyundan Pause ile donulduyse diye
        if (settingsPanel != null) settingsPanel.HideInstant();
        if (shop != null) shop.HideInstant();
        PlayButtonsIntro();
        ShowBest();
        if (walletText != null) walletText.text = PlayerData.Sparks.ToString();
        StartOrbIdle();
    }

    private void ShowBest()
    {
        if (bestText == null) return;
        int best = PlayerData.BestScore;
        bestText.gameObject.SetActive(best > 0);
        bestText.text = "BEST " + best;
    }

    // Juice: butonlar sirayla "pop" ederek ekrana gelir.
    private void PlayButtonsIntro()
    {
        if (buttonGroup == null) return;

        for (int i = 0; i < buttonGroup.childCount; i++)
        {
            Transform button = buttonGroup.GetChild(i);
            button.localScale = Vector3.zero;
            button.DOScale(1f, 0.4f)
                .SetEase(Ease.OutBack)
                .SetDelay(0.15f + i * 0.08f)
                .SetLink(button.gameObject);
        }
    }

    // Juice: top yavasca yukari asagi suzulur, "TAP THE ORB" yazisi nabiz gibi yanip soner.
    private void StartOrbIdle()
    {
        if (orb != null)
        {
            float baseY = orb.anchoredPosition.y;
            orbIdle = DOTween.To(() => orb.anchoredPosition.y, SetOrbY, baseY + 16f, 1.1f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(orb.gameObject);
        }

        if (tapText != null)
        {
            TextMeshProUGUI text = tapText;
            tapPulse = DOTween.To(() => text.alpha, value => text.alpha = value, 0.3f, 0.8f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(text.gameObject);
        }
    }

    private void SetOrbY(float y)
    {
        orb.anchoredPosition = new Vector2(orb.anchoredPosition.x, y);
    }

    // PLAY butonu ve topa dokunma ayni yere gelir.
    public void Play()
    {
        if (isLeaving) return;
        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogWarning("Play: '" + gameSceneName + "' sahnesi Build Profiles listesinde yok.");
            return;
        }
        isLeaving = true;
        PlayTransition();
    }

    private void PlayTransition()
    {
        orbIdle?.Kill();
        tapPulse?.Kill();
        if (tapText != null) Fade(tapText, 0f, 0.15f);

        // Butonlar sirayla asagi kayar.
        if (buttonGroup != null)
        {
            for (int i = 0; i < buttonGroup.childCount; i++)
            {
                var button = (RectTransform)buttonGroup.GetChild(i);
                button.DOKill();
                float y = button.anchoredPosition.y;
                DOTween.To(() => button.anchoredPosition.y, value => button.anchoredPosition = new Vector2(button.anchoredPosition.x, value), y - 900f, 0.4f)
                    .SetEase(Ease.InBack)
                    .SetDelay(i * 0.04f)
                    .SetLink(button.gameObject);
            }
        }

        // Baslik yukari ucar, kasa ve surum yazisi soner.
        if (header != null)
        {
            float y = header.anchoredPosition.y;
            DOTween.To(() => header.anchoredPosition.y, value => header.anchoredPosition = new Vector2(header.anchoredPosition.x, value), y + 500f, 0.45f)
                .SetEase(Ease.InBack)
                .SetLink(header.gameObject);
        }
        if (fadeOnPlay != null)
            foreach (CanvasGroup group in fadeOnPlay)
                if (group != null) DOTween.To(() => group.alpha, value => group.alpha = value, 0f, 0.3f).SetLink(group.gameObject);

        MergeLanes();
        DropOrb();
    }

    // Yan seritler ortadaki cizgiye cekilip kaybolur; kalan cizgi ekranin tepesine kadar uzar.
    private void MergeLanes()
    {
        if (lanesRoot == null) return;

        foreach (RectTransform child in lanesRoot)
        {
            if (Mathf.Abs(child.anchoredPosition.x) < 1f) continue;
            RectTransform lane = child;
            DOTween.To(() => lane.anchoredPosition.x, value => lane.anchoredPosition = new Vector2(value, lane.anchoredPosition.y), 0f, 0.4f)
                .SetEase(Ease.InCubic)
                .SetLink(lane.gameObject);
            var image = lane.GetComponent<Image>();
            if (image != null) Fade(image, 0f, 0.4f);
        }

        DOTween.To(() => lanesRoot.offsetMax, value => lanesRoot.offsetMax = value, Vector2.zero, 0.5f)
            .SetDelay(0.2f)
            .SetEase(Ease.OutCubic)
            .SetLink(lanesRoot.gameObject);
    }

    // Juice: top kucuk bir ziplayisla yukari cikar, sonra hizlanarak cizginin ustune duser ve ezilir.
    private void DropOrb()
    {
        if (orb == null)
        {
            DOVirtual.DelayedCall(0.6f, LoadGame).SetLink(gameObject);
            return;
        }

        AudioManager.Play(Sfx.Hop, 1.1f, 0.7f);
        float startY = orb.anchoredPosition.y;
        float canvasHeight = ((RectTransform)orb.parent).rect.height;
        float groundY = -(canvasHeight - gameOrbY); // top ust-ortaya gore konumlu

        DOTween.Sequence()
            .AppendInterval(0.1f)
            .Append(DOTween.To(() => orb.anchoredPosition.y, SetOrbY, startY + 150f, 0.22f).SetEase(Ease.OutQuad))
            .Append(DOTween.To(() => orb.anchoredPosition.y, SetOrbY, groundY, 0.4f).SetEase(Ease.InQuad))
            .AppendCallback(Land)
            .AppendInterval(0.35f)
            .AppendCallback(LoadGame)
            .SetLink(gameObject);
    }

    private void Land()
    {
        AudioManager.Play(Sfx.Land);
        orb.DOPunchScale(new Vector3(0.45f, -0.35f, 0f), 0.35f, 6, 0.7f).SetLink(orb.gameObject);
        UIBurst.Spawn(fxLayer, new Vector2(orb.anchoredPosition.x, gameOrbY), burstSprite, landColor, 10, 140f);
    }

    private void LoadGame()
    {
        handoff = true;
        SceneManager.LoadScene(gameSceneName);
    }

    private static void Fade(TextMeshProUGUI text, float target, float duration)
    {
        DOTween.To(() => text.alpha, value => text.alpha = value, target, duration).SetLink(text.gameObject);
    }

    private static void Fade(Graphic graphic, float target, float duration)
    {
        DOTween.To(() => graphic.color.a, value =>
        {
            Color color = graphic.color;
            color.a = value;
            graphic.color = color;
        }, target, duration).SetLink(graphic.gameObject);
    }

    public void OpenShop()
    {
        if (shop != null && !isLeaving) shop.Open();
    }

    // Settings paneli: fade in + pop ile acilir, daha hizli kapanir (PanelAnimator).
    public void OpenSettings()
    {
        if (settingsPanel != null && !isLeaving) settingsPanel.Open();
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.Hide();
    }

    public void Quit()
    {
        if (isLeaving) return;
        isLeaving = true;
        DOVirtual.DelayedCall(0.25f, QuitGame, true);
    }

    private void QuitGame()
    {
        Debug.Log("Quit");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
