using System.Collections.Generic;
using NUnit.Framework;

public class PuzzleLevelTests
{
    private const string Sample =
        "# yorum\n" +
        "level 1\n" +
        "title FIRST CHORDS\n" +
        "moves 22\n" +
        "colors 4\n" +
        "goal collect red 15\n" +
        "goal curtain 3\n" +
        "stars 1500 3000 4500\n" +
        "reward 20\n" +
        "intro curtain\n" +
        "board\n" +
        "........\n" +
        "..CC....\n" +
        "...#....\n" +
        "....D...\n" +
        "........\n" +
        "........\n" +
        "\n" +
        "level 2\n" +
        "title SECOND\n" +
        "moves 20\n" +
        "colors 5\n" +
        "goal collect blue 10\n" +
        "stars 100 200 300\n" +
        "board\n" +
        "........\n........\n........\n........\n........\n........\n";

    [Test]
    public void Parse_ReadsAllFields()
    {
        var levels = PuzzleLevel.Parse(Sample, out List<string> errors);
        Assert.AreEqual(0, errors.Count, string.Join("; ", errors));
        Assert.AreEqual(2, levels.Count);
        var l = levels[0];
        Assert.AreEqual(1, l.Number);
        Assert.AreEqual("FIRST CHORDS", l.Title);
        Assert.AreEqual(22, l.Moves);
        Assert.AreEqual(4, l.Colors);
        Assert.AreEqual(2, l.Goals.Count);
        Assert.AreEqual(GoalType.Collect, l.Goals[0].Type);
        Assert.AreEqual(0, l.Goals[0].Color);
        Assert.AreEqual(15, l.Goals[0].Amount);
        Assert.AreEqual(GoalType.Curtain, l.Goals[1].Type);
        Assert.AreEqual(3, l.Goals[1].Amount);
        CollectionAssert.AreEqual(new[] { 1500, 3000, 4500 }, l.StarScores);
        Assert.AreEqual(20, l.Reward);
        Assert.AreEqual("curtain", l.Intro);
        Assert.AreEqual(8, l.Width);
        Assert.AreEqual(6, l.Height);
        // satir 2 (ustten), y = 6-1-1 = 4: "..CC...." -> (2,4),(3,4) perdeli
        Assert.AreEqual(1, l.Curtains[2, 4]);
        Assert.AreEqual(1, l.Curtains[3, 4]);
        Assert.IsFalse(l.Playable[3, 3]);
        Assert.AreEqual(2, l.Curtains[4, 2]);
        Assert.AreEqual(3, l.CurtainCount);
        Assert.AreEqual(1, levels[1].Goals[0].Color);
        Assert.AreEqual(5, levels[1].Colors);
    }

    [Test]
    public void Parse_BadLine_ReportsErrorWithLevelNumber()
    {
        PuzzleLevel.Parse("level 7\nmoves abc\ncolors 4\ngoal collect red 5\nstars 1 2 3\nboard\n" +
                          "........\n........\n........\n........\n........\n........\n", out List<string> errors);
        Assert.IsTrue(errors.Count > 0);
        StringAssert.Contains("level 7", errors[0]);
    }

    [Test]
    public void Parse_RowsMustHaveSameWidth()
    {
        PuzzleLevel.Parse("level 3\nmoves 20\ncolors 4\ngoal collect red 5\nstars 1 2 3\nboard\n" +
                          ".......\n......\n.......\n.......\n.......\n.......\n", out List<string> errors);
        Assert.IsTrue(errors.Exists(e => e.Contains("level 3") && e.Contains("width")), string.Join("; ", errors));
    }

    [Test]
    public void Parse_SmallBoard_FiveWideFourTall()
    {
        var l = PuzzleLevel.Parse("level 9\nmoves 20\ncolors 4\ngoal collect red 5\nstars 1 2 3\nboard\n" +
                                  ".....\n.....\n.....\n.....\n", out List<string> errors)[0];
        Assert.IsEmpty(errors, string.Join("; ", errors));
        Assert.AreEqual(5, l.Width);
        Assert.AreEqual(4, l.Height);
        Assert.AreEqual(5, l.CreateBoard(1).Width);
    }

    [Test]
    public void Parse_TooNarrowBoard_IsError()
    {
        PuzzleLevel.Parse("level 5\nmoves 20\ncolors 4\ngoal collect red 5\nstars 1 2 3\nboard\n" +
                          "...\n...\n...\n...\n", out List<string> errors);
        Assert.IsTrue(errors.Exists(e => e.Contains("level 5") && e.Contains("width")), string.Join("; ", errors));
    }

    [Test]
    public void Parse_UnknownColor_IsError()
    {
        PuzzleLevel.Parse("level 4\nmoves 20\ncolors 4\ngoal collect pink 5\nstars 1 2 3\nboard\n" +
                          "........\n........\n........\n........\n........\n........\n", out List<string> errors);
        Assert.IsTrue(errors.Exists(e => e.Contains("level 4")));
    }

    [Test]
    public void CreateBoard_UsesShapeAndCurtains()
    {
        var l = PuzzleLevel.Parse(Sample, out _)[0];
        var b = l.CreateBoard(1);
        Assert.AreEqual(8, b.Width);
        Assert.AreEqual(6, b.Height);
        Assert.IsFalse(b.IsPlayable(new GridPos(3, 3)));
        Assert.AreEqual(1, b.CurtainAt(new GridPos(2, 4)));
        Assert.IsTrue(b.HasPossibleMove());
    }
}
