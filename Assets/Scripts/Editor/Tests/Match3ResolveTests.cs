using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class Match3ResolveTests
{
    private static Match3Board Board(params string[] rows)
    {
        var b = new Match3Board(8, 8, 4, null, null, 3);
        b.SetForTest(rows);
        return b;
    }

    private static GridPos P(int x, int y) => new GridPos(x, y);

    private static HashSet<GridPos> ClearedSet(ResolveStep s) => new HashSet<GridPos>(s.Cleared.Select(c => c.pos));

    private static void AssertFull(Match3Board b)
    {
        for (int x = 0; x < b.Width; x++)
            for (int y = 0; y < b.Height; y++)
                if (b.IsPlayable(P(x, y))) Assert.IsFalse(b.Get(P(x, y)).IsEmpty, "empty at " + P(x, y));
    }

    [Test]
    public void Swap_NotAdjacent_Invalid()
    {
        var b = Board("012", "120", "201");
        Assert.IsFalse(b.TrySwap(P(0, 0), P(2, 0)).Valid);
    }

    [Test]
    public void Swap_NoMatch_InvalidAndBoardUnchanged()
    {
        var b = Board("012", "120", "201");
        var r = b.TrySwap(P(0, 0), P(1, 0));
        Assert.IsFalse(r.Valid);
        Assert.AreEqual(2, b.Get(P(0, 0)).Color);
        Assert.AreEqual(0, b.Get(P(1, 0)).Color);
    }

    [Test]
    public void Swap_MakesThree_ClearsThreeAndRefills()
    {
        var b = Board("203", "010");
        var r = b.TrySwap(P(1, 1), P(1, 0));
        Assert.IsTrue(r.Valid);
        Assert.AreEqual(3, r.Steps[0].Cleared.Count);
        Assert.AreEqual(1, r.Steps[0].Combo);
        AssertFull(b);
        Assert.AreEqual(0, b.FindMatches().Count);
    }

    [Test]
    public void Swap_MakesFour_CreatesSpeakerAtSwappedCell()
    {
        var b = Board("1202", "0010");
        var r = b.TrySwap(P(2, 1), P(2, 0));
        Assert.IsTrue(r.Valid);
        Assert.AreEqual(1, r.Steps[0].Created.Count);
        Assert.AreEqual(P(2, 0), r.Steps[0].Created[0].pos);
        Assert.AreEqual(Special.SpeakerColumn, r.Steps[0].Created[0].piece.Special);
        Assert.AreEqual(-1, r.Steps[0].Created[0].piece.Color, "guclendirmeler renksiz");
    }

    [Test]
    public void Speaker_ClearsWholeRow()
    {
        var b = Board("23012", "h0123");
        var r = b.TrySwap(P(0, 0), P(1, 0)); // hoparlor herhangi bir komsuyla yer degistirince patlar
        Assert.IsTrue(r.Valid);
        var set = ClearedSet(r.Steps[0]);
        for (int x = 0; x < 5; x++) Assert.IsTrue(set.Contains(P(x, 0)), "row cell " + x);
        Assert.IsFalse(set.Any(p => p.Y == 1));
        Assert.IsTrue(r.Steps[0].Cleared.Any(c => c.pos == P(4, 0) && c.reason == ClearReason.Speaker));
    }

    [Test]
    public void Amp_ClearsThreeByThree()
    {
        var b = Board("12312", "23123", "31a02", "12310", "23123");
        var r = b.TryActivate(P(2, 2)); // dokununca patlar
        Assert.IsTrue(r.Valid);
        var set = ClearedSet(r.Steps[0]);
        for (int x = 1; x <= 3; x++)
            for (int y = 1; y <= 3; y++)
                Assert.IsTrue(set.Contains(P(x, y)), "3x3 cell " + P(x, y));
        Assert.AreEqual(9, set.Count);
    }

    [Test]
    public void Tap_PlainPiece_IsNotAMove()
    {
        var b = Board("012", "120");
        Assert.IsFalse(b.TryActivate(P(0, 0)).Valid);
    }

    [Test]
    public void Tap_Pick_ClearsGoalColor()
    {
        var b = Board("101", "p12", "213");
        b.GoalColors = new[] { 1 };
        var r = b.TryActivate(P(0, 1));
        Assert.IsTrue(r.Valid);
        Assert.IsTrue(r.Steps[0].Cleared.Where(c => c.piece.Special == Special.None).All(c => c.piece.Color == 1));
        Assert.AreEqual(5, ClearedSet(r.Steps[0]).Count);
    }

    [Test]
    public void Tap_Pick_PrefersGoalColorOverMostCommon()
    {
        var b = Board("101", "p12", "213");
        b.GoalColors = new[] { 3 };
        var r = b.TryActivate(P(0, 1));
        Assert.IsTrue(r.Steps[0].Cleared.Where(c => c.piece.Special == Special.None).All(c => c.piece.Color == 3));
    }

    [Test]
    public void Tap_Pick_NoGoal_ClearsSomeColorOnBoard()
    {
        var b = Board("101", "p12", "213");
        var r = b.TryActivate(P(0, 1));
        var colors = r.Steps[0].Cleared.Where(c => c.piece.Special == Special.None).Select(c => c.piece.Color).Distinct().ToList();
        Assert.AreEqual(1, colors.Count);
    }

    [Test]
    public void Square_OfFour_MatchesAndCreatesAmp()
    {
        var b = Board("0123", "4401", "4423");
        var m = b.FindMatches();
        Assert.AreEqual(1, m.Count);
        Assert.AreEqual(4, m[0].Cells.Count);
        Assert.AreEqual(Special.Amp, m[0].Creates);
    }

    [Test]
    public void Board_WithOnlySpecialMoves_StillHasMove()
    {
        var b = Board("0123", "2301", "01a3", "2301");
        Assert.IsTrue(b.HasPossibleMove());
    }

    [Test]
    public void Pick_WithColor_ClearsAllOfThatColor()
    {
        var b = Board("102", "p13", "210");
        var r = b.TrySwap(P(0, 1), P(1, 1));
        Assert.IsTrue(r.Valid);
        var set = ClearedSet(r.Steps[0]);
        Assert.AreEqual(4, set.Count);
        Assert.IsTrue(set.Contains(P(0, 2)) && set.Contains(P(1, 1)) && set.Contains(P(1, 0)));
        Assert.IsTrue(r.Steps[0].Cleared.Where(c => c.piece.Special == Special.None).All(c => c.piece.Color == 1));
    }

    [Test]
    public void Combo_SpeakerSpeaker_ClearsCross()
    {
        var b = Board("12312", "23123", "3hv12", "12312", "23123");
        var r = b.TrySwap(P(1, 2), P(2, 2));
        Assert.IsTrue(r.Valid);
        var set = ClearedSet(r.Steps[0]);
        Assert.AreEqual(9, set.Count);
        for (int i = 0; i < 5; i++) { Assert.IsTrue(set.Contains(P(i, 2))); Assert.IsTrue(set.Contains(P(2, i))); }
    }

    [Test]
    public void Combo_PickPick_ClearsBoard()
    {
        var b = Board("pp", "12");
        var r = b.TrySwap(P(0, 1), P(1, 1));
        Assert.IsTrue(r.Valid);
        Assert.AreEqual(4, ClearedSet(r.Steps[0]).Count);
        AssertFull(b);
    }

    [Test]
    public void Gravity_SkipsHoles()
    {
        var b = Board("231", "#02", "010");
        var r = b.TrySwap(P(1, 1), P(1, 0));
        Assert.IsTrue(r.Valid);
        Assert.IsFalse(b.IsPlayable(P(0, 1)));
        Assert.IsTrue(b.Get(P(0, 1)).IsEmpty);
        Assert.IsTrue(r.Steps[0].Falls.Contains((P(0, 2), P(0, 0))));
        foreach (var s in r.Steps)
        {
            Assert.IsFalse(s.Falls.Any(f => f.to == P(0, 1)));
            Assert.IsFalse(s.Spawned.Any(f => f.pos == P(0, 1)));
        }
        AssertFull(b);
    }

    [Test]
    public void Cascade_TriggersSpecialInsideSpecialAreaOnce()
    {
        var b = Board("12312", "2h123", "31a02", "12310", "23123");
        var r = b.TryActivate(P(2, 2));
        Assert.IsTrue(r.Valid);
        Assert.Less(r.Steps.Count, 50);
        var s = r.Steps[0];
        Assert.AreEqual(s.Cleared.Count, ClearedSet(s).Count, "a cell was cleared twice");
        Assert.AreEqual(1, r.Steps.SelectMany(x => x.Cleared).Count(c => c.piece.Special == Special.SpeakerRow));
        Assert.IsTrue(ClearedSet(s).Contains(P(0, 3)) && ClearedSet(s).Contains(P(4, 3)));
        AssertFull(b);
    }

    [Test]
    public void Cascade_ComboCounterIncrements()
    {
        var b = Board("213", "131", "302", "023", "011");
        var r = b.TrySwap(P(1, 2), P(0, 2));
        Assert.IsTrue(r.Valid);
        Assert.GreaterOrEqual(r.Steps.Count, 2);
        Assert.AreEqual(2, r.Steps[1].Combo);
        Assert.IsTrue(ClearedSet(r.Steps[1]).Contains(P(0, 0)));
    }

    [Test]
    public void FindHint_ReturnsValidSwap()
    {
        var b = Board("203", "010");
        var hint = b.FindHint();
        Assert.IsTrue(hint.HasValue);
        Assert.IsTrue(b.TrySwap(hint.Value.a, hint.Value.b).Valid);
        var dead = Board("0123", "2301", "0123", "2301");
        Assert.IsFalse(dead.FindHint().HasValue);
    }
}
