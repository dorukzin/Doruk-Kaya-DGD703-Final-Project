using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ana ekranin sag ustundeki SOHRET YOLU baloncugu: basamak, ilerleme halkasi ve alinmayi bekleyen odul sayisi.
public class FameBubble : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI tierText;
    [SerializeField] private Image progressRing;
    [SerializeField] private GameObject badge;
    [SerializeField] private TextMeshProUGUI badgeText;
    [SerializeField] private RectTransform bubble;

    private Tween pulse;

    private void OnEnable()
    {
        Fame.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        Fame.Changed -= Refresh;
        pulse?.Kill();
    }

    public void Refresh()
    {
        var s = Fame.State;
        int tier = FameRoad.TierOf(s.Sp);
        if (tierText != null) tierText.text = tier.ToString();
        if (progressRing != null) progressRing.fillAmount = FameRoad.Progress(s.Sp);
        int claimable = Fame.Claimable;
        if (badge != null) badge.SetActive(claimable > 0);
        if (badgeText != null) badgeText.text = claimable > 9 ? "9+" : claimable.ToString();

        // Juice: alinacak odul varsa baloncuk nefes alir.
        pulse?.Kill();
        if (bubble == null) return;
        bubble.localScale = Vector3.one;
        if (claimable > 0)
            pulse = bubble.DOScale(1.08f, 0.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(bubble.gameObject);
    }
}
