using System.Linq;
using NUnit.Framework;

// Super Pena, Havai fisek, Duman: olusum kurallari ve etkileri.
public class Match3NewSpecialTests
{
    private static GridPos P(int x, int y) => new GridPos(x, y);

    private static Match3Board Board(SpecialUnlock unlocks, params string[] rows)
    {
        var b = new Match3Board(8, 8, 4, null, null, 3);
        b.SetForTest(rows);
        b.Unlocks = unlocks;
        return b;
    }

    // (2,0)<->(2,1): y1 bes 0 olur, 2. sutunda y1-y3 de 0 (5+3 kesisim).
    private static readonly string[] Cross = { "12031", "23012", "00100", "31023" };

    private static Special Made(SwapResult r) => r.Steps[0].Created.Count > 0 ? r.Steps[0].Created[0].piece.Special : Special.None;

    [Test]
    public void Line5Cross_MakesSuperPick_WhenUnlocked()
    {
        var b = Board(SpecialUnlock.SuperPick, Cross);
        Assert.AreEqual(Special.SuperPick, Made(b.TrySwap(P(2, 0), P(2, 1))));
    }

    [Test]
    public void Line5Cross_MakesPick_WhenLocked()
    {
        var b = Board(SpecialUnlock.None, Cross);
        Assert.AreEqual(Special.Pick, Made(b.TrySwap(P(2, 0), P(2, 1))));
    }

    [Test]
    public void Square_MakesFirework_WhenUnlocked()
    {
        var b = Board(SpecialUnlock.Firework, "010", "002");
        Assert.AreEqual(Special.Firework, Made(b.TrySwap(P(1, 1), P(2, 1))));
    }

    [Test]
    public void Square_MakesAmp_WhenLocked()
    {
        var b = Board(SpecialUnlock.None, "010", "002");
        Assert.AreEqual(Special.Amp, Made(b.TrySwap(P(1, 1), P(2, 1))));
    }

    [Test]
    public void TShape_MakesSmoke_WhenUnlocked()
    {
        var b = Board(SpecialUnlock.Smoke, "302", "010", "203", "102");
        Assert.AreEqual(Special.Smoke, Made(b.TrySwap(P(1, 3), P(1, 2))));
    }

    [Test]
    public void LShape_MakesAmp_EvenWhenSmokeUnlocked()
    {
        var b = Board(SpecialUnlock.Smoke, "032", "100", "023", "012");
        Assert.AreEqual(Special.Amp, Made(b.TrySwap(P(0, 3), P(0, 2))));
    }

    private static readonly string[] Five = { "01201", "12012", "20x20", "01201", "02012" };

    private static string[] With(char c) => Five.Select(r => r.Replace('x', c)).ToArray();

    [Test]
    public void SuperPick_Tap_ClearsGoalColorAndMostCommonOther()
    {
        var b = Board(SpecialUnlock.SuperPick, With('s'));
        b.GoalColors = new[] { 1 };
        var r = b.TryActivate(P(2, 2));
        var cleared = r.Steps[0].Cleared;
        Assert.AreEqual(7, cleared.Count(c => c.piece.Color == 1));
        Assert.AreEqual(9, cleared.Count(c => c.piece.Color == 0));
        Assert.AreEqual(0, cleared.Count(c => c.piece.Color == 2));
    }

    [Test]
    public void Firework_TargetsBlockFirst()
    {
        var b = Board(SpecialUnlock.Firework, "123", "f01");
        b.AddBlock(BlockType.Box, 1, P(2, 1));
        var r = b.TryActivate(P(0, 0));
        Assert.AreEqual(P(2, 1), r.Steps[0].Flights[0].to);
        Assert.AreEqual(0, b.Blocks.Count);
    }

    [Test]
    public void Smoke_ChangesWhole5x5_InnerObstaclesTakeOneHit()
    {
        var b = Board(SpecialUnlock.Smoke, With('m'));
        Block inner = b.AddBlock(BlockType.Box, 2, P(1, 1));
        Block outer = b.AddBlock(BlockType.Box, 2, P(4, 0));
        var r = b.TryActivate(P(2, 2));
        var changed = r.Steps[0].Changed.Select(c => c.pos).ToList();
        Assert.AreEqual(1, inner.Hp);
        Assert.AreEqual(2, outer.Hp);
        Assert.Contains(P(0, 0), changed);
        Assert.Contains(P(0, 2), changed);
        Assert.Contains(P(4, 4), changed);
        Assert.IsFalse(changed.Contains(P(1, 1)));
        Assert.AreEqual(1, r.Steps[0].Cleared.Count); // sadece sisin kendisi gider
        Assert.AreEqual(0, b.FindMatches().Count);   // sis bedava eslesme birakmaz
    }

    [Test]
    public void TShape_MakesAmp_WhenSmokeAlreadyOnBoard()
    {
        var b = Board(SpecialUnlock.Smoke, "302", "010", "203", "102");
        b.SetPiece(P(2, 0), new Piece(-1, Special.Smoke));
        Assert.AreEqual(Special.Amp, Made(b.TrySwap(P(1, 3), P(1, 2))));
    }
}
