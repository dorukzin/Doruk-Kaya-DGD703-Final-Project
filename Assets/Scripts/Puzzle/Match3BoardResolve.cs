using System;
using System.Collections.Generic;

// Hamle cozumu: kaydirma, guclendirmeler, birlesimler, dusme, dogma ve zincirleme.
public partial class Match3Board
{
    private const int MaxChain = 60;

    private readonly HashSet<GridPos> curtainHitThisMove = new HashSet<GridPos>();
    private HashSet<GridPos> clearSet = new HashSet<GridPos>();
    private readonly Queue<(GridPos pos, Piece piece)> activations = new Queue<(GridPos, Piece)>();

    public SwapResult TrySwap(GridPos a, GridPos b)
    {
        var res = new SwapResult();
        if (!InBounds(a) || !InBounds(b) || !a.IsAdjacent(b)) return res;
        if (!CanSwapCell(a.X, a.Y) || !CanSwapCell(b.X, b.Y)) return res;
        if (!SwapMakesSomething(a, b)) return res;

        Piece pa = cells[a.X, a.Y], pb = cells[b.X, b.Y];
        cells[a.X, a.Y] = pb;
        cells[b.X, b.Y] = pa; // kaydirilan tas artik b'de
        res.Valid = true;

        curtainHitThisMove.Clear();
        clearSet = new HashSet<GridPos>();
        activations.Clear();
        var first = new ResolveStep();

        if (pa.IsSpecial && pb.IsSpecial) ApplyCombo(first, pa, b, pb, a);
        else if (pa.Special == Special.Pick || pb.Special == Special.Pick)
        {
            // Pena bir notayla: o renkteki butun notalar gider.
            GridPos pickPos = pa.Special == Special.Pick ? b : a;
            Piece other = pa.Special == Special.Pick ? pb : pa;
            Consume(first, pickPos, ClearReason.Pick);
            HitColor(first, other.Color, ClearReason.Pick);
        }
        else if (pa.IsSpecial) Hit(first, b, ClearReason.Match);   // kaydirilan hoparlor/amfi yeni yerinde patlar
        else if (pb.IsSpecial) Hit(first, a, ClearReason.Match);

        swapA = a;
        swapB = b;
        Resolve(res, first);
        swapA = null;
        swapB = null;
        return res;
    }

    // Guclendirmeye dokunma: kaydirmadan patlar (hamle sayilir). Duz taslarda gecersiz.
    public SwapResult TryActivate(GridPos p)
    {
        if (!InBounds(p) || !IsFree(p.X, p.Y) || !cells[p.X, p.Y].IsSpecial) return new SwapResult();
        return Detonate(p);
    }

    // Kaydirmadan zincir cozumu (ornegin bitis bonusu: bir tasi hoparlore cevirip patlatmak).
    public SwapResult Detonate(GridPos p)
    {
        var res = new SwapResult();
        if (!IsFree(p.X, p.Y) || cells[p.X, p.Y].IsEmpty) return res;
        res.Valid = true;
        curtainHitThisMove.Clear();
        clearSet = new HashSet<GridPos>();
        activations.Clear();
        var first = new ResolveStep();
        Hit(first, p, ClearReason.Match);
        Resolve(res, first);
        return res;
    }

    public void SetPiece(GridPos p, Piece piece)
    {
        if (IsPlayable(p)) cells[p.X, p.Y] = piece;
    }

    private void Resolve(SwapResult res, ResolveStep step)
    {
        for (int combo = 1; combo <= MaxChain; combo++)
        {
            step.Combo = combo;
            foreach (var g in FindMatches())
            {
                foreach (var c in g.Cells)
                {
                    Hit(step, c, ClearReason.Match);
                    HitCurtain(step, new GridPos(c.X + 1, c.Y));
                    HitCurtain(step, new GridPos(c.X - 1, c.Y));
                    HitCurtain(step, new GridPos(c.X, c.Y + 1));
                    HitCurtain(step, new GridPos(c.X, c.Y - 1));
                }
                if (g.Creates != Special.None)
                    step.Created.Add((g.Origin, new Piece(-1, g.Creates)));
            }
            while (activations.Count > 0)
            {
                var act = activations.Dequeue();
                Activate(step, act.pos, act.piece);
            }

            bool any = step.Cleared.Count > 0 || step.CurtainHits.Count > 0 || step.Created.Count > 0;
            if (!any) break;

            foreach (var p in clearSet) cells[p.X, p.Y] = Piece.Empty;
            foreach (var c in step.Created) cells[c.pos.X, c.pos.Y] = c.piece;
            Collapse(step);
            res.Steps.Add(step);

            swapA = null;
            swapB = null;
            clearSet = new HashSet<GridPos>();
            if (FindMatches().Count == 0) break;
            step = new ResolveStep();
        }
    }

    // Hucreye vurur: perde varsa bir kat acar, yoksa tasi temizler (guclendirme ise kuyruga girer).
    private void Hit(ResolveStep step, GridPos p, ClearReason reason)
    {
        if (!IsPlayable(p)) return;
        if (curtains[p.X, p.Y] > 0) { HitCurtain(step, p); return; }
        var piece = cells[p.X, p.Y];
        if (piece.IsEmpty || clearSet.Contains(p)) return;
        clearSet.Add(p);
        step.Cleared.Add((p, piece, reason));
        if (piece.IsSpecial) activations.Enqueue((p, piece));
    }

    // Kaydirilan guclendirme birlesimde kullanilir: temizlenir ama kendi etkisi ayrica calismaz.
    private void Consume(ResolveStep step, GridPos p, ClearReason reason)
    {
        if (clearSet.Contains(p)) return;
        clearSet.Add(p);
        step.Cleared.Add((p, cells[p.X, p.Y], reason));
    }

