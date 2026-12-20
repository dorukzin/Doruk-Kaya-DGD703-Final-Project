using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tahtanin gorunumu ve girdisi. Kurallar Match3Board'da; burasi sadece SwapResult adimlarini canlandirir.
// Girdi: tasi surukle (en az 40 birim) ya da iki komsu tasa sirayla dokun.
public partial class PuzzleBoardView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float DragThreshold = 40f;
    private const float SwapTime = 0.15f;
    private const float ClearTime = 0.18f;
    private const float CreateTime = 0.2f;
    private const float HintDelay = 5f;

    [SerializeField] private RectTransform cellLayer;
    [SerializeField] private RectTransform pieceLayer;
    [SerializeField] private RectTransform curtainLayer;
    [SerializeField] private RectTransform effectLayer;
    [SerializeField] private RectTransform fxLayer;
    [SerializeField] private PieceView pieceTemplate;
    [SerializeField] private PuzzleArt art = new PuzzleArt();
    // Kutular olabildigince buyuk: tahta hangi boyutta olursa olsun (4x4 - 9x9) bu alana sigar.
    [SerializeField] private float maxCellSize = 172f;
    [SerializeField] private float maxBoardWidth = 1040f;
    [SerializeField] private float maxBoardHeight = 1160f;

    public event Action<GridPos, GridPos> SwapRequested;
    public event Action<GridPos> ActivateRequested;   // guclendirmeye dokunuldu

    public bool InputEnabled { get; set; }
    // Karakter guclendirmesi hedef beklerken: bir sonraki dokunus kaydirma yerine buraya gider.
    public Action<GridPos> TargetPicker { get; set; }
    public bool IsBusy { get; private set; }
    public PuzzleArt Art => art;
    public float CellSize => cell;

    private Match3Board board;
    private PieceView[,] views;
    private Image[,] curtains;
    private float cell;
    private RectTransform rect;

    private GridPos? pressed;
    private Vector2 pressLocal;
    private bool dragUsed;
    private GridPos? selected;
    private float idle;
    private Sequence hint;

    public static float FitCell(int width, int height, float maxCell, float maxW, float maxH) =>
        UnityEngine.Mathf.Floor(UnityEngine.Mathf.Min(maxCell, maxW / width, maxH / height));

    public void Build(Match3Board target)
    {
        board = target;
        rect = (RectTransform)transform;
        cell = FitCell(board.Width, board.Height, maxCellSize, maxBoardWidth, maxBoardHeight);
        rect.sizeDelta = new Vector2(board.Width * cell, board.Height * cell);
        foreach (RectTransform layer in new[] { cellLayer, pieceLayer, curtainLayer, effectLayer })
        {
            layer.anchorMin = layer.anchorMax = new Vector2(0.5f, 0.5f);
            layer.sizeDelta = rect.sizeDelta;
            layer.anchoredPosition = Vector2.zero;
        }

        views = new PieceView[board.Width, board.Height];
        curtains = new Image[board.Width, board.Height];
        BuildShape();
        BuildObstacles();
        SyncAll();
    }

    // Hucre kareleri yerine tahtanin sekline gore tek parca cerceve (bos hucrelerin etrafindan dolanir).
    private const int ShapeCellPixels = 64;
    private Texture2D shapeTexture;

    private void BuildShape()
    {
        if (shapeTexture != null) Destroy(shapeTexture);
        foreach (Transform child in cellLayer) Destroy(child.gameObject);
        Color32[] px = BoardShapeArt.Draw(board.Width, board.Height, (x, y) => board.IsPlayable(new GridPos(x, y)),
            ShapeCellPixels, out int w, out int h);
        // Proje Linear renk alaninda: renkleri dogrusala cevirip dogrusal dokuya yaziyoruz (ekranda tasarlanan renk cikar).
        bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        if (linear)
            for (int i = 0; i < px.Length; i++)
            {
                Color c = ((Color)px[i]).linear;
                c.a = px[i].a / 255f;
                px[i] = c;
            }
        shapeTexture = new Texture2D(w, h, TextureFormat.RGBA32, false, linear) { wrapMode = TextureWrapMode.Clamp, name = "BoardShape" };
        shapeTexture.SetPixels32(px);
        shapeTexture.Apply(false, true);
        var img = NewImage("BoardShape", cellLayer,
            Sprite.Create(shapeTexture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f), 0f);
        img.rectTransform.sizeDelta = new Vector2(w, h) * (cell / ShapeCellPixels);
        img.rectTransform.anchoredPosition = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (shapeTexture != null) Destroy(shapeTexture);
    }

    public Vector2 CellPos(GridPos p) =>
        new Vector2((p.X + 0.5f - board.Width * 0.5f) * cell, (p.Y + 0.5f - board.Height * 0.5f) * cell);

    // Hucrenin ekrandaki yeri, verilen katmanin (alttan-orta capali) koordinatinda.
    public Vector2 CellPosIn(RectTransform layer, GridPos p)
    {
        Vector3 world = pieceLayer.TransformPoint(CellPos(p));
        Vector2 local = layer.InverseTransformPoint(world);
        return local + new Vector2(0f, layer.rect.height * layer.pivot.y);
    }

    private Image NewImage(string name, RectTransform parent, Sprite sprite, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = new Vector2(size, size);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    private PieceView NewView(GridPos p, Piece piece)
    {
        PieceView v = Instantiate(pieceTemplate, pieceLayer);
        v.gameObject.SetActive(true);
        v.Rect.sizeDelta = new Vector2(cell * 0.92f, cell * 0.92f);
        v.Rect.anchoredPosition = CellPos(p);
        v.Set(piece, art);
        return v;
    }

    // Gorunumu tahtayla birebir esitler (animasyon sonu guvencesi).
    public void SyncAll()
    {
        for (int x = 0; x < board.Width; x++)
            for (int y = 0; y < board.Height; y++)
            {
                var p = new GridPos(x, y);
                Piece piece = board.Get(p);
                PieceView v = views[x, y];
                if (piece.IsEmpty)
                {
                    if (v != null) Destroy(v.gameObject);
                    views[x, y] = null;
                }
                else
                {
                    if (v == null) views[x, y] = v = NewView(p, piece);
                    else if (v.Piece.Color != piece.Color || v.Piece.Special != piece.Special) v.Set(piece, art);
                    v.Rect.DOKill();
                    v.Rect.anchoredPosition = CellPos(p);
                    v.Rect.localScale = Vector3.one;
                    v.Rect.localRotation = Quaternion.identity;
                }
                SyncCurtain(p, false);
            }
        SyncObstacles();
    }

    private void SyncCurtain(GridPos p, bool animate)
    {
        int layers = board.CurtainAt(p);
        Image c = curtains[p.X, p.Y];
        if (layers <= 0)
        {
            if (c == null) return;
            curtains[p.X, p.Y] = null;
            if (!animate) { Destroy(c.gameObject); return; }
            // Perde ortadan iki yana acilir (iki yarim kenarlara kayip soner).
            OpenCurtainHalves(c);
            Destroy(c.gameObject);
            return;
        }
        if (c == null)
        {
            c = NewImage("Curtain", curtainLayer, art.CurtainSprite(layers), cell + 4f);
            c.rectTransform.anchoredPosition = CellPos(p);
            curtains[p.X, p.Y] = c;
        }
        if (animate && c.sprite == art.Curtain2 && layers == 1)
        {
            // Ipli perde: ip kopar (eski gorsel buyuyup soner), altindan tek kat perde kalir.
            var snap = NewImage("RopeSnap", curtainLayer, art.Curtain2, cell + 4f);
            snap.rectTransform.anchoredPosition = c.rectTransform.anchoredPosition;
            DOTween.Sequence()
                .Append(snap.rectTransform.DOScale(1.35f, 0.3f).SetEase(Ease.OutQuad))
                .Join(snap.rectTransform.DORotate(new Vector3(0f, 0f, 12f), 0.3f))
                .Join(snap.DOFade(0f, 0.3f))
                .SetLink(snap.gameObject)
                .OnComplete(() => Destroy(snap.gameObject));
            if (fxLayer != null) UIBurst.Spawn(fxLayer, CellPosIn(fxLayer, p), art.Burst, new Color(1f, 0.82f, 0.3f), 8, cell * 0.9f);
        }
        c.sprite = art.CurtainSprite(layers);
        if (animate) c.rectTransform.DOPunchScale(new Vector3(0.18f, -0.12f, 0f), 0.25f, 6, 0.6f).SetLink(c.gameObject);
    }

    private void OpenCurtainHalves(Image source)
    {
        for (int side = 0; side < 2; side++)
        {
            var half = NewImage("CurtainHalf", curtainLayer, source.sprite, cell + 4f);
            half.type = Image.Type.Filled;
            half.fillMethod = Image.FillMethod.Horizontal;
            half.fillOrigin = side;
            half.fillAmount = 0.5f;
            half.rectTransform.anchoredPosition = source.rectTransform.anchoredPosition;
            float dx = (side == 0 ? -1f : 1f) * cell * 0.55f;
            DOTween.Sequence()
                .Append(half.rectTransform.DOAnchorPosX(half.rectTransform.anchoredPosition.x + dx, 0.4f).SetEase(Ease.OutCubic))
                .Join(half.rectTransform.DOScaleX(0.5f, 0.4f))
                .Join(half.DOFade(0f, 0.4f).SetEase(Ease.InQuad))
                .SetLink(half.gameObject)
                .OnComplete(() => Destroy(half.gameObject));
        }
    }

    // ------------------------------------------------------------ GIRDI

    public void OnPointerDown(PointerEventData e)
    {
        StopHint();
        if (!InputEnabled || IsBusy) return;
        if (!TryCell(e, out GridPos p, out Vector2 local)) return;
        pressed = p;
        pressLocal = local;
        dragUsed = false;
    }

    public void OnDrag(PointerEventData e)
    {
        if (!pressed.HasValue || dragUsed || !InputEnabled || IsBusy || TargetPicker != null) return;
        TryCell(e, out _, out Vector2 local);
        Vector2 d = local - pressLocal;
        if (d.magnitude < DragThreshold) return;
        dragUsed = true;
        GridPos from = pressed.Value;
        GridPos to = Mathf.Abs(d.x) > Mathf.Abs(d.y)
            ? new GridPos(from.X + (d.x > 0f ? 1 : -1), from.Y)
            : new GridPos(from.X, from.Y + (d.y > 0f ? 1 : -1));
        ClearSelection();
        Request(from, to);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (!pressed.HasValue) return;
        GridPos p = pressed.Value;
        pressed = null;
        if (dragUsed || !InputEnabled || IsBusy) return;

        if (TargetPicker != null)
        {
            Action<GridPos> pick = TargetPicker;
            TargetPicker = null;
            ClearSelection();
            pick(p);
            return;
        }

        if (selected.HasValue)
        {
            GridPos s = selected.Value;
            ClearSelection();
            if (s.IsAdjacent(p)) Request(s, p);
            else if (s != p) Select(p);
        }
        else if (board.Get(p).IsSpecial && !LockedCell(p)) RequestActivate(p);
        else Select(p);
    }

    private bool TryCell(PointerEventData e, out GridPos p, out Vector2 local)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(pieceLayer, e.position, e.pressEventCamera, out local);
        int x = Mathf.FloorToInt(local.x / cell + board.Width * 0.5f);
        int y = Mathf.FloorToInt(local.y / cell + board.Height * 0.5f);
        p = new GridPos(x, y);
        return board.InBounds(p) && board.IsPlayable(p);
    }

    private void Select(GridPos p)
    {
        PieceView v = views[p.X, p.Y];
        if (v == null || LockedCell(p)) return;
        selected = p;
        v.Rect.DOKill();
        v.Rect.DOScale(1.14f, 0.12f).SetEase(Ease.OutBack).SetLink(v.gameObject);
        AudioManager.Play(Sfx.Click, 1.4f, 0.4f);
    }

    private void ClearSelection()
    {
        if (!selected.HasValue) return;
        PieceView v = views[selected.Value.X, selected.Value.Y];
        if (v != null) { v.Rect.DOKill(); v.Rect.DOScale(1f, 0.1f).SetLink(v.gameObject); }
        selected = null;
    }

    private void RequestActivate(GridPos p)
    {
        if (!GuideAllowsTap(p)) { GuideNudge(); return; }
        ActivateRequested?.Invoke(p);
    }

    private void Request(GridPos a, GridPos b)
    {
        if (!board.InBounds(b) || !board.IsPlayable(b)) return;
        if (!GuideAllowsSwap(a, b)) { GuideNudge(); return; }
        SwapRequested?.Invoke(a, b);
    }

    // ------------------------------------------------------------ IPUCU

    private void Update()
    {
        if (board == null || !InputEnabled || IsBusy || GuideActive) { idle = 0f; danceTimer = 0f; return; }
        idle += Time.deltaTime;
        Dance();
        if (idle < HintDelay || hint != null) return;
        var h = board.FindHint();
        if (!h.HasValue) return;
        PieceView a = views[h.Value.a.X, h.Value.a.Y], b = views[h.Value.b.X, h.Value.b.Y];
        if (a == null || b == null) return;
        Vector2 dir = (CellPos(h.Value.b) - CellPos(h.Value.a)).normalized * cell * 0.12f;
        hint = DOTween.Sequence()
            .Append(a.Rect.DOAnchorPos(CellPos(h.Value.a) + dir, 0.25f).SetEase(Ease.InOutSine))
            .Join(b.Rect.DOAnchorPos(CellPos(h.Value.b) - dir, 0.25f).SetEase(Ease.InOutSine))
            .Append(a.Rect.DOAnchorPos(CellPos(h.Value.a), 0.25f).SetEase(Ease.InOutSine))
            .Join(b.Rect.DOAnchorPos(CellPos(h.Value.b), 0.25f).SetEase(Ease.InOutSine))
            .AppendInterval(0.8f)
            .SetLoops(-1)
            .SetLink(gameObject);
    }

    // Juice: tahta beklerken notalar ara ara muzige uyup saga sola sallanir (sadece donme; konum/olcek bozulmaz).
    private const float DanceEvery = 1.6f;
    private float danceTimer;

    private void Dance()
    {
        if (hint != null || selected.HasValue || pressed.HasValue) return;
        danceTimer += Time.deltaTime;
        if (danceTimer < DanceEvery) return;
        danceTimer = 0f;
        int count = UnityEngine.Random.Range(1, 3);
        for (int i = 0; i < count; i++)
        {
            PieceView v = views[UnityEngine.Random.Range(0, board.Width), UnityEngine.Random.Range(0, board.Height)];
            if (v == null) continue;
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            v.Rect.DOPunchRotation(new Vector3(0f, 0f, 14f * side), 0.5f, 6, 0.6f).SetLink(v.gameObject);
        }
    }

    public void StopHint()
    {
        idle = 0f;
        if (hint == null) return;
        hint.Kill();
        hint = null;
        SyncAll();
    }

    // ------------------------------------------------------------ ANIMASYON

    public void PlayInvalid(GridPos a, GridPos b, Action done)
    {
        StopHint();
        PieceView va = views[a.X, a.Y], vb = views[b.X, b.Y];
        AudioManager.Play(Sfx.Deny, 1f, 0.6f);
        bool wall = a.Y == b.Y && board.WallRight(a.X < b.X ? a : b);
        if (va == null || vb == null || LockedCell(a) || LockedCell(b) || wall)
        {
            Shake(LockedCell(a) ? a : b);
            done?.Invoke();
            return;
        }
        IsBusy = true;
        DOTween.Sequence()
            .Append(va.Rect.DOAnchorPos(CellPos(b), SwapTime))
            .Join(vb.Rect.DOAnchorPos(CellPos(a), SwapTime))
            .Append(va.Rect.DOAnchorPos(CellPos(a), SwapTime))
            .Join(vb.Rect.DOAnchorPos(CellPos(b), SwapTime))
            .SetLink(gameObject)
            .OnComplete(() => { IsBusy = false; done?.Invoke(); });
    }

    private void Shake(GridPos p)
    {
        Image c = curtains[p.X, p.Y] != null ? curtains[p.X, p.Y] : chainViews != null ? chainViews[p.X, p.Y] : null;
        RectTransform target = c != null ? c.rectTransform : views[p.X, p.Y] != null ? views[p.X, p.Y].Rect : null;
        if (target != null) target.DOShakeAnchorPos(0.25f, new Vector2(10f, 0f), 20).SetLink(target.gameObject);
    }

    public void Play(GridPos a, GridPos b, SwapResult result, Action<ResolveStep> onStep, Action done)
    {
        StopHint();
        StartCoroutine(Run(a, b, result.Steps, onStep, done, true));
    }

    // Kaydirmasiz zincir (bitis bonusu).
    public void PlaySteps(List<ResolveStep> steps, Action<ResolveStep> onStep, Action done)
    {
        StopHint();
        StartCoroutine(Run(default, default, steps, onStep, done, false));
    }

    private float longestChange;

    private IEnumerator Run(GridPos a, GridPos b, List<ResolveStep> steps, Action<ResolveStep> onStep, Action done, bool withSwap)
    {
        IsBusy = true;
        if (withSwap)
        {
            PieceView va = views[a.X, a.Y], vb = views[b.X, b.Y];
            AudioManager.Play(Sfx.Hop, 1.1f, 0.5f);
            if (va != null) va.Rect.DOAnchorPos(CellPos(b), SwapTime).SetEase(Ease.OutQuad).SetLink(va.gameObject);
            if (vb != null) vb.Rect.DOAnchorPos(CellPos(a), SwapTime).SetEase(Ease.OutQuad).SetLink(vb.gameObject);
            yield return new WaitForSeconds(SwapTime + 0.02f);
            views[a.X, a.Y] = vb;
            views[b.X, b.Y] = va;
        }

        foreach (ResolveStep step in steps)
        {
            onStep?.Invoke(step);
            float slide = PlayMoves(step);
            if (slide > 0f) yield return new WaitForSeconds(slide);
            float flight = PlayFlights(step);
            if (flight > 0f) yield return new WaitForSeconds(flight);
            bool anything = step.Cleared.Count > 0 || step.CurtainHits.Count > 0 || step.IceHits.Count > 0
                || step.ChainBreaks.Count > 0 || step.BlockHits.Count > 0 || step.BlockGone.Count > 0;
            float wave = PlayClears(step);
            foreach (var hit in step.CurtainHits) SyncCurtainHit(hit.pos);
            if (step.CurtainHits.Count > 0) AudioManager.Play(Sfx.Click, 0.8f, 0.8f);
            float obstacles = PlayObstacleHits(step);
            if (anything) yield return new WaitForSeconds(Mathf.Max(wave + ClearTime, obstacles) + 0.04f);

            foreach (var c in step.Created)
            {
                PieceView old = views[c.pos.X, c.pos.Y];
                if (old != null) Destroy(old.gameObject);
                PieceView v = NewView(c.pos, c.piece);
                views[c.pos.X, c.pos.Y] = v;
                v.Rect.localScale = Vector3.zero;
                v.Rect.DOScale(1f, CreateTime).SetEase(Ease.OutBack).SetLink(v.gameObject);
            }
            if (step.Created.Count > 0) AudioManager.Play(Sfx.PowerUp, 1.1f, 0.7f);
            // Sis: taslar yerinde baska taslara donusur (sisin icinden "pop" ile cikar).
            foreach (var c in step.Changed)
            {
                PieceView v = views[c.pos.X, c.pos.Y];
                if (v == null) continue;
                v.Set(c.piece, art);
                v.Rect.DOKill(true);
                v.Rect.localScale = Vector3.one * 0.2f;
                float d = UnityEngine.Random.Range(0f, 0.12f);
                v.Rect.DOScale(1f, 0.32f).SetDelay(d).SetEase(Ease.OutBack).SetLink(v.gameObject);
            }
            if (step.Changed.Count > 0) { AudioManager.Play(Sfx.NewLane, 1.2f, 0.7f); longestChange = 0.4f; }

            float longest = Mathf.Max(step.Created.Count > 0 ? CreateTime : 0f, longestChange);
            longestChange = 0f;
            foreach (var f in step.Falls)
            {
                PieceView v = views[f.from.X, f.from.Y];
                views[f.from.X, f.from.Y] = null;
                views[f.to.X, f.to.Y] = v;
                if (v == null) continue;
                float t = FallTime(f.from.Y - f.to.Y);
                longest = Mathf.Max(longest, t);
                Land(v, CellPos(f.to), t);
            }

            var perColumn = new Dictionary<int, int>();
            float top = board.Height * cell * 0.5f;
            foreach (var s in step.Spawned)
            {
                perColumn.TryGetValue(s.pos.X, out int k);
                perColumn[s.pos.X] = k + 1;
                PieceView v = NewView(s.pos, s.piece);
                views[s.pos.X, s.pos.Y] = v;
                Vector2 target = CellPos(s.pos);
                float startY = top + (k + 0.5f) * cell;
                v.Rect.anchoredPosition = new Vector2(target.x, startY);
                float t = FallTime(Mathf.RoundToInt((startY - target.y) / cell));
                longest = Mathf.Max(longest, t);
                Land(v, target, t);
            }
            yield return new WaitForSeconds(longest + 0.04f);
        }

        SyncAll();
        IsBusy = false;
        done?.Invoke();
    }

    private static float FallTime(int cells) => 0.12f + 0.055f * Mathf.Max(1, cells);

    // Juice: tas duser, ilk carpista jole gibi basilip (genis-basik) geri esner.
    // OutBounce'un ilk carpmasi surenin ~%36'sinda; basilma sure bitmeden biter, bekleme uzamaz.
    private static void Land(PieceView v, Vector2 target, float t)
    {
        float hit = t * 0.36f;
        DOTween.Sequence()
            .Append(v.Rect.DOAnchorPos(target, t).SetEase(Ease.OutBounce))
            .Insert(hit, v.Rect.DOScale(new Vector3(1.14f, 0.84f, 1f), 0.05f).SetEase(Ease.OutQuad))
            .Insert(hit + 0.05f, v.Rect.DOScale(Vector3.one, 0.12f).SetEase(Ease.OutBack))
            .SetLink(v.gameObject);
    }

    private void SyncCurtainHit(GridPos p) => SyncCurtain(p, true);

    // Her patlayan tasin yerinde renkli, genisleyip sonen bir halka (patlama hissi).
    private void PopRing(Vector2 at, Color tint)
    {
        if (fxLayer == null || art.Ring == null) return;
        var go = new GameObject("PopRing", typeof(RectTransform), typeof(Image));
        var r = (RectTransform)go.transform;
        r.SetParent(fxLayer, false);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
        r.anchoredPosition = at;
        r.sizeDelta = Vector2.one * cell * 0.9f;
        r.localScale = Vector3.one * 0.5f;
        var img = go.GetComponent<Image>();
        img.sprite = art.Ring;
        img.raycastTarget = false;
        img.color = new Color(Mathf.Lerp(tint.r, 1f, 0.4f), Mathf.Lerp(tint.g, 1f, 0.4f), Mathf.Lerp(tint.b, 1f, 0.4f), 0.95f);
        DOTween.Sequence()
            .Join(r.DOScale(1.45f, 0.32f).SetEase(Ease.OutCubic))
            .Join(img.DOFade(0f, 0.32f).SetEase(Ease.InQuad))
            .SetLink(go)
            .OnComplete(() => Destroy(go));
    }

    // Guclendirme patlamasi kaynaktan disari dogru dalga gibi yayilir; pena hedeflere altin isin atar.
    private float PlayClears(ResolveStep step)
    {
        var sources = new List<(GridPos pos, Piece piece)>();
        foreach (var c in step.Cleared) if (c.piece.IsSpecial) sources.Add((c.pos, c.piece));

        bool special = sources.Count > 0;
        float longest = 0f;
        foreach (var c in step.Cleared)
        {
            PieceView v = views[c.pos.X, c.pos.Y];
            views[c.pos.X, c.pos.Y] = null;
            Color tint = c.piece.Color >= 0 ? art.Tint(c.piece.Color) : new Color(1f, 0.85f, 0.3f);
            float delay = 0f;
            if (c.reason != ClearReason.Match && sources.Count > 0 && !c.piece.IsSpecial)
            {
                var src = Nearest(sources, c.pos, c.reason);
                float dist = Mathf.Abs(src.pos.X - c.pos.X) + Mathf.Abs(src.pos.Y - c.pos.Y);
                delay = c.reason == ClearReason.Pick ? 0.12f + 0.025f * dist : 0.035f * dist;
                if (c.reason == ClearReason.Pick) Zap(src.pos, c.pos, delay);
            }
            longest = Mathf.Max(longest, delay);
            if (c.piece.IsSpecial) PlaySpecialEffect(c.pos, c.piece, tint);
            Vector2 fxAt = fxLayer != null ? CellPosIn(fxLayer, c.pos) : Vector2.zero;
            DOVirtual.DelayedCall(delay, () =>
            {
                if (fxLayer != null) UIBurst.Spawn(fxLayer, fxAt, art.Burst, tint, c.piece.IsSpecial ? 12 : 5, cell * (c.piece.IsSpecial ? 1.3f : 0.7f));
                PopRing(fxAt, tint);
            }).SetLink(gameObject);
            if (v == null) continue;
            v.transform.SetAsLastSibling();
            DOTween.Sequence()
                .AppendInterval(delay)
                .Append(v.Rect.DOScale(c.piece.IsSpecial ? 1.5f : 1.22f, ClearTime * 0.35f).SetEase(Ease.OutQuad))
                .Append(v.Rect.DOScale(0f, ClearTime * 0.65f).SetEase(Ease.InBack))
                .SetLink(v.gameObject)
                .OnComplete(() => Destroy(v.gameObject));
        }
        if (step.Cleared.Count > 0)
            AudioManager.Play(Sfx.Spark, 1f + 0.08f * Mathf.Min(8, step.Combo - 1), 0.8f);
        if (special)
        {
            AudioManager.Play(Sfx.PowerUp, 0.9f, 0.9f);
            rect.DOKill(true);
            rect.DOShakeAnchorPos(0.3f, 16f, 20).SetLink(gameObject);
        }
        return longest;
    }

    private static (GridPos pos, Piece piece) Nearest(List<(GridPos pos, Piece piece)> sources, GridPos p, ClearReason reason)
    {
        var best = sources[0];
        int bestD = int.MaxValue;
        foreach (var s in sources)
        {
            bool fits = reason == ClearReason.Pick ? s.piece.Special == Special.Pick || s.piece.Special == Special.SuperPick
                : reason == ClearReason.Smoke ? s.piece.Special == Special.Smoke
                : reason == ClearReason.Firework ? s.piece.Special == Special.Firework
                : reason == ClearReason.Amp ? s.piece.Special == Special.Amp
                : reason == ClearReason.Speaker ? (s.piece.Special == Special.SpeakerRow ? s.pos.Y == p.Y : s.piece.Special == Special.SpeakerColumn && s.pos.X == p.X)
                : true;
            int d = Mathf.Abs(s.pos.X - p.X) + Mathf.Abs(s.pos.Y - p.Y) + (fits ? 0 : 1000);
            if (d < bestD) { bestD = d; best = s; }
        }
        return best;
    }

    // Penadan hedef notaya uzanan altin isin.
    private void Zap(GridPos from, GridPos to, float arrive)
    {
        Vector2 a = CellPos(from), b = CellPos(to);
        var beam = NewImage("Zap", effectLayer, art.Beam, 1f);
        beam.color = new Color(1f, 0.86f, 0.35f, 0f);
        beam.rectTransform.pivot = new Vector2(0f, 0.5f);
        beam.rectTransform.anchoredPosition = a;
        beam.rectTransform.sizeDelta = new Vector2((b - a).magnitude, cell * 0.22f);
        beam.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        beam.rectTransform.localScale = new Vector3(0f, 1f, 1f);
        float start = Mathf.Max(0f, arrive - 0.12f);
        DOTween.Sequence()
            .AppendInterval(start)
            .Append(beam.DOFade(1f, 0.04f))
            .Join(beam.rectTransform.DOScaleX(1f, arrive - start).SetEase(Ease.OutQuad))
            .Append(beam.DOFade(0f, 0.18f))
            .SetLink(beam.gameObject)
            .OnComplete(() => Destroy(beam.gameObject));
    }

    private void PlaySpecialEffect(GridPos p, Piece piece, Color tint)
    {
        Vector2 at = CellPos(p);
        var gold = new Color(1f, 0.85f, 0.35f);
        switch (piece.Special)
        {
            case Special.SpeakerRow:
            case Special.SpeakerColumn:
            {
                bool row = piece.Special == Special.SpeakerRow;
                var beam = NewImage("Beam", effectLayer, art.Beam, 1f);
                beam.color = new Color(1f, 0.95f, 0.8f, 0.95f);
                beam.rectTransform.sizeDelta = row ? new Vector2(board.Width * cell, cell * 0.6f) : new Vector2(cell * 0.6f, board.Height * cell);
                beam.rectTransform.anchoredPosition = row ? new Vector2(0f, at.y) : new Vector2(at.x, 0f);
                beam.rectTransform.localScale = row ? new Vector3(0.05f, 1f, 1f) : new Vector3(1f, 0.05f, 1f);
                DOTween.Sequence()
                    .Append(beam.rectTransform.DOScale(1f, 0.28f).SetEase(Ease.OutQuad))
                    .Append(beam.DOFade(0f, 0.3f))
                    .SetLink(beam.gameObject)
                    .OnComplete(() => Destroy(beam.gameObject));
                // Ses dalgalari: iki yone kayan halkalar.
                Vector2 dir = row ? Vector2.right : Vector2.up;
                float reach = (row ? board.Width : board.Height) * cell;
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 3; k++)
                    {
                        var wave = NewImage("SoundWave", effectLayer, art.Ring, cell * 0.9f);
                        wave.color = row ? new Color(1f, 0.55f, 0.75f, 0.9f) : new Color(0.45f, 0.8f, 1f, 0.9f);
                        wave.rectTransform.anchoredPosition = at;
                        wave.rectTransform.localScale = row ? new Vector3(0.5f, 1f, 1f) : new Vector3(1f, 0.5f, 1f);
                        DOTween.Sequence()
                            .AppendInterval(k * 0.06f)
                            .Append(wave.rectTransform.DOAnchorPos(at + dir * side * reach, 0.45f).SetEase(Ease.OutQuad))
                            .Join(wave.DOFade(0f, 0.45f).SetEase(Ease.InQuad))
                            .SetLink(wave.gameObject)
                            .OnComplete(() => Destroy(wave.gameObject));
                    }
                break;
            }
            case Special.Amp:
            {
                var flash = NewImage("AmpFlash", effectLayer, art.Cell, cell * 3f);
                flash.color = new Color(1f, 0.8f, 0.4f, 0.75f);
                flash.rectTransform.anchoredPosition = at;
                flash.rectTransform.localScale = Vector3.one * 0.3f;
                DOTween.Sequence()
                    .Append(flash.rectTransform.DOScale(1f, 0.18f).SetEase(Ease.OutBack))
                    .Append(flash.DOFade(0f, 0.3f))
                    .SetLink(flash.gameObject)
                    .OnComplete(() => Destroy(flash.gameObject));
                for (int k = 0; k < 2; k++)
                {
                    var ring = NewImage("AmpRing", effectLayer, art.Ring, cell * 3.6f);
                    ring.color = gold;
                    ring.rectTransform.anchoredPosition = at;
                    ring.rectTransform.localScale = Vector3.one * 0.2f;
                    DOTween.Sequence()
                        .AppendInterval(k * 0.12f)
                        .Append(ring.rectTransform.DOScale(1f, 0.35f).SetEase(Ease.OutQuad))
                        .Join(ring.DOFade(0f, 0.35f).SetEase(Ease.InQuad))
                        .SetLink(ring.gameObject)
                        .OnComplete(() => Destroy(ring.gameObject));
                }
                break;
            }
            case Special.Smoke:
                PlaySmokeCloud(at, p);
                AudioManager.Play(Sfx.NewLane, 0.6f, 0.9f);
                break;
            case Special.Firework:
                if (fxLayer != null) UIBurst.Spawn(fxLayer, CellPosIn(fxLayer, p), art.Burst, new Color(1f, 0.55f, 0.3f), 10, cell * 1.2f);
                break;
            default:
            {
                bool super = piece.Special == Special.SuperPick;
                var ring = NewImage("PickRing", effectLayer, art.Ring, cell * (super ? 6f : 4f));
                ring.color = super ? new Color(1f, 0.6f, 1f) : gold;
                ring.rectTransform.anchoredPosition = at;
                ring.rectTransform.localScale = Vector3.one * 0.2f;
                DOTween.Sequence()
                    .Append(ring.rectTransform.DOScale(1f, 0.3f).SetEase(Ease.OutQuad))
                    .Join(ring.DOFade(0f, 0.3f).SetEase(Ease.InQuad))
                    .SetLink(ring.gameObject)
                    .OnComplete(() => Destroy(ring.gameObject));
                break;
            }
        }
    }

    // Karistirma: taslar yeni yerlerine kayar.
    public void PlayShuffle(List<(GridPos from, GridPos to)> moves, Action done)
    {
        StopHint();
        IsBusy = true;
        var next = new PieceView[board.Width, board.Height];
        for (int x = 0; x < board.Width; x++)
            for (int y = 0; y < board.Height; y++)
                if (LockedCell(new GridPos(x, y))) next[x, y] = views[x, y];
        foreach (var m in moves)
        {
            PieceView v = views[m.from.X, m.from.Y];
            next[m.to.X, m.to.Y] = v;
            if (v != null) v.Rect.DOAnchorPos(CellPos(m.to), 0.45f).SetEase(Ease.InOutCubic).SetLink(v.gameObject);
        }
        views = next;
        AudioManager.Play(Sfx.NewLane, 1f, 0.8f);
        DOVirtual.DelayedCall(0.5f, () =>
        {
            SyncAll();
            IsBusy = false;
            done?.Invoke();
        }).SetLink(gameObject);
    }

    // DJ remiksi: taslar dalga halinde kuculup yeni renkleriyle geri "pop" eder.
    public void PlayRemix(List<GridPos> spots, Action done)
    {
        StopHint();
        IsBusy = true;
        Vector2 center = Vector2.zero;
        float last = 0f;
        foreach (GridPos p in spots)
        {
            PieceView v = views[p.X, p.Y];
            if (v == null) continue;
            float delay = (CellPos(p) - center).magnitude / cell * 0.045f;
            last = Mathf.Max(last, delay);
            Piece fresh = board.Get(p);
            v.Rect.DOKill(true);
            DOTween.Sequence()
                .AppendInterval(delay)
                .Append(v.Rect.DOScale(0f, 0.16f).SetEase(Ease.InBack))
                .AppendCallback(() => v.Set(fresh, art))
                .Append(v.Rect.DOScale(1f, 0.28f).SetEase(Ease.OutBack))
                .Join(v.Rect.DOLocalRotate(new Vector3(0f, 0f, 360f), 0.28f, RotateMode.FastBeyond360))
                .SetLink(v.gameObject);
        }
        var ring = NewImage("RemixRing", effectLayer, art.Ring, cell * 2f);
        ring.color = new Color(0.75f, 0.5f, 1f, 0.9f);
        ring.rectTransform.anchoredPosition = Vector2.zero;
        ring.rectTransform.localScale = Vector3.one * 0.2f;
        DOTween.Sequence()
            .Append(ring.rectTransform.DOScale(Mathf.Max(board.Width, board.Height) * 0.75f, last + 0.3f).SetEase(Ease.OutQuad))
            .Join(ring.DOFade(0f, last + 0.3f).SetEase(Ease.InQuad))
            .SetLink(ring.gameObject)
            .OnComplete(() => Destroy(ring.gameObject));
        AudioManager.Play(Sfx.NewLane, 1.25f, 0.9f);
        DOVirtual.DelayedCall(last + 0.5f, () =>
        {
            SyncAll();
            IsBusy = false;
            done?.Invoke();
        }).SetLink(gameObject);
    }

    // Karakter guclendirmesinin girisi: karakter kartindan tahtaya isik/dalga gelir.
    // kind: 1 tek kare (cadi yildizi), 2 iki satir (saksafon dalgasi), 3 iki sutun (korgi havlamasi).
    public void PlayBoosterCameo(int kind, GridPos p, Sprite face)
    {
        Vector2 at = CellPos(p);
        if (kind == 1)
        {
            var star = NewImage("WitchStar", effectLayer, art.Ring, cell * 1.8f);
            star.color = new Color(1f, 0.55f, 0.95f, 0.95f);
            star.rectTransform.anchoredPosition = at;
            star.rectTransform.localScale = Vector3.one * 2.4f;
            DOTween.Sequence()
                .Append(star.rectTransform.DOScale(0.4f, 0.22f).SetEase(Ease.InQuad))
                .Append(star.rectTransform.DOScale(1.6f, 0.25f).SetEase(Ease.OutQuad))
                .Join(star.DOFade(0f, 0.25f))
                .SetLink(star.gameObject)
                .OnComplete(() => Destroy(star.gameObject));
            if (fxLayer != null && art.Burst != null)
                UIBurst.Spawn(fxLayer, CellPosIn(fxLayer, p), art.Burst, new Color(1f, 0.6f, 0.95f), 16, cell * 1.4f);
        }
        else
        {
            bool rows = kind == 2;
            int size = rows ? board.Height : board.Width;
            int line = rows ? p.Y : p.X;
            int a = line + 1 < size ? line : line - 1;
            for (int k = 0; k < 2; k++)
            {
                int l = a + k;
                var beam = NewImage("BoosterBeam", effectLayer, art.Beam, 1f);
                beam.color = rows ? new Color(1f, 0.82f, 0.35f, 0.95f) : new Color(1f, 0.6f, 0.3f, 0.95f);
                Vector2 c = CellPos(rows ? new GridPos(0, l) : new GridPos(l, 0));
                beam.rectTransform.sizeDelta = rows ? new Vector2(board.Width * cell, cell * 0.8f) : new Vector2(cell * 0.8f, board.Height * cell);
                beam.rectTransform.anchoredPosition = rows ? new Vector2(0f, c.y) : new Vector2(c.x, 0f);
                beam.rectTransform.localScale = rows ? new Vector3(0.05f, 1f, 1f) : new Vector3(1f, 0.05f, 1f);
                DOTween.Sequence()
                    .AppendInterval(k * 0.06f)
                    .Append(beam.rectTransform.DOScale(1f, 0.25f).SetEase(Ease.OutQuad))
                    .Append(beam.DOFade(0f, 0.35f))
                    .SetLink(beam.gameObject)
                    .OnComplete(() => Destroy(beam.gameObject));
            }
            RectTransform b = (RectTransform)transform;
            if (!DOTween.IsTweening(b)) b.DOShakeAnchorPos(0.3f, cell * 0.1f, 18, 90f, false, true).SetLink(gameObject);
        }
        if (face != null)
        {
            var cameo = NewImage("BoosterFace", effectLayer, face, cell * 2.2f);
            cameo.rectTransform.anchoredPosition = at + Vector2.down * cell * 3f;
            cameo.rectTransform.localScale = Vector3.zero;
            DOTween.Sequence()
                .Append(cameo.rectTransform.DOScale(1f, 0.25f).SetEase(Ease.OutBack))
                .Join(cameo.rectTransform.DOAnchorPos(at + Vector2.down * cell * 1.2f, 0.3f).SetEase(Ease.OutQuad))
                .AppendInterval(0.25f)
                .Append(cameo.DOFade(0f, 0.25f))
                .SetLink(cameo.gameObject)
                .OnComplete(() => Destroy(cameo.gameObject));
        }
    }

    // Bitis bonusu icin: hucredeki tasi hoparlore cevirir (gorunum + parlama).
    public void ShowConverted(GridPos p)
    {
        PieceView v = views[p.X, p.Y];
        if (v == null) return;
        v.Set(board.Get(p), art);
        v.Rect.DOPunchScale(Vector3.one * 0.35f, 0.25f, 6, 0.5f).SetLink(v.gameObject);
    }
}
