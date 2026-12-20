using System;
using System.Collections.Generic;

// Eslestirme tahtasi: durum + kurallar. Unity'ye bagli degil, editorde test edilir.
// Koordinat: X soldan saga, Y alttan uste (0 = alt satir).
public partial class Match3Board
{
    public int Width { get; private set; }
    public int Height { get; private set; }
    public int Colors { get; private set; }
    public SpecialUnlock Unlocks { get; set; }

    private Piece[,] cells;
    private bool[,] playable;
    private int[,] curtains;
    private readonly Random rng;

    // Hamlede kaydirilan iki hucre (eslesmede guclendirmenin cikacagi yer icin).
    private GridPos? swapA;
    private GridPos? swapB;

    public Match3Board(int width, int height, int colors, bool[,] playable, int[,] curtains, int seed)
    {
        Width = width;
        Height = height;
        Colors = Math.Max(3, Math.Min(6, colors));
        rng = new Random(seed);
        cells = new Piece[width, height];
        this.playable = new bool[width, height];
        this.curtains = new int[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                this.playable[x, y] = playable == null || playable[x, y];
                this.curtains[x, y] = curtains == null || !this.playable[x, y] ? 0 : Math.Max(0, Math.Min(2, curtains[x, y]));
            }
        InitLayers();
        FillFresh();
    }

    public Piece Get(GridPos p) => InBounds(p) ? cells[p.X, p.Y] : Piece.Empty;
    public bool IsPlayable(GridPos p) => InBounds(p) && playable[p.X, p.Y];
    public int CurtainAt(GridPos p) => InBounds(p) ? curtains[p.X, p.Y] : 0;
    public bool InBounds(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

    // Perdesiz, bloksuz, zincirsiz oynanabilir hucre: tas kayabilir, dusebilir.
    private bool IsFree(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && playable[x, y] && curtains[x, y] == 0
        && blockId[x, y] < 0 && !chain[x, y];

    // Tas tutan hucre (zincirli tas da sayilir): eslesebilir, renk temizligine girer.
    private bool Holds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && playable[x, y] && curtains[x, y] == 0
        && blockId[x, y] < 0;

    // Test kurulumu: satirlar ustten alta. 0-5 renk, # delik, . bos, h/v/a/p = SpeakerRow/SpeakerColumn/Amp/Pick (renksiz).
    public void SetForTest(string[] rows)
    {
        Height = rows.Length;
        Width = rows[0].Length;
        cells = new Piece[Width, Height];
        playable = new bool[Width, Height];
        curtains = new int[Width, Height];
        InitLayers();
        for (int r = 0; r < Height; r++)
        {
            int y = Height - 1 - r;
            for (int x = 0; x < Width; x++)
            {
                char c = rows[r][x];
                playable[x, y] = c != '#';
                cells[x, y] = Piece.Empty;
                if (c >= '0' && c <= '5') cells[x, y] = new Piece(c - '0', Special.None);
                else if (c == 'h') cells[x, y] = new Piece(-1, Special.SpeakerRow);
                else if (c == 'v') cells[x, y] = new Piece(-1, Special.SpeakerColumn);
                else if (c == 'a') cells[x, y] = new Piece(-1, Special.Amp);
                else if (c == 'p') cells[x, y] = new Piece(-1, Special.Pick);
                else if (c == 's') cells[x, y] = new Piece(-1, Special.SuperPick);
                else if (c == 'f') cells[x, y] = new Piece(-1, Special.Firework);
                else if (c == 'm') cells[x, y] = new Piece(-1, Special.Smoke);
            }
        }
    }

    public void SetCurtainForTest(GridPos p, int layers) => curtains[p.X, p.Y] = layers;

    private int RandomColor() => rng.Next(Colors);

    // Tahtayi hazir eslesme olmadan ve en az bir olasi hamleyle doldurur.
    private void FillFresh()
    {
        for (int attempt = 0; attempt < 200; attempt++)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (!playable[x, y] || HasBlock(x, y)) { cells[x, y] = Piece.Empty; continue; }
                    int color;
                    int guard = 0;
                    do { color = RandomColor(); }
                    while (guard++ < 50 && MakesRunAt(x, y, color));
                    cells[x, y] = new Piece(color, Special.None);
                }
            if (FindMatches().Count == 0 && HasPossibleMove()) return;
        }
    }

    private bool MakesRunAt(int x, int y, int color)
    {
        bool SameAt(int cx, int cy) => cx >= 0 && cy >= 0 && playable[cx, cy] && cells[cx, cy].Special == Special.None && cells[cx, cy].Color == color;
        return (SameAt(x - 1, y) && SameAt(x - 2, y)) || (SameAt(x, y - 1) && SameAt(x, y - 2))
            || (SameAt(x - 1, y) && SameAt(x, y - 1) && SameAt(x - 1, y - 1));
    }

