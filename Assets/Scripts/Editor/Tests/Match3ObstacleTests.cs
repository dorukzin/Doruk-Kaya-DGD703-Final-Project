using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// Engeller: buz (zemin), zincir (kilit), bloklar (kutu, kasa, davul).
public class Match3ObstacleTests
{
    private static GridPos P(int x, int y) => new GridPos(x, y);

    // Ust satirdan alta: "123" y=2, "230" y=1, "001" y=0.
    // (2,0) ile (2,1) yer degistirince alt satir 0-0-0 olur.
    private static Match3Board Standard()
    {
        var b = new Match3Board(8, 8, 4, null, null, 3);
        b.SetForTest(new[] { "123", "230", "001" });
        return b;
    }

    private static SwapResult SwapStandard(Match3Board b) => b.TrySwap(P(2, 0), P(2, 1));

    private static HashSet<GridPos> ClearedSet(ResolveStep s) => new HashSet<GridPos>(s.Cleared.Select(c => c.pos));

    private static void AssertFull(Match3Board b)
    {
        for (int x = 0; x < b.Width; x++)
            for (int y = 0; y < b.Height; y++)
            {
                var p = P(x, y);
                if (b.IsPlayable(p) && b.BlockAt(p) == null) Assert.IsFalse(b.Get(p).IsEmpty, "empty at " + p);
            }
    }

    [Test]
    public void Ice_BreaksWhenPieceOnTopCleared()
    {
        var b = Standard();
        b.SetIce(P(0, 0), 1);
        var r = SwapStandard(b);
        Assert.IsTrue(r.Valid);
        Assert.AreEqual(0, b.IceAt(P(0, 0)));
        Assert.IsTrue(r.Steps[0].IceHits.Any(h => h.pos == P(0, 0) && h.left == 0));
    }

    [Test]
    public void DoubleIce_LosesOneLayerPerMove()
    {
        var b = Standard();
        b.SetIce(P(0, 0), 2);
        SwapStandard(b);
        Assert.AreEqual(1, b.IceAt(P(0, 0)));
    }

    [Test]
    public void Chain_PieceCannotSwap()
    {
        var b = Standard();
        b.SetChain(P(2, 1), true);
        Assert.IsFalse(SwapStandard(b).Valid);
    }

    [Test]
    public void Chain_MatchBreaksChainButPieceStays()
    {
        var b = Standard();
        b.SetChain(P(0, 0), true);
        var r = SwapStandard(b);
        Assert.IsTrue(r.Valid);
        Assert.IsFalse(b.ChainAt(P(0, 0)));
        Assert.IsTrue(r.Steps[0].ChainBreaks.Contains(P(0, 0)));
        Assert.IsFalse(ClearedSet(r.Steps[0]).Contains(P(0, 0)));
    }

    [Test]
    public void Chain_PieceAboveFallsPastChainedCell()
    {
        var b = Standard();
        b.SetChain(P(0, 1), true); // renk 2, kilitli
        var r = SwapStandard(b);
        Assert.IsTrue(r.Valid);
        Assert.IsTrue(b.ChainAt(P(0, 1)));
        Assert.AreEqual(2, b.Get(P(0, 1)).Color);
        Assert.IsTrue(r.Steps[0].Falls.Contains((P(0, 2), P(0, 0))));
    }

    [Test]
    public void Box_AdjacentMatchHitsOnce_TwoLayerBoxSurvives()
    {
        var b = Standard();
        Block box = b.AddBlock(BlockType.Box, 2, P(1, 1));
        var r = SwapStandard(b);
        Assert.IsTrue(r.Valid);
        Assert.AreEqual(1, box.Hp);
        Assert.AreSame(box, b.BlockAt(P(1, 1)));
        Assert.IsTrue(b.Get(P(1, 1)).IsEmpty);
    }

