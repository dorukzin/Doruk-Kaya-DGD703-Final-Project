using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// Acgozlu bot: her hamlede en cok isi goren kaydirmayi secer, guclendirme varsa ona dokunur.
// Gercek oyuncudan zayiftir; kazanma oranlari zorluk ayari icin olcu olarak kullanilir.
public static class PuzzleBot
{
    private static readonly GridPos[] Dirs = { new GridPos(1, 0), new GridPos(0, 1) };

    public static bool Play(PuzzleLevel level, int seed)
    {
        var board = level.CreateBoard(seed);
        var progress = new PuzzleProgress(level);
        UpdateGoalColors(level, progress, board);
        int guard = 0;
        while (!progress.IsWon && !progress.IsLost && guard++ < 200)
        {
            if (!board.HasPossibleMove())
            {
                board.Shuffle();
                if (!board.HasPossibleMove()) return false;
                continue;
            }
            SwapResult r = null;
            GridPos? special = board.FindSpecialCell();
            if (special.HasValue)
            {
                r = board.TryActivate(special.Value);
                if (!r.Valid) r = null;
            }
            if (r == null)
            {
                foreach (var m in RankedMoves(level, progress, board))
                {
                    r = board.TrySwap(m.a, m.b);
                    if (r.Valid) break;
                    r = null;
                }
            }
            if (r == null) return false;
            progress.UseMove();
            foreach (var step in r.Steps)
            {
                progress.Apply(step);
                UpdateGoalColors(level, progress, board);
            }
        }
        return progress.IsWon;
    }

    private static void UpdateGoalColors(PuzzleLevel level, PuzzleProgress progress, Match3Board board)
    {
        var colors = new List<int>();
        for (int i = 0; i < level.Goals.Count; i++)
            if (level.Goals[i].Type == GoalType.Collect && progress.Remaining(i) > 0) colors.Add(level.Goals[i].Color);
        board.GoalColors = colors.ToArray();
    }

    private static bool Movable(Match3Board b, GridPos p) =>
        b.IsPlayable(p) && !b.Get(p).IsEmpty && b.CurtainAt(p) == 0 && b.BlockAt(p) == null && !b.ChainAt(p);

    private static bool Obstacle(Match3Board b, GridPos p) =>
        b.IsPlayable(p) && (b.CurtainAt(p) > 0 || b.BlockAt(p) != null || b.ChainAt(p) || b.IceAt(p) > 0);

    private static List<(GridPos a, GridPos b)> RankedMoves(PuzzleLevel level, PuzzleProgress progress, Match3Board b)
    {
        var goalColors = new HashSet<int>(b.GoalColors ?? new int[0]);
        var scored = new List<((GridPos, GridPos) m, int score)>();
        for (int x = 0; x < b.Width; x++)
            for (int y = 0; y < b.Height; y++)
                foreach (var d in Dirs)
                {
                    var p = new GridPos(x, y);
                    var q = new GridPos(x + d.X, y + d.Y);
                    if (!Movable(b, p) || !Movable(b, q)) continue;
                    if (d.X == 1 && b.WallRight(p)) continue;
                    Piece pp = b.Get(p), pq = b.Get(q);
                    b.SetPiece(p, pq);
                    b.SetPiece(q, pp);
                    int score = 0;
                    foreach (var g in b.FindMatches())
                    {
                        score += g.Cells.Count;
                        if (goalColors.Contains(g.Color)) score += 3 * g.Cells.Count;
                        if (g.Creates != Special.None) score += 10;
                        foreach (var c in g.Cells)
                        {
                            if (Obstacle(b, c)) score += 4;
                            foreach (var n in new[] { new GridPos(c.X + 1, c.Y), new GridPos(c.X - 1, c.Y), new GridPos(c.X, c.Y + 1), new GridPos(c.X, c.Y - 1) })
                                if (b.BlockAt(n) != null || b.CurtainAt(n) > 0) score += 4;
                        }
                    }
                    b.SetPiece(p, pp);
                    b.SetPiece(q, pq);
                    if (score > 0) scored.Add(((p, q), score));
                }
        return scored.OrderByDescending(s => s.score).Select(s => s.m).ToList();
    }
}

