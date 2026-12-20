using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Engellerin gorunumu: buz (tas alti), zincir/blok/kablo/bant/teleport (tas ustu) ve vurulma animasyonlari.
public partial class PuzzleBoardView
{
    private RectTransform iceLayer;
    private RectTransform obstacleLayer;
    private Image[,] iceViews;
    private Image[,] chainViews;
    private readonly Dictionary<int, Image> blockViews = new Dictionary<int, Image>();
    private readonly List<GameObject> chainLinks = new List<GameObject>();

    private RectTransform MakeLayer(string name, int siblingIndex)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(pieceLayer.parent, false);
        rt.SetSiblingIndex(siblingIndex);
        return rt;
    }

    // Buz katmani taslarin hemen altinda, engel katmani hemen ustunde (perdenin altinda).
    private void BuildObstacles()
    {
        if (iceLayer == null) iceLayer = MakeLayer("IceLayer", pieceLayer.GetSiblingIndex());
        if (obstacleLayer == null) obstacleLayer = MakeLayer("ObstacleLayer", pieceLayer.GetSiblingIndex() + 1);
        foreach (RectTransform layer in new[] { iceLayer, obstacleLayer })
        {
            layer.anchorMin = layer.anchorMax = new Vector2(0.5f, 0.5f);
            layer.sizeDelta = rect.sizeDelta;
            layer.anchoredPosition = Vector2.zero;
            foreach (Transform child in layer) Destroy(child.gameObject);
        }
        iceViews = new Image[board.Width, board.Height];
        chainViews = new Image[board.Width, board.Height];
        blockViews.Clear();
        chainLinks.Clear();

        // Bant oklari: dongude bir sonraki hucreye bakar.
        foreach (var loop in board.Conveyors)
            for (int i = 0; i < loop.Count; i++)
            {
                GridPos from = loop[i], to = loop[(i + 1) % loop.Count];
                var arrow = NewImage("Conveyor", iceLayer, Or(art.ConveyorArrow, art.Cell), cell);
                if (art.ConveyorArrow == null) arrow.color = new Color(1f, 0.85f, 0.3f, 0.25f);
                arrow.rectTransform.anchoredPosition = CellPos(from);
                Vector2 d = CellPos(to) - CellPos(from);
                arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                arrow.transform.SetAsFirstSibling();
            }

        // Teleport halkalari (cift basina ayni renk tonu).
        int pair = 0;
        foreach (var t in board.Teleports)
        {
            Color tone = Color.HSVToRGB(Mathf.Repeat(0.75f + pair * 0.17f, 1f), 0.45f, 1f);
            foreach (GridPos p in new[] { t.a, t.b })
            {
                var ring = NewImage("Teleport", iceLayer, Or(art.Teleport, art.Ring), cell * 1.02f);
                ring.color = tone;
                ring.rectTransform.anchoredPosition = CellPos(p);
                ring.rectTransform.DORotate(new Vector3(0f, 0f, -360f), 4f, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear).SetLoops(-1).SetLink(ring.gameObject);
            }
            pair++;
        }

        // Kablolar: iki hucre arasindaki dikey cizgi.
        for (int x = 0; x < board.Width; x++)
            for (int y = 0; y < board.Height; y++)
            {
                var p = new GridPos(x, y);
                if (!board.WallRight(p)) continue;
                var cable = NewImage("Cable", obstacleLayer, Or(art.Cable, art.Cell), cell);
                cable.rectTransform.sizeDelta = new Vector2(cell * 0.26f, cell * 1.04f);
                if (art.Cable == null) cable.color = new Color(0.15f, 0.15f, 0.18f, 1f);
                cable.rectTransform.anchoredPosition = CellPos(p) + new Vector2(cell * 0.5f, 0f);
            }

        SyncObstacles();
    }

    private static Sprite Or(Sprite a, Sprite b) => a != null ? a : b;

    private Vector2 BlockCenter(Block b)
    {
        Vector2 sum = Vector2.zero;
        foreach (var c in b.Cells) sum += CellPos(c);
        return sum / b.Cells.Count;
    }

    private static Vector2Int BlockSize(Block b)
    {
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (var c in b.Cells)
        {
            minX = Mathf.Min(minX, c.X); maxX = Mathf.Max(maxX, c.X);
            minY = Mathf.Min(minY, c.Y); maxY = Mathf.Max(maxY, c.Y);
        }
        return new Vector2Int(maxX - minX + 1, maxY - minY + 1);
    }

    // Engel gorunumlerini tahtayla esitler (animasyonsuz).
    private void SyncObstacles()
    {
        if (iceViews == null) return;
        for (int x = 0; x < board.Width; x++)
            for (int y = 0; y < board.Height; y++)
            {
                var p = new GridPos(x, y);
                SetIce(p, board.IceAt(p));
                SetChain(p, board.ChainAt(p));
            }

        var alive = new HashSet<int>();
        foreach (Block b in board.Blocks)
        {
            alive.Add(b.Id);
            if (!blockViews.TryGetValue(b.Id, out Image img) || img == null)
            {
                Vector2Int size = BlockSize(b);
                img = NewImage("Block", obstacleLayer, Or(art.BlockSprite(b), art.Cell), cell);
                if (art.BlockSprite(b) == null) img.color = new Color(0.4f, 0.3f, 0.25f, 1f);
                img.rectTransform.sizeDelta = new Vector2(size.x, size.y) * cell * 0.98f;
                img.rectTransform.anchoredPosition = BlockCenter(b);
                blockViews[b.Id] = img;
            }
            Sprite s = art.BlockSprite(b);
            if (s != null) img.sprite = s;
            if (b.Type == BlockType.Drum) img.color = Color.Lerp(new Color(1f, 0.55f, 0.55f), Color.white, b.Hp / 4f);
        }
        var dead = new List<int>();
        foreach (var kv in blockViews) if (!alive.Contains(kv.Key)) dead.Add(kv.Key);
        foreach (int id in dead)
        {
            if (blockViews[id] != null) Destroy(blockViews[id].gameObject);
            blockViews.Remove(id);
        }
        RebuildChainLinks();
    }

    private void SetIce(GridPos p, int layers)
    {
        Image img = iceViews[p.X, p.Y];
        if (layers <= 0)
        {
            if (img != null) Destroy(img.gameObject);
            iceViews[p.X, p.Y] = null;
            return;
        }
        if (img == null)
        {
            img = NewImage("Ice", iceLayer, Or(art.IceSprite(layers), art.Cell), cell * 0.98f);
            if (art.Ice1 == null) img.color = new Color(0.6f, 0.88f, 1f, 0.55f);
            img.rectTransform.anchoredPosition = CellPos(p);
            iceViews[p.X, p.Y] = img;
        }
        if (art.IceSprite(layers) != null) img.sprite = art.IceSprite(layers);
    }

    private void SetChain(GridPos p, bool on)
    {
        Image img = chainViews[p.X, p.Y];
        if (!on)
        {
            if (img != null) Destroy(img.gameObject);
            chainViews[p.X, p.Y] = null;
            return;
        }
        if (img != null) return;
        img = NewImage("Chain", obstacleLayer, Or(art.Chain, art.Ring), cell * 1.02f);
        if (art.Chain == null) img.color = new Color(0.75f, 0.8f, 0.88f, 1f);
        img.rectTransform.anchoredPosition = CellPos(p);
        chainViews[p.X, p.Y] = img;
    }

    // Sarmasik gorunumu: yan yana ya da ust uste zincirli hucreler arasina baglanti halkasi.
    private void RebuildChainLinks()
    {
        foreach (var go in chainLinks) if (go != null) Destroy(go);
        chainLinks.Clear();
        if (art.ChainLink == null) return;
        for (int x = 0; x < board.Width; x++)
            for (int y = 0; y < board.Height; y++)
            {
                var p = new GridPos(x, y);
                if (!board.ChainAt(p)) continue;
                foreach (var n in new[] { new GridPos(x + 1, y), new GridPos(x, y + 1) })
                {
                    if (!board.ChainAt(n)) continue;
                    var link = NewImage("ChainLink", obstacleLayer, art.ChainLink, cell);
                    link.rectTransform.sizeDelta = new Vector2(cell * 0.8f, cell * 0.4f);
                    link.rectTransform.anchoredPosition = (CellPos(p) + CellPos(n)) * 0.5f;
                    if (n.Y != y) link.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
                    link.transform.SetAsFirstSibling();
                    chainLinks.Add(link.gameObject);
                }
            }
    }

    // Bir adimin engel olaylarini canlandirir; en uzun sureyi dondurur.
    private float PlayObstacleHits(ResolveStep step)
    {
        float longest = 0f;
        foreach (var h in step.IceHits)
        {
            Image img = iceViews[h.pos.X, h.pos.Y];
            if (img == null) continue;
            if (fxLayer != null) UIBurst.Spawn(fxLayer, CellPosIn(fxLayer, h.pos), art.Burst, new Color(0.75f, 0.95f, 1f), 7, cell * 0.8f);
            if (h.left <= 0)
            {
                iceViews[h.pos.X, h.pos.Y] = null;
                DOTween.Sequence()
                    .Append(img.rectTransform.DOScale(1.15f, 0.1f))
                    .Append(img.DOFade(0f, 0.2f))
                    .SetLink(img.gameObject)
                    .OnComplete(() => Destroy(img.gameObject));
            }
            else
            {
                img.sprite = Or(art.IceSprite(h.left), img.sprite);
                img.rectTransform.DOPunchScale(Vector3.one * 0.12f, 0.2f, 6, 0.5f).SetLink(img.gameObject);
            }
            longest = Mathf.Max(longest, 0.3f);
        }
        if (step.IceHits.Count > 0) AudioManager.Play(Sfx.Click, 1.6f, 0.7f);

        foreach (GridPos p in step.ChainBreaks)
        {
            Image img = chainViews[p.X, p.Y];
            chainViews[p.X, p.Y] = null;
            if (img == null) continue;
            // Zincir ortadan kopar: iki yarisi yana dusup soner.
            for (int side = 0; side < 2; side++)
            {
                var half = NewImage("ChainHalf", effectLayer, img.sprite, cell * 1.02f);
                half.color = img.color;
                half.type = Image.Type.Filled;
                half.fillMethod = Image.FillMethod.Horizontal;
                half.fillOrigin = side;
                half.fillAmount = 0.5f;
                half.rectTransform.anchoredPosition = img.rectTransform.anchoredPosition;
                float dx = (side == 0 ? -1f : 1f) * cell * 0.35f;
                DOTween.Sequence()
                    .Append(half.rectTransform.DOAnchorPos(half.rectTransform.anchoredPosition + new Vector2(dx, -cell * 0.6f), 0.4f).SetEase(Ease.InQuad))
                    .Join(half.rectTransform.DORotate(new Vector3(0f, 0f, side == 0 ? 25f : -25f), 0.4f))
                    .Join(half.DOFade(0f, 0.4f).SetEase(Ease.InQuad))
                    .SetLink(half.gameObject)
                    .OnComplete(() => Destroy(half.gameObject));
            }
            Destroy(img.gameObject);
            longest = Mathf.Max(longest, 0.25f);
        }
        if (step.ChainBreaks.Count > 0)
        {
            AudioManager.Play(Sfx.Deny, 1.5f, 0.6f);
            RebuildChainLinks();
        }

        foreach (var hit in step.BlockHits)
        {
            if (!blockViews.TryGetValue(hit.id, out Image img) || img == null) continue;
            Block b = FindBlock(hit.id);
            if (b != null && art.BlockSprite(b) != null) img.sprite = art.BlockSprite(b);
            if (b != null && b.Type == BlockType.Drum) img.color = Color.Lerp(new Color(1f, 0.55f, 0.55f), Color.white, b.Hp / 4f);
            img.rectTransform.DOKill(true);
            img.rectTransform.DOShakeAnchorPos(0.25f, new Vector2(cell * 0.08f, cell * 0.04f), 18).SetLink(img.gameObject);
            if (fxLayer != null)
            {
                Vector3 world = obstacleLayer.TransformPoint(img.rectTransform.anchoredPosition);
                Vector2 local = (Vector2)fxLayer.InverseTransformPoint(world) + new Vector2(0f, fxLayer.rect.height * fxLayer.pivot.y);
                UIBurst.Spawn(fxLayer, local, art.Burst, new Color(0.85f, 0.6f, 0.35f), 6, cell * 0.8f);
            }
            longest = Mathf.Max(longest, 0.25f);
        }
        if (step.BlockHits.Count > 0) AudioManager.Play(Sfx.Hop, 0.7f, 0.7f);

        foreach (Block gone in step.BlockGone)
        {
            if (!blockViews.TryGetValue(gone.Id, out Image img) || img == null) continue;
            blockViews.Remove(gone.Id);
            DOTween.Sequence()
                .Append(img.rectTransform.DOScale(1.2f, 0.12f).SetEase(Ease.OutQuad))
                .Append(img.rectTransform.DOScale(0f, 0.22f).SetEase(Ease.InBack))
                .Join(img.DOFade(0f, 0.22f))
                .SetLink(img.gameObject)
                .OnComplete(() => Destroy(img.gameObject));
            if (gone.Type == BlockType.Drum) PlaySpecialEffect(gone.Cells[0], new Piece(-1, Special.Amp), Color.white);
            longest = Mathf.Max(longest, 0.34f);
        }
        if (step.BlockGone.Count > 0) AudioManager.Play(Sfx.PowerUp, 0.8f, 0.8f);
        return longest;
    }

    private Block FindBlock(int id)
    {
        foreach (Block b in board.Blocks) if (b.Id == id) return b;
        return null;
    }

    // Havai fisek ucusu: kaynaktan hedefe yay cizerek giden roket.
    private float PlayFlights(ResolveStep step)
    {
        float longest = 0f;
        foreach (var f in step.Flights)
        {
            var rocket = NewImage("Rocket", effectLayer, art.SpecialSprite(Special.Firework), cell * 0.8f);
            Vector2 a = CellPos(f.from), b = CellPos(f.to);
            Vector2 mid = (a + b) * 0.5f + Vector2.up * cell * 2.2f;
            rocket.rectTransform.anchoredPosition = a;
            const float time = 0.45f;
            DOVirtual.Float(0f, 1f, time, t =>
            {
                Vector2 p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * mid + t * t * b;
                Vector2 tangent = 2 * (1 - t) * (mid - a) + 2 * t * (b - mid);
                rocket.rectTransform.anchoredPosition = p;
                rocket.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg - 90f);
            }).SetEase(Ease.InOutSine).SetLink(rocket.gameObject).OnComplete(() =>
            {
                if (fxLayer != null) UIBurst.Spawn(fxLayer, CellPosIn(fxLayer, f.to), art.Burst, new Color(1f, 0.6f, 0.3f), 14, cell * 1.6f);
                Destroy(rocket.gameObject);
            });
            longest = time;
        }
        if (step.Flights.Count > 0) AudioManager.Play(Sfx.Go, 1.3f, 0.7f);
        return longest;
    }

    // Bant ve teleport kaymasi: taslar ayni anda yeni yerlerine gider.
    private float PlayMoves(ResolveStep step)
    {
        if (step.Moves.Count == 0) return 0f;
        var moved = new List<(PieceView v, GridPos to)>();
        foreach (var m in step.Moves) moved.Add((views[m.from.X, m.from.Y], m.to));
        foreach (var m in step.Moves) views[m.from.X, m.from.Y] = null;
        foreach (var mv in moved)
        {
            views[mv.to.X, mv.to.Y] = mv.v;
            if (mv.v != null) mv.v.Rect.DOAnchorPos(CellPos(mv.to), 0.3f).SetEase(Ease.InOutQuad).SetLink(mv.v.gameObject);
        }
        AudioManager.Play(Sfx.NewLane, 1.3f, 0.5f);
        return 0.32f;
    }

    // Juice: mor-lila duman halkasi disa dogru kabarir, ortada parlak bir flas, sok dalgasi ve yildiz saciliyor.
    private void PlaySmokeCloud(Vector2 at, GridPos p)
    {
        Color[] tints = { new Color(0.86f, 0.78f, 1f, 0.97f), new Color(0.97f, 0.94f, 1f, 0.97f), new Color(0.74f, 0.6f, 0.95f, 0.95f) };
        // 5x5 alani kaplayan sis: bulutlar merkezden disa kabarir, alan bir sure sisin altinda kalir
        // (bu sirada taslar degisir), sonra sis yukari suzulup dagilir.
        int k = 0;
        for (int dx = -2; dx <= 2; dx++)
            for (int dy = -2; dy <= 2; dy++)
            {
                if ((dx + dy) % 2 != 0 && Mathf.Abs(dx) + Mathf.Abs(dy) > 1) continue;
                k++;
                var cloud = NewImage("Smoke", effectLayer, Or(art.SmokeCloud, art.Ring), cell * (dx == 0 && dy == 0 ? 2.6f : 2.1f));
                cloud.color = tints[k % tints.Length];
                Vector2 target = at + new Vector2(dx, dy) * cell + Random.insideUnitCircle * cell * 0.15f;
                cloud.rectTransform.anchoredPosition = at;
                cloud.rectTransform.localScale = Vector3.one * 0.2f;
                cloud.rectTransform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
                float delay = (Mathf.Abs(dx) + Mathf.Abs(dy)) * 0.03f;
                DOTween.Sequence()
                    .AppendInterval(delay)
                    .Append(cloud.rectTransform.DOScale(1f + Random.Range(0f, 0.2f), 0.32f).SetEase(Ease.OutBack))
                    .Join(cloud.rectTransform.DOAnchorPos(target, 0.32f).SetEase(Ease.OutCubic))
                    .Join(cloud.rectTransform.DOLocalRotate(new Vector3(0f, 0f, Random.Range(-40f, 40f)), 1.3f, RotateMode.LocalAxisAdd))
                    .AppendInterval(0.45f - delay)
                    .Append(cloud.rectTransform.DOAnchorPos(target + Vector2.up * cell * 0.6f, 0.5f).SetEase(Ease.InQuad))
                    .Join(cloud.DOFade(0f, 0.5f))
                    .SetLink(cloud.gameObject)
                    .OnComplete(() => Destroy(cloud.gameObject));
            }

        var flash = NewImage("SmokeFlash", effectLayer, Or(art.SmokeCloud, art.Ring), cell * 2f);
        flash.color = new Color(1f, 0.95f, 0.75f, 0.9f);
        flash.rectTransform.anchoredPosition = at;
        flash.rectTransform.localScale = Vector3.one * 0.3f;
        DOTween.Sequence()
            .Append(flash.rectTransform.DOScale(1.3f, 0.18f).SetEase(Ease.OutQuad))
            .Join(flash.DOFade(0f, 0.25f).SetEase(Ease.InQuad))
            .SetLink(flash.gameObject)
            .OnComplete(() => Destroy(flash.gameObject));

        var ring = NewImage("SmokeRing", effectLayer, art.Ring, cell * 6f);
        ring.color = new Color(0.8f, 0.62f, 1f, 0.9f);
        ring.rectTransform.anchoredPosition = at;
        ring.rectTransform.localScale = Vector3.one * 0.15f;
        DOTween.Sequence()
            .Append(ring.rectTransform.DOScale(1f, 0.4f).SetEase(Ease.OutQuad))
            .Join(ring.DOFade(0f, 0.4f).SetEase(Ease.InQuad))
            .SetLink(ring.gameObject)
            .OnComplete(() => Destroy(ring.gameObject));

        if (fxLayer != null && art.Burst != null)
            UIBurst.Spawn(fxLayer, CellPosIn(fxLayer, p), art.Burst, new Color(0.85f, 0.7f, 1f), 14, cell * 1.6f);

        // Tahta kisa bir sarsinti yapar.
        RectTransform board = (RectTransform)transform;
        if (!DOTween.IsTweening(board)) board.DOShakeAnchorPos(0.3f, cell * 0.12f, 18, 90f, false, true).SetLink(gameObject);
    }

    private bool LockedCell(GridPos p) => board.CurtainAt(p) > 0 || board.ChainAt(p);
}
