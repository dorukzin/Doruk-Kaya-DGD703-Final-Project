using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class PuzzleProgressTests
{
    private static GridPos P(int x, int y) => new GridPos(x, y);

    private static Match3Board Board(params string[] rows)
    {
        var b = new Match3Board(8, 8, 4, null, null, 5);
        b.SetForTest(rows);
        return b;
    }

    private static PuzzleLevel Level(int moves, params PuzzleGoal[] goals)
    {
        return new PuzzleLevel
        {
            Number = 1, Moves = moves, Colors = 4,
            Goals = goals.ToList(), StarScores = new[] { 1000, 2000, 3000 }
        };
    }

    private static ResolveStep Step(int combo, params int[] colors)
    {
        var s = new ResolveStep { Combo = combo };
        int i = 0;
        foreach (var c in colors) s.Cleared.Add((P(i++, 0), new Piece(c, Special.None), ClearReason.Match));
        return s;
    }

    [Test]
    public void Curtain_BlocksSwap()
    {
        var b = Board("203", "010");
        b.SetCurtainForTest(P(1, 0), 1);
        Assert.IsFalse(b.TrySwap(P(1, 1), P(1, 0)).Valid);
    }

    [Test]
    public void Curtain_OpensAfterAdjacentMatch()
    {
        var b = Board("2032", "0101");
        b.SetCurtainForTest(P(3, 0), 1);
        var r = b.TrySwap(P(1, 1), P(1, 0));
        Assert.IsTrue(r.Valid);
        Assert.IsTrue(r.Steps[0].CurtainHits.Contains((P(3, 0), 0)));
        Assert.AreEqual(0, b.CurtainAt(P(3, 0)));
    }

    [Test]
    public void DoubleCurtain_NeedsTwoHits()
    {
        var b = Board("2032", "0101");
        b.SetCurtainForTest(P(3, 0), 2);
        b.TrySwap(P(1, 1), P(1, 0));
        Assert.AreEqual(1, b.CurtainAt(P(3, 0)));
    }

    [Test]
    public void Curtain_HitOncePerMovePerCell()
    {
        var b = Board("23012", "h0123");
        b.SetCurtainForTest(P(3, 0), 2);
        var r = b.TrySwap(P(0, 0), P(1, 0));
        Assert.IsTrue(r.Valid);
        Assert.AreEqual(1, b.CurtainAt(P(3, 0)));
        Assert.AreEqual(1, r.Steps.SelectMany(s => s.CurtainHits).Count());
        Assert.AreEqual(2, b.Get(P(3, 0)).Color, "piece under curtain stays");
    }

    [Test]
    public void Shuffle_WhenNoMoves_ProducesMoveAndNoMatches()
    {
        var b = Board("0123", "2301", "0123", "2301");
        Assert.IsFalse(b.HasPossibleMove(), "precondition: deadlocked board");
        var before = new List<int>();
        for (int x = 0; x < 4; x++) for (int y = 0; y < 4; y++) before.Add(b.Get(P(x, y)).Color);
        b.Shuffle();
        Assert.AreEqual(0, b.FindMatches().Count);
        Assert.IsTrue(b.HasPossibleMove());
        var after = new List<int>();
        for (int x = 0; x < 4; x++) for (int y = 0; y < 4; y++) after.Add(b.Get(P(x, y)).Color);
        Assert.IsFalse(after.Contains(-1));
    }

    [Test]
    public void Collect_CountsOnlyGoalColor()
    {
        var pr = new PuzzleProgress(Level(10, new PuzzleGoal { Type = GoalType.Collect, Color = 0, Amount = 5 }));
        pr.Apply(Step(1, 0, 0, 0, 1, 1));
        Assert.AreEqual(2, pr.Remaining(0));
        pr.Apply(Step(1, 0, 0, 0));
        Assert.AreEqual(0, pr.Remaining(0), "never below zero");
    }

    [Test]
    public void CurtainGoal_CountsOpenedCurtains()
    {
        var pr = new PuzzleProgress(Level(10, new PuzzleGoal { Type = GoalType.Curtain, Amount = 3 }));
        var s = new ResolveStep { Combo = 1 };
        s.CurtainHits.Add((P(0, 0), 1));
        s.CurtainHits.Add((P(1, 0), 0));
        pr.Apply(s);
        Assert.AreEqual(2, pr.Remaining(0));
    }

    [Test]
    public void Score_MultipliesByCombo()
    {
        var pr = new PuzzleProgress(Level(10));
        var s = Step(2, 1, 1, 1);
        s.Created.Add((P(0, 0), new Piece(1, Special.Amp)));
        pr.Apply(s);
        Assert.AreEqual(3 * 60 * 2 + 200, pr.Score);
    }

    [Test]
    public void LastMoveCompletingGoal_IsWin()
    {
        var pr = new PuzzleProgress(Level(1, new PuzzleGoal { Type = GoalType.Collect, Color = 2, Amount = 3 }));
        pr.UseMove();
        Assert.AreEqual(0, pr.MovesLeft);
        pr.Apply(Step(1, 2, 2, 2));
        Assert.IsTrue(pr.IsWon);
        Assert.IsFalse(pr.IsLost);
    }

    [Test]
    public void OutOfMoves_WithGoalLeft_IsLost()
    {
        var pr = new PuzzleProgress(Level(1, new PuzzleGoal { Type = GoalType.Collect, Color = 2, Amount = 3 }));
        pr.UseMove();
        Assert.IsTrue(pr.IsLost);
    }

    [Test]
    public void Stars_ByThresholds()
    {
        var pr = new PuzzleProgress(Level(10));
        pr.AddScore(2500);
        Assert.AreEqual(2, pr.Stars);
        var won = new PuzzleProgress(Level(10));
        Assert.IsTrue(won.IsWon);
        Assert.AreEqual(1, won.Stars, "a win is at least one star");
    }

    [Test]
    public void LeavingCostsLife_OnlyAfterAMoveAndBeforeTheWin()
    {
        var pr = new PuzzleProgress(Level(10, new PuzzleGoal { Type = GoalType.Collect, Color = 0, Amount = 3 }));
        Assert.IsFalse(pr.LeavingCostsLife(false), "no move yet");
        pr.UseMove();
        Assert.IsTrue(pr.LeavingCostsLife(true), "mid-level after a move");
        pr.Apply(Step(1, 0, 0, 0));
        Assert.IsFalse(pr.LeavingCostsLife(true), "goal already complete (winning move still animating)");
    }

    [Test]
    public void FinaleNotes_OnePerPoppedPiece()
    {
        var pr = new PuzzleProgress(Level(10, new PuzzleGoal { Type = GoalType.Collect, Color = 0, Amount = 3 }));
        Assert.AreEqual(0, pr.FinaleNotes);
        pr.AddFinaleClears(Step(1, 1, 2, 3));
        pr.AddFinaleClears(Step(2, 0, 0));
        Assert.AreEqual(5, pr.FinaleNotes);
    }

    [Test]
    public void AddMoves_ContinuesALostLevel()
    {
        var pr = new PuzzleProgress(Level(1, new PuzzleGoal { Type = GoalType.Collect, Color = 0, Amount = 3 }));
        pr.UseMove();
        Assert.IsTrue(pr.IsLost);
        pr.AddMoves(AdRules.ContinueMoves);
        Assert.AreEqual(5, pr.MovesLeft);
        Assert.IsFalse(pr.IsLost);
    }
}
