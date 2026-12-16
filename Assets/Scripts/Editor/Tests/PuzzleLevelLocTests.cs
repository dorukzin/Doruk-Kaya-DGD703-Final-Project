using System.Collections.Generic;
using NUnit.Framework;

// Dil tablosu (Resources) gerektirir: sadece Unity icinde calisir.
public class PuzzleLevelLocTests
{
    [TearDown]
    public void Restore() => Loc.ResetForTest();

    [Test]
    public void GoalText_IsLocalized()
    {
        var l = PuzzleLevel.Parse("level 1\nmoves 20\ncolors 4\ngoal collect red 15\ngoal curtain 2\nstars 1 2 3\nboard\n" +
                                  "..CC....\n........\n........\n........\n........\n........\n", out List<string> errors)[0];
        Assert.AreEqual(0, errors.Count);
        Loc.UseForTest(Language.Turkish);
        StringAssert.Contains("TOPLA", l.GoalText);
        StringAssert.Contains("KIRMIZI", l.GoalText);
        Loc.UseForTest(Language.English);
        StringAssert.Contains("COLLECT 15 RED", l.GoalText);
        StringAssert.Contains("OPEN 2 CURTAINS", l.GoalText);
    }

    [Test]
    public void GoalText_ObstacleGoals_Localized()
    {
        var l = PuzzleLevel.Parse("level 1\nmoves 20\ncolors 4\ngoal ice 1\ngoal chain 1\ngoal box 1\nstars 1 2 3\nboard\n" +
                                  "I...\n.Z..\n..B.\n....\n", out List<string> errors)[0];
        Assert.AreEqual(0, errors.Count, string.Join("; ", errors));
        Loc.UseForTest(Language.English);
        StringAssert.Contains("BREAK 1 ICE", l.GoalText);
        StringAssert.Contains("BREAK 1 CHAINS", l.GoalText);
        StringAssert.Contains("BREAK 1 BOXES", l.GoalText);
        Loc.UseForTest(Language.Turkish);
        StringAssert.Contains("BUZ", l.GoalText);
        StringAssert.Contains("ZİNCİR", l.GoalText);
        StringAssert.Contains("KUTU", l.GoalText);
    }
}
