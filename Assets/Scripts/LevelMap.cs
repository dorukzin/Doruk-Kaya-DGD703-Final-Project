using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HOME sayfasi: 50 bolumluk dikey harita. Bolumler gitarin telleri uzerinde zikzak cizer,
// 1. bolum en altta. Aralarindaki noktalar yolu gosterir. Secili top siradaki bolumun ustunde zipzip eder.
// Bir bolum bitip menuye donulunce harita yeni bolume kayar ve kilidi "pat" diye acilir.
public class LevelMap : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private RectTransform content;
    [SerializeField] private LevelNode nodeTemplate;
    [SerializeField] private RectTransform dotTemplate;
    [Tooltip("Her 10 bolumde bir araya giren sahne etiketi (STAGE 2 / GROOVE). Bos birakilabilir.")]
    [SerializeField] private RectTransform stageTemplate;
    [Tooltip("Siradaki bolumun ustunde duran top (SkinView).")]
    [SerializeField] private RectTransform marker;
    [SerializeField] private LevelPopup popup;

    [Header("Gorseller")]
    [SerializeField] private Sprite pickDone;
    [SerializeField] private Sprite pickCurrent;
    [SerializeField] private Sprite pickLocked;
    [SerializeField] private Sprite pickBoss;
    [SerializeField] private Sprite starFull;
    [SerializeField] private Sprite starEmpty;
    [SerializeField] private Color dotOn = new Color(1f, 0.96f, 0.89f, 0.95f);
    [SerializeField] private Color dotOff = new Color(1f, 1f, 1f, 0.25f);

    [Header("Yerlesim")]
    [SerializeField] private float spacing = 250f;
    [Tooltip("1. bolumun icerigin altindan yuksekligi (alttaki buton ve sekme cubugu icin bosluk).")]
    [SerializeField] private float bottomPad = 420f;
    [SerializeField] private float topPad = 300f;
    [Tooltip("Bolumlerin sirayla oturdugu x konumlari (teller: -270, 0, 270).")]
    [SerializeField] private float[] columns = { 0f, 270f, 0f, -270f };
    [SerializeField] private int dotsBetween = 3;
    [SerializeField] private float markerHeight = 150f;
    [Tooltip("Sahneler arasina eklenen fazladan dikey bosluk (etiket buraya oturur).")]
    [SerializeField] private float stageGap = 200f;
    [SerializeField] private float stageLabelX = 250f;

    private readonly List<LevelNode> nodes = new List<LevelNode>();
    private readonly List<(Image dot, int level)> dots = new List<(Image, int)>();
    private readonly List<(CanvasGroup group, int firstLevel)> stageLabels = new List<(CanvasGroup, int)>();
    private Tween currentPulse;
    private int pulseLevel;
    private Tween markerBob;
    private int shownCurrent;

    // Haritada en son gosterilen acik bolum (sahne degisince silinmez).
    private static int lastShownUnlocked;

    private void Start()
    {
        Build();
        int unlocked = PlayerData.UnlockedLevel;
        bool celebrate = lastShownUnlocked > 0 && unlocked > lastShownUnlocked;
        int from = celebrate ? lastShownUnlocked : unlocked;
        lastShownUnlocked = unlocked;

        Canvas.ForceUpdateCanvases();
        Refresh(from);
        ScrollTo(from, false);
        if (celebrate) DOVirtual.DelayedCall(0.6f, () => CelebrateUnlock(unlocked)).SetLink(gameObject);
    }

    private const int LevelsPerStage = 10;

    private float NodeY(int level) => bottomPad + (level - 1) * spacing + (level - 1) / LevelsPerStage * StageGap;

    private float StageGap => stageTemplate != null ? stageGap : 0f;

    private float NodeX(int level) => columns[(level - 1) % columns.Length];

    private Vector2 NodePosition(int level) => new Vector2(NodeX(level), NodeY(level));

    // BOSS penalari biraz daha buyuk.
    private static Vector3 BaseScale(int level) => Vector3.one * (PuzzleCatalog.Get(level).IsHard ? 1.12f : 1f);

    private void Build()
    {
        int count = PuzzleCatalog.Count;
        content.sizeDelta = new Vector2(content.sizeDelta.x, NodeY(count) + topPad);

        // Sahne etiketleri: 10. ile 11. bolumun arasinda, yolun bos tarafinda durur.
        if (stageTemplate != null)
        {
            for (int first = LevelsPerStage + 1; first <= count; first += LevelsPerStage)
            {
                RectTransform label = Instantiate(stageTemplate, content);
                label.gameObject.SetActive(true);
                label.name = "Stage" + ((first - 1) / LevelsPerStage + 1);
                float side = NodeX(first - 1) + NodeX(first) > 0f ? -1f : 1f;
                label.anchoredPosition = new Vector2(side * stageLabelX, (NodeY(first - 1) + NodeY(first)) * 0.5f);
                var text = label.GetComponentInChildren<TextMeshProUGUI>();
                if (text != null)
                    text.text = "<size=70%><color=#E5BAAF>" + Loc.F("STAGE {0}", (first - 1) / LevelsPerStage + 1) + "</color></size>\n" + Loc.T(PuzzleCatalog.StageName(first));
                var group = label.GetComponent<CanvasGroup>();
                if (group == null) group = label.gameObject.AddComponent<CanvasGroup>();
                stageLabels.Add((group, first));
            }
        }

        for (int level = 1; level < count; level++)
        {
            Vector2 a = NodePosition(level);
            Vector2 b = NodePosition(level + 1);
            for (int k = 1; k <= dotsBetween; k++)
            {
                RectTransform dot = Instantiate(dotTemplate, content);
                dot.gameObject.SetActive(true);
                dot.anchoredPosition = Vector2.Lerp(a, b, k / (dotsBetween + 1f));
                dots.Add((dot.GetComponent<Image>(), level + 1));
            }
        }

        for (int level = 1; level <= count; level++)
        {
            LevelNode node = Instantiate(nodeTemplate, content);
            node.gameObject.SetActive(true);
            node.name = "Level" + level;
            node.Rect.anchoredPosition = NodePosition(level);
            node.Rect.localScale = BaseScale(level);
            int captured = level;
            node.Button.onClick.AddListener(() => Tap(captured));
            nodes.Add(node);
        }

        // Top her zaman bolumlerin ustunde cizilsin.
        if (marker != null) marker.SetAsLastSibling();
    }

    // current: siradaki (acik ama bitmemis olabilir) bolum. Ondan sonrakiler kilitli gorunur.
    private void Refresh(int current, bool moveMarker = true)
    {
        shownCurrent = current;
        for (int i = 0; i < nodes.Count; i++)
        {
            int level = i + 1;
            bool locked = level > current;
            bool boss = PuzzleCatalog.Get(level).IsHard;
            Sprite sprite = locked ? pickLocked
                : boss ? pickBoss
                : level == current && !PlayerData.IsLevelCleared(level) ? pickCurrent
                : pickDone;
            nodes[i].Show(level, sprite, locked, locked ? 0 : PlayerData.LevelStars(level), starFull, starEmpty, boss);
        }

        foreach ((Image dot, int level) in dots) dot.color = level <= current ? dotOn : dotOff;
        foreach ((CanvasGroup group, int firstLevel) in stageLabels) group.alpha = firstLevel <= current ? 1f : 0.45f;

        StartPulse(current);
        if (moveMarker) PlaceMarker(current, false);
    }

    // Juice: siradaki bolum nabiz gibi atar.
    private void StartPulse(int level)
    {
        StopPulse();
        pulseLevel = level;
        RectTransform rect = nodes[level - 1].Rect;
        currentPulse = rect.DOScale(BaseScale(level) * 1.08f, 0.55f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(rect.gameObject);
    }

    private void StopPulse()
    {
        currentPulse?.Kill();
        if (pulseLevel > 0) nodes[pulseLevel - 1].Rect.localScale = BaseScale(pulseLevel);
        pulseLevel = 0;
    }

    private void PlaceMarker(int level, bool animate)
    {
        if (marker == null) return;
        Vector2 target = NodePosition(level) + new Vector2(0f, markerHeight);
        markerBob?.Kill();
        marker.DOKill();
        if (animate)
        {
            // Juice: top yeni bolume ziplayarak gecer.
            marker.DOJumpAnchorPos(target, 160f, 1, 0.55f).SetEase(Ease.OutQuad).SetLink(marker.gameObject)
                .OnComplete(() => StartBob(target));
        }
        else
        {
            marker.anchoredPosition = target;
            StartBob(target);
        }
    }

    private void StartBob(Vector2 target)
    {
        markerBob = marker.DOAnchorPosY(target.y + 18f, 0.5f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(marker.gameObject);
    }

    // Oyuna gecerken haritadaki top kaybolur (ortada buyuk top belirir).
    public void HideMarker()
    {
        if (marker == null) return;
        markerBob?.Kill();
        marker.DOKill();
        marker.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetLink(marker.gameObject);
    }

    public void ScrollTo(int level, bool animate)
    {
        RectTransform viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        float viewHeight = viewport.rect.height;
        float range = content.rect.height - viewHeight;
        if (range <= 0f) return;
        // Bolum ekranin alttan %40'ina gelsin.
        float target = Mathf.Clamp01((NodeY(level) - viewHeight * 0.4f) / range);
        scroll.StopMovement();
        DOTween.Kill(scroll);
        if (!animate)
        {
            scroll.verticalNormalizedPosition = target;
            return;
        }
        DOTween.To(() => scroll.verticalNormalizedPosition, value => scroll.verticalNormalizedPosition = value, target, 0.6f)
            .SetEase(Ease.InOutCubic)
            .SetTarget(scroll)
            .SetLink(gameObject);
    }

    // Juice: harita yeni bolume kayar, top ziplar, kilit acilir, pena "pop" eder ve tel tinlar.
    private void CelebrateUnlock(int level)
    {
        ScrollTo(level, true);
        DOVirtual.DelayedCall(0.55f, () =>
        {
            Refresh(level, false);
            StopPulse();
            RectTransform node = nodes[level - 1].Rect;
            node.localScale = Vector3.zero;
            node.DOScale(BaseScale(level), 0.45f).SetEase(Ease.OutBack).SetLink(node.gameObject)
                .OnComplete(() => StartPulse(level));
            PlaceMarker(level, true);
            AudioManager.Play(Sfx.NewLane, 1f, 0.8f);
        }).SetLink(gameObject);
    }

    // HOME'daki buyuk "LEVEL N" butonu: siradaki bolumun kartini acar.
    public void OpenCurrent()
    {
        if (popup != null) popup.Show(Mathf.Max(1, shownCurrent));
    }

    private void Tap(int level)
    {
        if (level > shownCurrent)
        {
            // Juice: kilitli pena sallanir.
            AudioManager.Play(Sfx.Deny, 1f, 0.6f);
            RectTransform rect = nodes[level - 1].Rect;
            rect.DOKill(true);
            rect.DOShakeAnchorPos(0.35f, new Vector2(16f, 0f), 18, 0f).SetLink(rect.gameObject);
            return;
        }
        if (popup != null) popup.Show(level);
    }
}