    private void HitCurtain(ResolveStep step, GridPos p)
    {
        if (!IsPlayable(p) || curtains[p.X, p.Y] <= 0 || curtainHitThisMove.Contains(p)) return;
        curtainHitThisMove.Add(p);
        curtains[p.X, p.Y]--;
        step.CurtainHits.Add((p, curtains[p.X, p.Y]));
    }

    private void HitColor(ResolveStep step, int color, ClearReason reason)
    {
        if (color < 0) return;
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (IsFree(x, y) && cells[x, y].Color == color) Hit(step, new GridPos(x, y), reason);
    }

    private void HitRect(ResolveStep step, int x0, int y0, int x1, int y1, ClearReason reason)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                Hit(step, new GridPos(x, y), reason);
    }

    private void Activate(ResolveStep step, GridPos p, Piece piece)
    {
        switch (piece.Special)
        {
            case Special.SpeakerRow: HitRect(step, 0, p.Y, Width - 1, p.Y, ClearReason.Speaker); break;
            case Special.SpeakerColumn: HitRect(step, p.X, 0, p.X, Height - 1, ClearReason.Speaker); break;
            case Special.Amp: HitRect(step, p.X - 1, p.Y - 1, p.X + 1, p.Y + 1, ClearReason.Amp); break;
            case Special.Pick: HitColor(step, PickColor(), ClearReason.Pick); break;
        }
    }

    // Dokunulan pena hangi rengi silsin: tahtada kalan hedef renkler varsa onlardan en coku,
    // hedef renk yoksa tahtadaki renklerden rastgele biri.
    public int[] GoalColors { get; set; }

    private int PickColor()
    {
        var count = ColorCounts();
        int best = -1;
        if (GoalColors != null)
            foreach (int c in GoalColors)
                if (c >= 0 && c < 6 && count[c] > 0 && (best < 0 || count[c] > count[best])) best = c;
        if (best >= 0) return best;
        var present = new List<int>();
        for (int c = 0; c < 6; c++) if (count[c] > 0) present.Add(c);
        return present.Count == 0 ? -1 : present[rng.Next(present.Count)];
    }

    private int[] ColorCounts()
    {
        var count = new int[6];
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (IsFree(x, y) && cells[x, y].Color >= 0 && !clearSet.Contains(new GridPos(x, y))) count[cells[x, y].Color]++;
        return count;
    }

    private static bool IsSpeaker(Special s) => s == Special.SpeakerRow || s == Special.SpeakerColumn;

    // a: kaydirilan guclendirme (artik center'da), b: hedefteki guclendirme (artik otherPos'ta).
    private void ApplyCombo(ResolveStep step, Piece a, GridPos center, Piece b, GridPos otherPos)
    {
        Consume(step, center, ClearReason.Combo);
        Consume(step, otherPos, ClearReason.Combo);
        Special s1 = a.Special, s2 = b.Special;
        int cx = center.X, cy = center.Y;

        if (s1 == Special.Pick && s2 == Special.Pick)
        {
            HitRect(step, 0, 0, Width - 1, Height - 1, ClearReason.Combo);
        }
        else if (s1 == Special.Pick || s2 == Special.Pick)
        {
            // Pena + hoparlor/amfi: en kalabalik renkteki notalar o guclendirmeye donusup patlar.
            Piece other = s1 == Special.Pick ? b : a;
            int color = PickColor();
            int i = 0;
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                {
                    var p = new GridPos(x, y);
                    if (!IsFree(x, y) || clearSet.Contains(p) || color < 0 || cells[x, y].Color != color || cells[x, y].IsSpecial) continue;
                    Special t = IsSpeaker(other.Special) ? (i++ % 2 == 0 ? Special.SpeakerRow : Special.SpeakerColumn) : other.Special;
                    cells[x, y] = new Piece(-1, t);
                    Hit(step, p, ClearReason.Combo);
                }
        }
        else if (IsSpeaker(s1) && IsSpeaker(s2))
        {
            HitRect(step, 0, cy, Width - 1, cy, ClearReason.Combo);
            HitRect(step, cx, 0, cx, Height - 1, ClearReason.Combo);
        }
        else if (s1 == Special.Amp && s2 == Special.Amp)
        {
            HitRect(step, cx - 2, cy - 2, cx + 2, cy + 2, ClearReason.Combo);
        }
        else
        {
            // hoparlor + amfi: 3 satir + 3 sutun
            HitRect(step, 0, cy - 1, Width - 1, cy + 1, ClearReason.Combo);
            HitRect(step, cx - 1, 0, cx + 1, Height - 1, ClearReason.Combo);
        }
    }

    // Sutun sutun asagi dusme; delik ve perdeli hucreler atlanir, ustten yeni tas dogar.
    private void Collapse(ResolveStep step)
    {
        var slots = new List<int>();
        for (int x = 0; x < Width; x++)
        {
            slots.Clear();
            for (int y = 0; y < Height; y++) if (IsFree(x, y)) slots.Add(y);
            int write = 0;
            for (int read = 0; read < slots.Count; read++)
            {
                int ry = slots[read];
                if (cells[x, ry].IsEmpty) continue;
                int wy = slots[write++];
                if (wy != ry)
                {
                    cells[x, wy] = cells[x, ry];
                    cells[x, ry] = Piece.Empty;
                    step.Falls.Add((new GridPos(x, ry), new GridPos(x, wy)));
                }
            }
            for (; write < slots.Count; write++)
            {
                int wy = slots[write];
                var piece = new Piece(RandomColor(), Special.None);
                cells[x, wy] = piece;
                step.Spawned.Add((new GridPos(x, wy), piece));
            }
        }
    }
}
