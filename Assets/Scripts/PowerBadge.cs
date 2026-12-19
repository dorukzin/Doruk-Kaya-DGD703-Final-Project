using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Sag ustteki guclendirme kutusu (ADVENTURE): ortada guc ikonu (miknatis / kalkan),
// etrafinda kalan sureyi gosteren dairesel halka, altinda kisa yazi.
// Acilinca "pop" ile gelir, sure azalinca (son %25) halka kirmiziya doner ve kutu nabiz gibi atar.
public class PowerBadge : MonoBehaviour
{
    [SerializeField] private Image ring;
    [SerializeField] private RectTransform icon;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private Color ringColor = new Color(1f, 0.79f, 0.29f);
    [SerializeField] private Color lowColor = new Color(1f, 0.43f, 0.48f);

    private bool shown;
    private bool low;
    private Tween pulse;

    public bool Shown => shown;

    private void Awake()
    {
        if (!shown) gameObject.SetActive(false);
    }

    public void Show(bool on)
    {
        if (on == shown) return;
        shown = on;
        Transform t = transform;
        t.DOKill();
        pulse?.Kill();
        low = false;
        if (ring != null) ring.color = ringColor;
        if (on)
        {
            gameObject.SetActive(true);
            t.localScale = Vector3.zero;
            t.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetLink(gameObject);
            if (icon != null)
            {
                icon.DOKill(true);
                icon.DOPunchRotation(new Vector3(0f, 0f, 18f), 0.5f, 8, 0.6f).SetLink(gameObject);
            }
        }
        else
        {
            t.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetLink(gameObject)
                .OnComplete(() => gameObject.SetActive(false));
        }
    }

    // 1 = dolu halka, 0 = bitti. Kalkanin suresi yok: hep dolu kalir.
    public void SetFraction(float fraction)
    {
        if (ring != null) ring.fillAmount = Mathf.Clamp01(fraction);
        bool nowLow = shown && fraction < 0.25f;
        if (nowLow == low) return;
        low = nowLow;
        pulse?.Kill();
        transform.localScale = Vector3.one;
        if (ring != null) ring.color = low ? lowColor : ringColor;
        if (low)
            pulse = transform.DOScale(1.1f, 0.22f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    public void SetLabel(string text)
    {
        if (label != null) label.text = text;
    }
}
