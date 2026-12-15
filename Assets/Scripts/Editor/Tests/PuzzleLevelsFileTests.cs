using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

// PuzzleLevels.txt icerik kurallari. Dosyayi dogrudan okur (proje kokunden calisir).
public class PuzzleLevelsFileTests
{
    private static List<PuzzleLevel> Load()
    {
        var levels = PuzzleLevel.Parse(File.ReadAllText("Assets/Resources/PuzzleLevels.txt"), out List<string> errors);
        Assert.IsEmpty(errors, string.Join("\n", errors));
        return levels;
    }

    [Test]
    public void AllLevels_AreFiftyAndNumbered()
    {
        var levels = Load();
        Assert.AreEqual(50, levels.Count);
        for (int i = 0; i < levels.Count; i++) Assert.AreEqual(i + 1, levels[i].Number);
    }

    [Test]
    public void AllLevels_LoadAndHaveMoves()
    {
        foreach (PuzzleLevel level in Load())
        {
            Assert.That(level.Moves, Is.InRange(18, 30), "level " + level.Number);
            for (int seed = 1; seed <= 5; seed++)
                Assert.IsTrue(level.CreateBoard(seed * 7919 + level.Number).HasPossibleMove(), $"level {level.Number} seed {seed}");
        }
    }

    [Test]
    public void AllLevels_CurtainGoalNotMoreThanCurtains()
    {
        foreach (PuzzleLevel level in Load())
            foreach (PuzzleGoal goal in level.Goals)
                if (goal.Type == GoalType.Curtain)
                    Assert.LessOrEqual(goal.Amount, level.CurtainCount, "level " + level.Number);
    }

    [Test]
    public void AllLevels_StarScoresAscending()
    {
        foreach (PuzzleLevel level in Load())
        {
            Assert.Greater(level.StarScores[0], 0, "level " + level.Number);
            Assert.Greater(level.StarScores[1], level.StarScores[0], "level " + level.Number);
            Assert.Greater(level.StarScores[2], level.StarScores[1], "level " + level.Number);
        }
    }

    [Test]
    public void MechanicSchedule_MatchesPlan()
    {
        var levels = Load();
        Assert.AreEqual("pick", levels[1].Intro);
        Assert.AreEqual("amp", levels[6].Intro);
        Assert.AreEqual("speaker", levels[2].Intro);
        Assert.AreEqual("curtain", levels[11].Intro);
        Assert.IsTrue(levels[19].HasDoubleCurtain);
        for (int i = 0; i < 11; i++) Assert.AreEqual(0, levels[i].CurtainCount, "no curtains before 12, level " + (i + 1));
        for (int i = 0; i < 3; i++) Assert.AreEqual(4, levels[i].Colors);
        for (int i = 24; i < 50; i++) Assert.AreEqual(6, levels[i].Colors, "level " + (i + 1));
    }
}
