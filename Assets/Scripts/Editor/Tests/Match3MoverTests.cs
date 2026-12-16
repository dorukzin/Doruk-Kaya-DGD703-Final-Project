using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// Kablo (kaydirma duvari), bant (hamle sonrasi kayan dongu), teleport (hamle sonrasi yer degistiren kapilar).
public class Match3MoverTests
{
    private static GridPos P(int x, int y) => new GridPos(x, y);

    private static Match3Board Board(params string[] rows)
    {
        var b = new Match3Board(8, 8, 4, null, null, 3);
        b.SetForTest(rows);
        return b;
    }

    // y1 "2312", y0 "0100": (0,0)<->(1,0) alt satirda 1-0-0-0 yapar.
    private static Match3Board Row() => Board("2312", "0100");

    // y2 "1232", y1 "2303", y0 "0012": (2,0)<->(2,1) alt satiri 0-0-0 yapar; 3. sutun dokunulmaz.
    private static Match3Board Wide() => Board("1232", "2303", "0012");

    private static List<(GridPos from, GridPos to)> AllMoves(SwapResult r) => r.Steps.SelectMany(s => s.Moves).ToList();

    [Test]
    public void Cable_BlocksSwapAcross()
    {
        var b = Row();
        b.SetWallRight(P(0, 0), true);
        Assert.IsTrue(b.WallRight(P(0, 0)));
        Assert.IsFalse(b.TrySwap(P(0, 0), P(1, 0)).Valid);
        Assert.IsFalse(b.TrySwap(P(1, 0), P(0, 0)).Valid);
    }

    [Test]
    public void Cable_DoesNotBlockMatchAcross()
    {
        var b = Row();
        b.SetWallRight(P(1, 0), true);
        var r = b.TrySwap(P(0, 0), P(1, 0));
        Assert.IsTrue(r.Valid);
        Assert.AreEqual(3, r.Steps[0].Cleared.Count);
    }

    [Test]
    public void Cable_HintNeverCrossesWall()
    {
        var b = Row();
        b.SetWallRight(P(0, 0), true);
        var h = b.FindHint();
        if (h.HasValue)
            Assert.IsFalse((h.Value.a == P(0, 0) && h.Value.b == P(1, 0)) || (h.Value.a == P(1, 0) && h.Value.b == P(0, 0)));
    }

    [Test]
    public void Conveyor_ShiftsLoopAfterMove()
    {
        var b = Wide();
        b.AddConveyor(new List<GridPos> { P(3, 0), P(3, 1), P(3, 2) });
        var r = b.TrySwap(P(2, 0), P(2, 1));
        Assert.IsTrue(r.Valid);
        var moves = AllMoves(r);
        Assert.Contains((P(3, 0), P(3, 1)), moves);
        Assert.Contains((P(3, 2), P(3, 0)), moves);
    }

    [Test]
    public void Teleport_SwapsPiecesAfterMove()
    {
        var b = Wide();
        b.AddTeleport(P(3, 0), P(3, 2));
        var r = b.TrySwap(P(2, 0), P(2, 1));
        var moves = AllMoves(r);
        Assert.Contains((P(3, 0), P(3, 2)), moves);
        Assert.Contains((P(3, 2), P(3, 0)), moves);
    }

    [Test]
    public void Movers_NoMoveOnInvalidSwap()
    {
        var b = Wide();
        b.AddConveyor(new List<GridPos> { P(3, 0), P(3, 1), P(3, 2) });
        int before = b.Get(P(3, 0)).Color;
        var r = b.TrySwap(P(0, 2), P(0, 1));
        Assert.IsFalse(r.Valid);
        Assert.AreEqual(before, b.Get(P(3, 0)).Color);
    }

    [Test]
    public void Movers_BoardStableAfterManyMoves()
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            var b = new Match3Board(7, 7, 5, null, null, seed);
            var loop = new List<GridPos>();
            for (int x = 0; x < 7; x++) loop.Add(P(x, 3));
            b.AddConveyor(loop);
            b.AddTeleport(P(0, 0), P(6, 6));
            for (int m = 0; m < 15; m++)
            {
                var h = b.FindHint();
                if (!h.HasValue) { b.Shuffle(); continue; }
                Assert.IsTrue(b.TrySwap(h.Value.a, h.Value.b).Valid);
                Assert.AreEqual(0, b.FindMatches().Count, "seed " + seed + " move " + m);
                for (int x = 0; x < 7; x++)
                    for (int y = 0; y < 7; y++) Assert.IsFalse(b.Get(P(x, y)).IsEmpty);
            }
        }
    }
}
