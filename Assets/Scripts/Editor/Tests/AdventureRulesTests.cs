using NUnit.Framework;

public class AdventureRulesTests
{
    [Test]
    public void Grant_GivesAllWhileUnderDailyCap()
    {
        Assert.AreEqual(500, AdventureRules.DailyNoteCap);
        Assert.AreEqual(40, AdventureRules.Grant(40, 0));
        Assert.AreEqual(40, AdventureRules.Grant(40, 460));
    }

    [Test]
    public void Grant_StopsAtDailyCap()
    {
        Assert.AreEqual(20, AdventureRules.Grant(40, 480));
        Assert.AreEqual(0, AdventureRules.Grant(40, 500));
        Assert.AreEqual(0, AdventureRules.Grant(40, 900));
        Assert.AreEqual(0, AdventureRules.Grant(-5, 0));
    }

    [Test]
    public void EarnedToday_ResetsOnNewDay()
    {
        Assert.AreEqual(120, AdventureRules.EarnedToday("20261218", "20261218", 120));
        Assert.AreEqual(0, AdventureRules.EarnedToday("20261217", "20261218", 120));
        Assert.AreEqual(0, AdventureRules.EarnedToday("", "20261218", 120));
    }

    [Test]
    public void DistancePoints_GrowWithDistanceTravelled()
    {
        Assert.AreEqual(0, AdventureRules.DistancePoints(0f));
        Assert.AreEqual(0, AdventureRules.DistancePoints(AdventureRules.PixelsPerPoint - 1f));
        Assert.AreEqual(1, AdventureRules.DistancePoints(AdventureRules.PixelsPerPoint));
        Assert.AreEqual(250, AdventureRules.DistancePoints(AdventureRules.PixelsPerPoint * 250.5f));
    }
}
