using DG.Tweening;
using TMPro;
using UnityEngine;

// Alt sekme cubugu: LEADERBOARD | ADVENTURE | HOME | SHOP | SOON.
// Aktif sekmenin arkasina mor bir "kart" kayar, ikonu yukari kalkip buyur ve adi gorunur.
public class MenuNavBar : MonoBehaviour
{
    [SerializeField] private MenuPager pager;
    [SerializeField] private RectTransform highlight;
    [SerializeField] private RectTransform[] tabs;
    [SerializeField] private RectTransform[] icons;
    [SerializeField] private TextMeshProUGUI[] labels;
    [SerializeField] private float iconY = 6f;
    [SerializeField] private float activeLift = 40f;
    [SerializeField] private float activeScale = 1.3f;

    private int shown = -1;

    private void Start()
    {
        pager.PageChanged += page => Select(page, true);
        Select(pager.Page, false);
    }

    // Sekme butonlarinin OnClick'ine sekme numarasiyla bagli.
    public void Tap(int index)
    {
        pager.GoTo(index);
    }

    private void Select(int page, bool animate)
    {
        if (page == shown) return;
        shown = page;
        float duration = animate ? 0.3f : 0f;

        if (highlight != null && page < tabs.Length)
        {
            highlight.DOKill();
            if (animate) highlight.DOAnchorPosX(tabs[page].anchoredPosition.x, duration).SetEase(Ease.OutBack).SetLink(highlight.gameObject);
            else highlight.anchoredPosition = new Vector2(tabs[page].anchoredPosition.x, highlight.anchoredPosition.y);
        }

        for (int i = 0; i < icons.Length; i++)
        {
            bool active = i == page;
            RectTransform icon = icons[i];
            icon.DOKill();
            float y = iconY + (active ? activeLift : 0f);
            float scale = active ? activeScale : 1f;
            if (animate)
            {
                icon.DOAnchorPosY(y, duration).SetEase(Ease.OutBack).SetLink(icon.gameObject);
                icon.DOScale(scale, duration).SetEase(Ease.OutBack).SetLink(icon.gameObject);
            }
            else
            {
                icon.anchoredPosition = new Vector2(icon.anchoredPosition.x, y);
                icon.localScale = Vector3.one * scale;
            }

            if (i >= labels.Length || labels[i] == null) continue;
            TextMeshProUGUI label = labels[i];
            DOTween.Kill(label);
            float alpha = active ? 1f : 0f;
            if (animate) DOTween.To(() => label.alpha, value => label.alpha = value, alpha, duration * 0.8f).SetTarget(label).SetLink(label.gameObject);
            else label.alpha = alpha;
        }
    }
}
