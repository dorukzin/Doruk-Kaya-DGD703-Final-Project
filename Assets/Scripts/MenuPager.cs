using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

// Ana menunun yatay sayfalari: LEADERBOARD | ADVENTURE | HOME | SHOP | SOON.
// Parmakla saga/sola kaydirilir, birakinca en yakin sayfaya oturur (hizli bir fiske de sayfa degistirir).
// Alt cubuktaki sekmeler GoTo ile ayni yere gelir.
public class MenuPager : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Tooltip("Sayfalari tasiyan obje; sayfalar yan yana dizilidir (her biri pageWidth genisliginde).")]
    [SerializeField] private RectTransform content;
    [SerializeField] private float pageWidth = 1080f;
    [SerializeField] private int startPage = 2;
    [Tooltip("Bu kadar kaydirinca sayfa degisir (sayfa genisliginin orani).")]
    [SerializeField] private float switchFraction = 0.2f;
    [Tooltip("Bu hizdan (birim/sn) hizli fiske sayfa degistirir.")]
    [SerializeField] private float flickSpeed = 1400f;

    public event Action<int> PageChanged;

    public int Page { get; private set; }
    public int PageCount => content != null ? content.childCount : 0;
    // Popup aciksa ya da oyuna geciliyorsa kaydirma kapali.
    public bool Locked { get; set; }

    private RectTransform rect;
    private bool dragging;
    private float dragStartX;
    private Vector2 pointerStart;
    private Vector2 lastPointer;
    private float lastTime;
    private float velocity;
    private Tween snap;

    private void Awake()
    {
        rect = (RectTransform)transform;
        Page = Mathf.Clamp(startPage, 0, Mathf.Max(0, PageCount - 1));
        SetX(-Page * pageWidth);
    }

    private void Start() => FitPagesToScreen();

    private void OnRectTransformDimensionsChange() => FitPagesToScreen();

    // iPad gibi genis ekranda arayuz 1080'den genis olur: her sayfa ekranin tam genisligini alir,
    // yoksa yandaki sayfa kenardan gorunurdu.
    private void FitPagesToScreen()
    {
        if (rect == null || content == null) return;
        float width = rect.rect.width;
        if (width < 1f || Mathf.Approximately(width, pageWidth)) return;
        pageWidth = width;
        content.sizeDelta = new Vector2(width * PageCount, content.sizeDelta.y);
        for (int i = 0; i < content.childCount; i++)
        {
            var page = content.GetChild(i) as RectTransform;
            if (page == null) continue;
            page.anchoredPosition = new Vector2(i * width, page.anchoredPosition.y);
            page.sizeDelta = new Vector2(width, page.sizeDelta.y);
        }
        if (dragging) return;
        snap?.Kill();
        SetX(-Page * pageWidth);
    }

    // Menu acilirken baska sayfadan baslamak icin (oyundan donus).
    public void JumpTo(int page)
    {
        Page = Mathf.Clamp(page, 0, PageCount - 1);
        snap?.Kill();
        SetX(-Page * pageWidth);
        PageChanged?.Invoke(Page);
    }

    public void GoTo(int page)
    {
        if (Locked) return;
        page = Mathf.Clamp(page, 0, PageCount - 1);
        bool changed = page != Page;
        Page = page;
        snap?.Kill();
        // Juice: sayfa yumusak bir "OutCubic" ile yerine oturur.
        snap = DOTween.To(() => content.anchoredPosition.x, SetX, -page * pageWidth, 0.32f)
            .SetEase(Ease.OutCubic)
            .SetLink(gameObject);
        if (changed)
        {
            AudioManager.Play(Sfx.Click, 1f, 0.5f);
            PageChanged?.Invoke(Page);
        }
    }

    private void SetX(float x)
    {
        if (content != null) content.anchoredPosition = new Vector2(x, content.anchoredPosition.y);
    }

    private bool ToLocal(PointerEventData eventData, out Vector2 local)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out local);
    }

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = true;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Locked || !ToLocal(eventData, out pointerStart)) return;
        snap?.Kill();
        dragging = true;
        dragStartX = content.anchoredPosition.x;
        lastPointer = pointerStart;
        lastTime = Time.unscaledTime;
        velocity = 0f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || !ToLocal(eventData, out Vector2 local)) return;

        float x = dragStartX + (local.x - pointerStart.x);
        // Kenarlarda lastik etkisi: ilk/son sayfadan disari cekince yavas gelir.
        float min = -(PageCount - 1) * pageWidth;
        if (x > 0f) x *= 0.35f;
        else if (x < min) x = min + (x - min) * 0.35f;
        SetX(x);

        float dt = Mathf.Max(0.0001f, Time.unscaledTime - lastTime);
        velocity = Mathf.Lerp(velocity, (local.x - lastPointer.x) / dt, 0.5f);
        lastPointer = local;
        lastTime = Time.unscaledTime;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging) return;
        dragging = false;

        float moved = content.anchoredPosition.x - (-Page * pageWidth);
        int target = Page;
        if (moved < -pageWidth * switchFraction || velocity < -flickSpeed) target = Page + 1;
        else if (moved > pageWidth * switchFraction || velocity > flickSpeed) target = Page - 1;
        GoTo(target);
    }
}
