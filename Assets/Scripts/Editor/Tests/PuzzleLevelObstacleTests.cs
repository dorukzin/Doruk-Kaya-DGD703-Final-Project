using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// Bolum metninde engeller, ek katman, kablo/bant/teleport, yerlestirme ve kilit acma.
public class PuzzleLevelObstacleTests
{
    private static GridPos P(int x, int y) => new GridPos(x, y);

    private const string Head =
        "level 1\n" +
        "moves 20\n" +
        "colors 4\n" +
        "stars 100 200 300\n";

    // Satirlar ustten alta (y=4 ... y=0).
    private const string Obstacles = Head +
        "goal ice 2\n" +
        "goal chain 1\n" +
        "goal box 3\n" +
        "board\n" +
        "XX...\n" +
        "XX.R.\n" +
        "I.Z..\n" +
        "J.B.K\n" +
        ".....\n";

    private static PuzzleLevel One(string text)
    {
        var levels = PuzzleLevel.Parse(text, out List<string> errors);
        Assert.AreEqual(0, errors.Count, string.Join("; ", errors));
        return levels[0];
    }

    private static List<string> Errors(string text)
    {
        PuzzleLevel.Parse(text, out List<string> errors);
        return errors;
    }

    [Test]
    public void Parse_IceChainBoxCrateDrum()
    {
        var l = One(Obstacles);
        Assert.AreEqual(1, l.Ice[0, 2]);
        Assert.AreEqual(2, l.Ice[0, 1]);
        Assert.IsTrue(l.Chain[2, 2]);
        Assert.AreEqual(4, l.BlockDefs.Count);
        var crate = l.BlockDefs.Single(b => b.type == BlockType.Crate);
        Assert.AreEqual(3, crate.hp);
        CollectionAssert.AreEquivalent(new[] { P(0, 4), P(1, 4), P(0, 3), P(1, 3) }, crate.cells);
        Assert.AreEqual(4, l.BlockDefs.Single(b => b.type == BlockType.Drum).hp);
        CollectionAssert.AreEquivalent(new[] { 1, 2 }, l.BlockDefs.Where(b => b.type == BlockType.Box).Select(b => b.hp));
    }

    [Test]
    public void Parse_OverlayIceAndChainSameCell()
    {
        var l = One(Head + "goal collect red 5\nboard\n....\n....\n....\nI...\noverlay\n....\n....\n....\nZ...\n");
        Assert.AreEqual(1, l.Ice[0, 0]);
        Assert.IsTrue(l.Chain[0, 0]);
    }

    [Test]
    public void Parse_CrateMustBe2x2_Error()
    {
        var e = Errors(Head + "goal collect red 5\nboard\nX...\n....\n....\n....\n");
        Assert.IsTrue(e.Any(x => x.Contains("crate")), string.Join("; ", e));
    }

    [Test]
    public void Parse_GoalIceTooLarge_Error()
    {
        var e = Errors(Head + "goal ice 5\nboard\nI...\nI...\n....\n....\n");
        Assert.IsTrue(e.Any(x => x.Contains("ice goal")), string.Join("; ", e));
    }

    [Test]
    public void Parse_WallConveyorTeleportPlaceUnlock()
    {
        var l = One(Head + "goal collect red 5\n" +
            "wall 1 0\n" +
            "conveyor 0 3 1 3 2 3 3 3\n" +
            "teleport 0 0 3 0\n" +
            "place firework 2 1\n" +
            "unlock firework\n" +
            "unlock smoke\n" +
            "board\n....\n....\n....\n....\n");
        CollectionAssert.AreEqual(new[] { P(1, 0) }, l.Walls);
        Assert.AreEqual(4, l.ConveyorDefs[0].Count);
        Assert.AreEqual((P(0, 0), P(3, 0)), l.TeleportDefs[0]);
        Assert.AreEqual((Special.Firework, P(2, 1)), l.Places[0]);
        Assert.AreEqual(SpecialUnlock.Firework | SpecialUnlock.Smoke, l.Unlocks);
    }

    [Test]
    public void Parse_PlaceOnBlock_Error()
    {
        var e = Errors(Head + "goal collect red 5\nplace smoke 0 0\nboard\n....\n....\n....\nB...\n");
        Assert.IsTrue(e.Any(x => x.Contains("place")), string.Join("; ", e));
    }

    [Test]
    public void CreateBoard_AppliesLayers()
    {
        var l = One(Head + "goal box 1\nwall 1 0\nteleport 0 0 3 0\nplace smoke 3 2\nunlock smoke\n" +
            "board\nXX..\nXX..\nI.Z.\n..B.\n");
        var b = l.CreateBoard(7);
        Assert.AreEqual(1, b.IceAt(P(0, 1)));
        Assert.IsTrue(b.ChainAt(P(2, 1)));
        Assert.AreEqual(2, b.Blocks.Count);
        Assert.IsTrue(b.WallRight(P(1, 0)));
        Assert.AreEqual(1, b.Teleports.Count);
        Assert.AreEqual(Special.Smoke, b.Get(P(3, 2)).Special);
        Assert.AreEqual(SpecialUnlock.Smoke, b.Unlocks);
        Assert.IsTrue(b.IsPlayable(P(0, 3)) && b.BlockAt(P(0, 3)) != null);
    }

    [Test]
    public void CreateBoard_ChainedCellKeepsChain()
    {
        var l = One(Head + "goal chain 1\nboard\n....\n....\n..Z.\n....\n");
        var b = l.CreateBoard(7);
        Assert.IsTrue(b.ChainAt(P(2, 1)));
        Assert.IsFalse(b.Get(P(2, 1)).IsEmpty);
    }
}