public class PuzzleBotTests
{
    private const int Seeds = 3;

    [Test]
    public void Bot_WinsPlainEasyLevel()
    {
        var l = PuzzleLevel.Parse("level 1\nmoves 30\ncolors 4\ngoal collect red 10\nstars 1 2 3\nboard\n" +
                                  "......\n......\n......\n......\n......\n......\n", out List<string> errors)[0];
        Assert.IsEmpty(errors);
        Assert.IsTrue(PuzzleBot.Play(l, 1) || PuzzleBot.Play(l, 2));
    }

    // 50'lik gruplarda kolay bolumlerin ortalama kazanma orani en az %60, zor bolumlerinki %15-%60.
    [Test]
    public void WinRates_ByBand()
    {
        var numbers = Enumerable.Range(51, 600).ToList();
        var rng = new Random(12345);
        for (int i = 0; i < 200; i++) numbers.Add(rng.Next(651, PuzzleGenerator.MaxLevel + 1));
        var easy = new Dictionary<int, (int win, int all)>();
        var hard = new Dictionary<int, (int win, int all)>();
        foreach (int n in numbers)
        {
            var l = PuzzleGenerator.Generate(n);
            int band = n <= 650 ? (n - 1) / 50 : 99;
            if (!string.IsNullOrEmpty(l.Intro)) continue;
            var table = l.IsHard ? hard : easy;
            table.TryGetValue(band, out var t);
            int seeds = l.IsHard ? Seeds * 2 : Seeds;
            for (int s = 1; s <= seeds; s++)
            {
                t.all++;
                if (PuzzleBot.Play(l, n * 31 + s)) t.win++;
            }
            table[band] = t;
        }
        var report = new List<string>();
        bool ok = true;
        foreach (int band in easy.Keys.OrderBy(k => k))
        {
            double e = (double)easy[band].win / easy[band].all;
            double h = hard.ContainsKey(band) ? (double)hard[band].win / hard[band].all : 0.3;
            string label = band == 99 ? "651+" : (band * 50 + 1) + "-" + (band * 50 + 50);
            report.Add(label + ": easy " + e.ToString("P0") + "  hard " + h.ToString("P0"));
            if (e < 0.60 || h < 0.15 || h > 0.60) { ok = false; report[report.Count - 1] += "  <-- out of range"; }
        }
        Console.WriteLine(string.Join("\n", report));
        Assert.IsTrue(ok, string.Join("\n", report));
    }

    // Testere disi: 10'luk grupta zor bolumden sonraki bolum dinlenme, sonra adim adim zorlasir, 10. tepe.
    [Test]
    public void WinRates_Sawtooth()
    {
        var byPos = new Dictionary<int, (int win, int all)>();
        for (int n = 51; n <= 1050; n++)
        {
            var l = PuzzleGenerator.Generate(n);
            if (!string.IsNullOrEmpty(l.Intro)) continue;
            int pos = n % 10;
            if (pos != 1 && pos != 5 && pos != 9 && pos != 0) continue;
            byPos.TryGetValue(pos, out var t);
            for (int s = 1; s <= Seeds; s++) { t.all++; if (PuzzleBot.Play(l, n * 31 + s)) t.win++; }
            byPos[pos] = t;
        }
        double R(int p) => (double)byPos[p].win / byPos[p].all;
        string report = "rest(1) " + R(1).ToString("P0") + "  mid(5) " + R(5).ToString("P0") +
                        "  pre(9) " + R(9).ToString("P0") + "  peak(10) " + R(0).ToString("P0");
        Console.WriteLine(report);
        Assert.Greater(R(1), R(5) + 0.04, report);
        Assert.Greater(R(5), R(9) + 0.04, report);
        Assert.Greater(R(9), R(0) + 0.10, report);
    }
}