    private bool Matchable(int x, int y) => Holds(x, y) && cells[x, y].Color >= 0;

    public List<MatchGroup> FindMatches()
    {
        // Yatay ve dikey kosular; ortak hucresi olanlar tek grup.
        // kind: 0 yatay, 1 dikey, 2 kare (2x2 ayni renk)
        var runs = new List<(List<GridPos> cells, int kind)>();
        for (int y = 0; y < Height; y++)
        {
            int x = 0;
            while (x < Width)
            {
                if (!Matchable(x, y)) { x++; continue; }
                int c = cells[x, y].Color, end = x + 1;
                while (end < Width && Matchable(end, y) && cells[end, y].Color == c) end++;
                if (end - x >= 3)
                {
                    var l = new List<GridPos>();
                    for (int i = x; i < end; i++) l.Add(new GridPos(i, y));
                    runs.Add((l, 0));
                }
                x = end;
            }
        }
        for (int x = 0; x < Width; x++)
        {
            int y = 0;
            while (y < Height)
            {
                if (!Matchable(x, y)) { y++; continue; }
                int c = cells[x, y].Color, end = y + 1;
                while (end < Height && Matchable(x, end) && cells[x, end].Color == c) end++;
                if (end - y >= 3)
                {
                    var l = new List<GridPos>();
                    for (int i = y; i < end; i++) l.Add(new GridPos(x, i));
                    runs.Add((l, 1));
                }
                y = end;
            }
        }

        // 2x2 kare: dort ayni renk tas da patlar (AMFI cikarir).
        for (int x = 0; x + 1 < Width; x++)
            for (int y = 0; y + 1 < Height; y++)
            {
                if (!Matchable(x, y) || !Matchable(x + 1, y) || !Matchable(x, y + 1) || !Matchable(x + 1, y + 1)) continue;
                int c = cells[x, y].Color;
                if (cells[x + 1, y].Color != c || cells[x, y + 1].Color != c || cells[x + 1, y + 1].Color != c) continue;
                runs.Add((new List<GridPos> { new GridPos(x, y), new GridPos(x + 1, y), new GridPos(x, y + 1), new GridPos(x + 1, y + 1) }, 2));
            }

        // Birlesim (union-find) ortak hucre uzerinden.
        int n = runs.Count;
        var parent = new int[n];
        for (int i = 0; i < n; i++) parent[i] = i;
        int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
        var owner = new Dictionary<GridPos, int>();
        for (int i = 0; i < n; i++)
            foreach (var p in runs[i].cells)
            {
                if (owner.TryGetValue(p, out int j)) parent[Find(i)] = Find(j);
                else owner[p] = i;
            }

        var groups = new List<MatchGroup>();
        var byRoot = new Dictionary<int, (MatchGroup g, int longest, bool h, bool v, bool sq)>();
        var runsOf = new Dictionary<int, List<int>>();
        for (int i = 0; i < n; i++)
        {
            int r = Find(i);
            if (!runsOf.TryGetValue(r, out var list)) runsOf[r] = list = new List<int>();
            list.Add(i);
            if (!byRoot.TryGetValue(r, out var e))
            {
                e = (new MatchGroup { Color = cells[runs[i].cells[0].X, runs[i].cells[0].Y].Color }, 0, false, false, false);
                groups.Add(e.g);
            }
            foreach (var p in runs[i].cells) if (!e.g.Cells.Contains(p)) e.g.Cells.Add(p);
            if (runs[i].kind == 2) e.sq = true;
            else
            {
                e.longest = Math.Max(e.longest, runs[i].cells.Count);
                if (runs[i].kind == 0) e.h = true; else e.v = true;
            }
            byRoot[r] = e;
        }
        foreach (var kv in byRoot)
        {
            var e = kv.Value;
            var g = e.g;
            bool super = (Unlocks & SpecialUnlock.SuperPick) != 0, firework = (Unlocks & SpecialUnlock.Firework) != 0,
                smoke = (Unlocks & SpecialUnlock.Smoke) != 0;
            if (e.longest >= 5) g.Creates = super && e.h && e.v ? Special.SuperPick : Special.Pick;
            else if (e.h && e.v) g.Creates = smoke && !HasSmoke() && IsTShape(runs, runsOf[kv.Key]) ? Special.Smoke : Special.Amp;
            else if (e.longest == 4) g.Creates = e.h ? Special.SpeakerColumn : Special.SpeakerRow;
            else if (e.sq) g.Creates = firework ? Special.Firework : Special.Amp;
            else g.Creates = Special.None;

            g.Origin = g.Cells[0];
            foreach (var c in g.Cells) if (!chain[c.X, c.Y]) { g.Origin = c; break; }
            if (swapB.HasValue && g.Cells.Contains(swapB.Value)) g.Origin = swapB.Value;
            else if (swapA.HasValue && g.Cells.Contains(swapA.Value)) g.Origin = swapA.Value;
            else if (g.Creates == Special.Amp || g.Creates == Special.Smoke)
            {
                // L/T kosesi: hem yatay hem dikey kosuda olan hucre.
                foreach (var p in g.Cells)
                {
                    bool inH = g.Cells.Contains(new GridPos(p.X - 1, p.Y)) || g.Cells.Contains(new GridPos(p.X + 1, p.Y));
                    bool inV = g.Cells.Contains(new GridPos(p.X, p.Y - 1)) || g.Cells.Contains(new GridPos(p.X, p.Y + 1));
                    if (inH && inV) { g.Origin = p; break; }
                }
            }
        }
        return groups;
    }

