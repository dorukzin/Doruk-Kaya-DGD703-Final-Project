using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Oyun ici HUD: skor (ortada), bu oyunda toplanan kivilcim (sol ustte, magaza parasi),
// sure, kalpler (bolume gore 1-3), kombo carpani, miknatis suresi ve REGULAR'da bolum hedefi cubugu.
public class GameHud : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI sparkText;
    [SerializeField] private RectTransform sparkCounter;
    [SerializeField] private Image sparkCounterBackground;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private Image[] hearts;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField] private Image magnetBar;
    [Tooltip("Sag ustteki buyuk guclendirme kutulari (sure halkasi + ikon).")]
    [SerializeField] private PowerBadge magnetBadge;
    [SerializeField] private PowerBadge shieldBadge;
    [Header("Bolum hedefi (REGULAR)")]
    [SerializeField] private RectTransform goalRoot;
    [SerializeField] private TextMeshProUGUI goalTitle;
    [SerializeField] private TextMeshProUGUI goalText;
    [SerializeField] private Image goalFill;
    [SerializeField] private Color timerColor = new Color(1f, 1f, 1f, 0.55f);
    [SerializeField] private Color timerWarningColor = new Color(1f, 0.31f, 0.6f);

    // Koyu altin: sari yazi flas sirasinda da okunur kalsin.
    private static readonly Color FlashColor = new Color(0.45f, 0.36f, 0.08f, 1f);
    private Color counterBaseColor;
    private int shownMultiplier = 1;
    private float shownGoal;
    private bool timeWarning;

    private void Awake()
    {
        if (sparkCounterBackground != null) counterBaseColor = sparkCounterBackground.color;
        if (comboText != null) comboText.alpha = 0f;
        SetMagnet(0f);
    }

    // Juice: HUD oyun acilirken yumusakca belirir (menuden gecis kesintisiz gorunsun).
    public void FadeIn(float duration)
    {
        if (group == null) return;
        group.alpha = 0f;
        DOTween.To(() => group.alpha, value => group.alpha = value, 1f, duration)
            .SetTarget(group)
            .SetLink(gameObject);
    }

    // Juice: skor artinca hafif punch.
    public void SetScore(int score, bool animate)
    {
        if (scoreText == null) return;
        scoreText.text = score.ToString();
        if (!animate) return;

        Transform t = scoreText.transform;
        t.DOKill(true);
        t.localScale = Vector3.one;
        t.DOPunchScale(Vector3.one * 0.15f, 0.25f, 6, 0.8f).SetLink(gameObject);
    }

    // Juice: kivilcim toplaninca sayac punch yapar ve altin rengi parlar.
    public void SetSparks(int sparks, bool animate)
    {
        if (sparkText != null) sparkText.text = sparks.ToString();
        if (!animate) return;

        if (sparkCounter != null)
        {
            sparkCounter.DOKill(true);
            sparkCounter.localScale = Vector3.one;
            sparkCounter.DOPunchScale(Vector3.one * 0.25f, 0.3f, 8, 0.8f).SetLink(gameObject);
        }

        if (sparkCounterBackground != null)
        {
            Image background = sparkCounterBackground;
            DOTween.Kill(background);
            background.color = FlashColor;
            DOTween.To(() => background.color, color => background.color = color, counterBaseColor, 0.35f)
                .SetTarget(background)
                .SetLink(gameObject);
        }
    }

    // Juice: carpan artinca "x3" yazisi buyuyerek belirir; sifirlaninca soner.
    public void SetCombo(int multiplier)
    {
        if (comboText == null || multiplier == shownMultiplier) return;
        bool increased = multiplier > shownMultiplier;
        shownMultiplier = multiplier;

        comboText.DOKill();
        comboText.transform.DOKill(true);
        if (multiplier <= 1)
        {
            TextMeshProUGUI text = comboText;
            DOTween.To(() => text.alpha, value => text.alpha = value, 0f, 0.25f)
                .SetTarget(text)
                .SetLink(text.gameObject);
            return;
        }

        comboText.text = "x" + multiplier;
        comboText.alpha = 1f;
        if (increased)
        {
            comboText.transform.localScale = Vector3.one * 1.8f;
            comboText.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(comboText.gameObject);
        }
    }

    public void SetMagnet(float fraction, float secondsLeft = -1f)
    {
        if (magnetBadge != null)
        {
            magnetBadge.Show(fraction > 0f);
            magnetBadge.SetFraction(fraction);
            if (secondsLeft >= 0f) magnetBadge.SetLabel(Mathf.CeilToInt(secondsLeft) + "s");
        }
        if (magnetBar == null) return;
        magnetBar.transform.parent.gameObject.SetActive(fraction > 0f);
        magnetBar.fillAmount = fraction;
    }

    // Kalkan sure tutmaz; ilk darbede kirilir. Kutu kalkan durdukca gorunur.
    public void SetShield(bool on)
    {
        if (shieldBadge == null || shieldBadge.Shown == on) return;
        shieldBadge.Show(on);
        shieldBadge.SetFraction(1f);
    }

    // ADVENTURE'da sure gosterilmez.
    public void HideTimer()
    {
        if (timerText != null) timerText.gameObject.SetActive(false);
    }

    public void SetTime(float seconds)
    {
        if (timerText != null) timerText.text = FormatTime(seconds);
    }

    // Sureli bolumlerde son saniyeler: sure yazisi pembeye doner ve nabiz gibi atar.
    public void SetTimeWarning(bool on)
    {
        if (timerText == null || on == timeWarning) return;
        timeWarning = on;
        timerText.color = on ? timerWarningColor : timerColor;
        Transform t = timerText.transform;
        t.DOKill(true);
        t.localScale = Vector3.one;
        if (on) t.DOScale(1.25f, 0.5f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    // Bolumun can sayisi kadar kalp gorunur (ADVENTURE'da 3).
    public void SetHeartCount(int count)
    {
        if (hearts == null) return;
        for (int i = 0; i < hearts.Length; i++) hearts[i].gameObject.SetActive(i < count);
    }

    public void ShowGoal(bool visible)
    {
        if (goalRoot != null) goalRoot.gameObject.SetActive(visible);
    }

    // Juice: hedef ilerledikce cubuk yumusakca dolar ve yazi kucuk bir punch yapar.
    public void SetGoal(string title, string label, float fraction)
    {
        if (goalRoot == null) return;
        if (goalTitle != null) goalTitle.text = Loc.T(title);
        if (goalText != null && goalText.text != label)
        {
            bool grew = fraction > shownGoal + 0.0001f;
            goalText.text = label;
            if (grew && fraction - shownGoal > 0.02f)
            {
                goalText.transform.DOKill(true);
                goalText.transform.localScale = Vector3.one;
                goalText.transform.DOPunchScale(Vector3.one * 0.18f, 0.25f, 6, 0.8f).SetLink(gameObject);
            }
        }
        shownGoal = fraction;
        if (goalFill != null) goalFill.fillAmount = Mathf.Clamp01(fraction);
    }

    // Juice: can gidince ilgili kalp sallanir ve soner.
    public void LoseHeart(int livesLeft)
    {
        if (hearts == null || livesLeft < 0 || livesLeft >= hearts.Length) return;

        Image heart = hearts[livesLeft];
        heart.rectTransform.DOShakeScale(0.4f, 0.6f, 12).SetLink(heart.gameObject);
        DOTween.To(() => heart.color.a, alpha =>
            {
                Color color = heart.color;
                color.a = alpha;
                heart.color = color;
            }, 0.15f, 0.4f)
            .SetLink(heart.gameObject);
    }

    public static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return (total / 60) + ":" + (total % 60).ToString("00");
    }
}