    [Test]
    public void Crate_TwoCellsHitSameMove_LosesOneHp()
    {
        var b = Standard();
        Block crate = b.AddBlock(BlockType.Crate, 3, P(0, 1), P(1, 1), P(0, 2), P(1, 2));
        SwapStandard(b);
        Assert.AreEqual(2, crate.Hp);
    }

    [Test]
    public void Crate_Destroyed_CellsRefill()
    {
        var b = Standard();
        b.AddBlock(BlockType.Crate, 1, P(0, 1), P(1, 1), P(0, 2), P(1, 2));
        var r = SwapStandard(b);
        Assert.AreEqual(0, b.Blocks.Count);
        Assert.AreEqual(1, r.Steps[0].BlockGone.Count);
        Assert.IsNull(b.BlockAt(P(0, 2)));
        AssertFull(b);
    }

    [Test]
    public void Speaker_PassesThroughBox_ClearsCellsBeyond()
    {
        var b = new Match3Board(8, 8, 4, null, null, 3);
        b.SetForTest(new[] { "123", "h01" });
        b.AddBlock(BlockType.Box, 2, P(1, 0));
        var r = b.TryActivate(P(0, 0));
        Assert.IsTrue(r.Valid);
        Assert.IsTrue(ClearedSet(r.Steps[0]).Contains(P(2, 0)));
        Assert.AreEqual(1, r.Steps[0].BlockHits.Count);
    }

    [Test]
    public void Drum_ExplodesAtZero_Clears3x3()
    {
        var b = Standard();
        b.AddBlock(BlockType.Drum, 1, P(1, 1));
        var r = SwapStandard(b);
        var cleared = ClearedSet(r.Steps[0]);
        Assert.IsTrue(cleared.Contains(P(0, 2)));
        Assert.IsTrue(cleared.Contains(P(2, 2)));
        Assert.AreEqual(0, b.Blocks.Count);
    }

    [Test]
    public void Progress_CountsIceChainBoxGoals()
    {
        var level = new PuzzleLevel { Moves = 10 };
        level.Goals.Add(new PuzzleGoal { Type = GoalType.Ice, Amount = 1 });
        level.Goals.Add(new PuzzleGoal { Type = GoalType.Chain, Amount = 1 });
        level.Goals.Add(new PuzzleGoal { Type = GoalType.Box, Amount = 2 });
        var progress = new PuzzleProgress(level);
        var step = new ResolveStep();
        step.IceHits.Add((P(0, 0), 1));
        step.IceHits.Add((P(1, 0), 0));
        step.ChainBreaks.Add(P(2, 2));
        step.BlockGone.Add(new Block { Type = BlockType.Box });
        step.BlockGone.Add(new Block { Type = BlockType.Crate });
        step.BlockGone.Add(new Block { Type = BlockType.Drum });
        progress.Apply(step);
        Assert.IsTrue(progress.IsWon);
    }

    [Test]
    public void FindMoveTouching_FindsMoveHittingIce()
    {
        var b = Standard();
        b.SetIce(P(1, 0), 1);
        var m = b.FindMoveTouching(p => b.IceAt(p) > 0, false);
        Assert.IsTrue(m.HasValue);
        var r = b.TrySwap(m.Value.a, m.Value.b);
        Assert.IsTrue(r.Steps.SelectMany(s => s.IceHits).Any(h => h.pos == P(1, 0)));
    }

    [Test]
    public void FindMoveTouching_NeighborsFindBox()
    {
        var b = Standard();
        b.AddBlock(BlockType.Box, 1, P(1, 1));
        var m = b.FindMoveTouching(p => b.BlockAt(p) != null, true);
        Assert.IsTrue(m.HasValue);
        Assert.AreEqual(1, b.TrySwap(m.Value.a, m.Value.b).Steps[0].BlockGone.Count);
    }

    [Test]
    public void FindCurtainMove_StillWorks()
    {
        var b = Standard();
        b.SetCurtainForTest(P(1, 1), 1);
        Assert.IsTrue(b.FindCurtainMove().HasValue);
    }
}