    // T (ya da arti): yatay ve dikey kosunun kesistigi hucre, kosulardan en az birinin ortasinda. L'de iki ucta.
    private static bool IsTShape(List<(List<GridPos> cells, int kind)> runs, List<int> group)
    {
        foreach (int hi in group)
        {
            if (runs[hi].kind != 0) continue;
            foreach (int vi in group)
            {
                if (runs[vi].kind != 1) continue;
                var h = runs[hi].cells;
                var v = runs[vi].cells;
                for (int k = 0; k < v.Count; k++)
                {
                    int ih = h.IndexOf(v[k]);
                    if (ih < 0) continue;
                    bool midH = ih > 0 && ih < h.Count - 1;
                    bool midV = k > 0 && k < v.Count - 1;
                    if (midH || midV) return true;
                }
            }
        }
        return false;
    }

    private bool CanSwapCell(int x, int y) => IsFree(x, y) && !cells[x, y].IsEmpty;

    private bool SwapMakesSomething(GridPos a, GridPos b)
    {
        var pa = cells[a.X, a.Y];
        var pb = cells[b.X, b.Y];
        // Guclendirme herhangi bir komsuyla yer degistirince patlar.
        if (pa.IsSpecial || pb.IsSpecial) return true;
        cells[a.X, a.Y] = pb;
        cells[b.X, b.Y] = pa;
        bool any = FindMatches().Count > 0;
        cells[a.X, a.Y] = pa;
        cells[b.X, b.Y] = pb;
        return any;
    }

    // Guclendirmeye dokunmak da bir hamledir.
    public bool HasPossibleMove() => FindHint().HasValue || FindSpecialCell().HasValue;

    public GridPos? FindSpecialCell()
    {
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (IsFree(x, y) && cells[x, y].IsSpecial) return new GridPos(x, y);
        return null;
    }

    // Bolum basi (ogretici kurulumu): tahtayi bastan doldurur; perdeler yerinde kalir.
    public void Reroll() => FillFresh();

    // Perdeye degen bir eslesme yapan hamle (perde ogreticisi icin); yoksa null.
    public (GridPos a, GridPos b)? FindCurtainMove() => FindMoveTouching(p => CurtainAt(p) > 0, true);

    // Eslesen hucrelerden biri (neighbors ise komsularindan biri de) hedefe uyan bir hamle (ogretici icin); yoksa null.
    public (GridPos a, GridPos b)? FindMoveTouching(Func<GridPos, bool> target, bool neighbors)
    {
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                if (!CanSwapCell(x, y) || cells[x, y].IsSpecial) continue;
                var p = new GridPos(x, y);
                foreach (var q in new[] { new GridPos(x + 1, y), new GridPos(x, y + 1) })
                {
                    if (!CanSwapCell(q.X, q.Y) || cells[q.X, q.Y].IsSpecial) continue;
                    if (q.Y == y && WallRight(p)) continue;
                    Piece pa = cells[p.X, p.Y], pb = cells[q.X, q.Y];
                    cells[p.X, p.Y] = pb; cells[q.X, q.Y] = pa;
                    bool touches = false;
                    foreach (var g in FindMatches())
                        foreach (var c in g.Cells)
                        {
                            if (target(c)) touches = true;
                            else if (neighbors && (target(new GridPos(c.X + 1, c.Y)) || target(new GridPos(c.X - 1, c.Y)) ||
                                     target(new GridPos(c.X, c.Y + 1)) || target(new GridPos(c.X, c.Y - 1)))) touches = true;
                        }
                    cells[p.X, p.Y] = pa; cells[q.X, q.Y] = pb;
                    if (touches) return (p, q);
                }
            }
        return null;
    }

    // Gecerli bir hamle (ipucu icin); yoksa null.
    public (GridPos a, GridPos b)? FindHint()
    {
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                if (!CanSwapCell(x, y)) continue;
                var p = new GridPos(x, y);
                if (CanSwapCell(x + 1, y) && !WallRight(p) && SwapMakesSomething(p, new GridPos(x + 1, y))) return (p, new GridPos(x + 1, y));
                if (CanSwapCell(x, y + 1) && SwapMakesSomething(p, new GridPos(x, y + 1))) return (p, new GridPos(x, y + 1));
            }
        return null;
    }
}
