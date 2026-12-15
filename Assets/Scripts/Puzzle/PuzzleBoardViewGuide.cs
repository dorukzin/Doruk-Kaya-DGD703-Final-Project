using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Uygulamali ogretici: tahtanin geri kalani kararir, hedef hucre(ler) parlar; sadece gosterilen
// hamle (dokunma ya da yer degistirme) kabul edilir.
public partial class PuzzleBoardView
{
    private GridPos? guideTap;
    private (GridPos a, GridPos b)? guideSwap;
    private RectTransform guideLayer;
    private static Sprite whiteSprite;
    private readonly List<Tween> guideTweens = new List<Tween>();

    public bool GuideActive => guideTap.HasValue || guideSwap.HasValue;

    public void GuideTap(GridPos p)
    {
        EndGuide();
        guideTap = p;
        BuildGuide(new[] { p });
        Pulse(p);
    }

    public void GuideSwap(GridPos a, GridPos b)
    {
        EndGuide();
        guideSwap = (a, b);
        BuildGuide(new[] { a, b });
        Pulse(a);
        Pulse(b);
        // Hayalet tas a'dan b'ye kayar (nasil kaydirilacagini gosterir).
        PieceView va = views[a.X, a.Y];
        if (va == null) return;
        var ghost = NewImage("GuideGhost", guideLayer, art.ColorSprite(board.Get(a).Color), cell * 0.8f);
        ghost.color = new Color(1f, 1f, 1f, 0f);
        ghost.rectTransform.anchoredPosition = GPos(a);
        guideTweens.Add(DOTween.Sequence()
            .Append(ghost.DOFade(0.75f, 0.2f))
            .Append(ghost.rectTransform.DOAnchorPos(GPos(b), 0.55f).SetEase(Ease.InOutSine))
            .Append(ghost.DOFade(0f, 0.2f))
            .AppendCallback(() => ghost.rectTransform.anchoredPosition = GPos(a))
            .AppendInterval(0.35f)
            .SetLoops(-1)
            .SetLink(ghost.gameObject));
    }

    public void EndGuide()
    {
        guideTap = null;
        guideSwap = null;
        foreach (var t in guideTweens) t.Kill();
        guideTweens.Clear();
        if (guideLayer != null) Destroy(guideLayer.gameObject);
        guideLayer = null;
    }

    private Vector2 GPos(GridPos p) => fxLayer != null ? CellPosIn(fxLayer, p) : CellPos(p);

    private bool GuideAllowsTap(GridPos p) => !GuideActive || (guideTap.HasValue && guideTap.Value == p);

    private bool GuideAllowsSwap(GridPos a, GridPos b)
    {
        if (!GuideActive) return true;
        if (!guideSwap.HasValue) return false;
        var g = guideSwap.Value;
        return (g.a == a && g.b == b) || (g.a == b && g.b == a);
    }

    private void GuideNudge()
    {
        AudioManager.Play(Sfx.Deny, 1f, 0.4f);
        if (guideLayer != null) guideLayer.DOPunchScale(Vector3.one * 0.03f, 0.2f, 6).SetLink(guideLayer.gameObject);
    }

    // Karartma: hedef hucrelerin kutusu disinda kalan dort serit (dokunuslari engellemez).
    private void BuildGuide(GridPos[] cells)
    {
        guideLayer = new GameObject("GuideLayer", typeof(RectTransform)).GetComponent<RectTransform>();
        // Tahtanin disindaki efekt katmanina (tuvalin en ustune yakin) kurulur.
        RectTransform host = fxLayer != null ? fxLayer : (RectTransform)transform;
        guideLayer.SetParent(host, false);
        guideLayer.anchorMin = guideLayer.anchorMax = new Vector2(0.5f, 0f);
        guideLayer.pivot = new Vector2(0.5f, 0.5f);
        guideLayer.sizeDelta = Vector2.zero;
        guideLayer.anchoredPosition = Vector2.zero;
        guideLayer.SetAsLastSibling();

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        foreach (var c in cells)
        {
            Vector2 at = GPos(c);
            min = Vector2.Min(min, at - Vector2.one * cell * 0.5f);
            max = Vector2.Max(max, at + Vector2.one * cell * 0.5f);
        }
        var dim = new Color(0.03f, 0.01f, 0.01f, 0.86f); // lineer renk uzayinda gozle gorulur karartma
        // Sinirlar katmanin alt-ortasina gore; seritler katmani (host) kaplayacak sekilde yapisik kurulur.
        RectTransform area = host;
        float w = area.rect.width, h = area.rect.height;
        Rect hole = Rect.MinMaxRect(min.x + w * 0.5f, min.y, max.x + w * 0.5f, max.y); // sol-alt koke gore
        Strip(area, new Rect(0f, hole.yMax, w, h - hole.yMax), dim);
        Strip(area, new Rect(0f, 0f, w, hole.yMin), dim);
        Strip(area, new Rect(0f, hole.yMin, hole.xMin, hole.height), dim);
        Strip(area, new Rect(hole.xMax, hole.yMin, w - hole.xMax, hole.height), dim);
    }

    private void Strip(RectTransform area, Rect r, Color color)
    {
        if (r.width <= 0f || r.height <= 0f) return;
        if (whiteSprite == null)
            whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
        var img = NewImage("GuideDim", guideLayer, whiteSprite, 1f);
        img.color = color;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 0f);
        rt.sizeDelta = r.size;
        rt.anchoredPosition = new Vector2(r.xMin - area.rect.width * 0.5f, r.yMin);
        rt.SetAsFirstSibling();
    }

    // Hedef hucrede genisleyen halka (dokun isareti).
    private void Pulse(GridPos p)
    {
        var ring = NewImage("GuidePulse", guideLayer, art.Ring, cell * 1.1f);
        ring.color = new Color(1f, 0.9f, 0.5f, 0.9f);
        ring.rectTransform.anchoredPosition = GPos(p);
        guideTweens.Add(DOTween.Sequence()
            .Append(ring.rectTransform.DOScale(1.25f, 0.6f).From(0.75f).SetEase(Ease.OutQuad))
            .Join(ring.DOFade(0f, 0.6f).From(0.9f))
            .AppendInterval(0.15f)
            .SetLoops(-1)
            .SetLink(ring.gameObject));
        PieceView v = views[p.X, p.Y];
        if (v != null)
            guideTweens.Add(v.Rect.DOScale(1.1f, 0.4f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(v.gameObject));
    }
}
