using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Oyun ici HUD: skor (ortada), bu oyunda toplanan kivilcim (sol ustte, magaza parasi),
// sure, 3 kalp, kombo carpani ve miknatis suresi.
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

    // Koyu altin: sari yazi flas sirasinda da okunur kalsin.
    private static readonly Color FlashColor = new Color(0.45f, 0.36f, 0.08f, 1f);
    private Color counterBaseColor;
    private int shownMultiplier = 1;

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

    public void SetMagnet(float fraction)
    {
        if (magnetBar == null) return;
        magnetBar.transform.parent.gameObject.SetActive(fraction > 0f);
        magnetBar.fillAmount = fraction;
    }

    public void SetTime(float seconds)
    {
        if (timerText != null) timerText.text = FormatTime(seconds);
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
