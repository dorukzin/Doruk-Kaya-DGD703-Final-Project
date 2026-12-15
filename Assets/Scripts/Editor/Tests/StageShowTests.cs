using System.Collections.Generic;
using NUnit.Framework;

public class StageShowTests
{
    [Test]
    public void Parse_TimesFollowBeatsAndRests()
    {
        var n = StageChart.Parse("C D:2 - E", 60f, 1f);
        Assert.AreEqual(3, n.Count);
        Assert.AreEqual(1f, n[0].Time, 1e-4);
        Assert.AreEqual(2f, n[1].Time, 1e-4);
        Assert.AreEqual(5f, n[2].Time, 1e-4); // D 2 vurus + 1 vurus sus
        Assert.AreEqual(0, n[0].Lane);
        Assert.AreEqual(1, n[1].Lane);
        Assert.AreEqual(60, n[0].Midi);
        Assert.AreEqual(0, StageChart.Parse("A", 60f, 0f)[0].Lane); // A sirasi 5, 5 seritte basa doner
    }

    [Test]
    public void AllSongsParse()
    {
        for (int i = 0; i < StageSongs.Count; i++)
        {
            var s = StageSongs.Get(i);
            var n = StageChart.Parse(s.Notes, s.Bpm, 1f);
            Assert.Greater(n.Count, 10, s.Title);
            foreach (var x in n) Assert.That(x.Lane >= 0 && x.Lane < StageChart.Lanes, s.Title);
        }
    }

    private static StageJudge Judge(int missLimit = 3) =>
        new StageJudge(StageChart.Parse("C D E F", 60f, 1f), missLimit); // 1,2,3,4 sn

    [Test]
    public void Tap_OnTime_IsPerfect_SlightlyLate_IsGood_WrongLane_IsNothing()
    {
        var j = Judge();
        Assert.AreEqual(StageJudgement.Perfect, j.Tap(0, 1.02f, out int i0));
        Assert.AreEqual(0, i0);
        Assert.AreEqual(StageJudgement.Good, j.Tap(1, 2.15f, out _));
        Assert.AreEqual(StageJudgement.None, j.Tap(0, 3f, out _));
        Assert.AreEqual(StageJudgement.None, j.Tap(2, 2.5f, out _)); // erken, pencere disi
        Assert.AreEqual(2, j.Combo);
    }

    [Test]
    public void Advance_CountsMissesAndFailsAtLimit()
    {
        var j = Judge(2);
        CollectionAssert.AreEqual(new List<int> { 0, 1 }, j.Advance(2.5f));
        Assert.IsTrue(j.Failed);
        Assert.IsTrue(j.Finished);
        Assert.AreEqual(0, j.Stars);
        Assert.AreEqual(StageJudgement.None, j.Tap(2, 3f, out _), "bittikten sonra dokunus sayilmaz");
    }

    [Test]
    public void AllPerfect_GivesThreeStars()
    {
        var j = Judge();
        for (int k = 0; k < 4; k++) j.Tap(k, 1f + k, out _);
        j.Advance(10f);
        Assert.IsTrue(j.Finished);
        Assert.IsFalse(j.Failed);
        Assert.AreEqual(3, j.Stars);
        Assert.AreEqual(4, j.BestCombo);
    }
}
