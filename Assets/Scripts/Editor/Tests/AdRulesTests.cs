using System;
using NUnit.Framework;

public class AdRulesTests
{
    private static readonly DateTime Day1 = new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc);

    [Test]
    public void Continue_AllowedTwicePerAttempt()
    {
        Assert.IsTrue(AdRules.CanContinue(0));
        Assert.IsTrue(AdRules.CanContinue(1));
        Assert.IsFalse(AdRules.CanContinue(2));
        Assert.AreEqual(5, AdRules.ContinueMoves);
    }

    [Test]
    public void Interstitial_EveryTenCompletedLevels()
    {
        Assert.IsFalse(AdRules.InterstitialDue(9));
        Assert.IsTrue(AdRules.InterstitialDue(10));
        Assert.IsTrue(AdRules.InterstitialDue(12));
    }

    [Test]
    public void LifeAds_LimitedPerDay_ResetsNextDay()
    {
        var s = new AdLifeState();
        for (int i = 0; i < AdRules.LifeAdsPerDay; i++)
        {
            Assert.IsTrue(AdRules.CanWatchLifeAd(s, Day1));
            s = AdRules.UseLifeAd(s, Day1);
        }
        Assert.IsFalse(AdRules.CanWatchLifeAd(s, Day1.AddHours(5)));
        Assert.AreEqual(0, AdRules.LifeAdsLeft(s, Day1.AddHours(5)));
        Assert.IsTrue(AdRules.CanWatchLifeAd(s, Day1.AddDays(1)));
        Assert.AreEqual(AdRules.LifeAdsPerDay, AdRules.LifeAdsLeft(s, Day1.AddDays(1)));
    }

    [Test]
    public void AddLives_CapsAtMaxAndStopsTimerWhenFull()
    {
        var s = LivesClock.Lose(LivesClock.Lose(new LivesState { Count = LivesClock.Max }, Day1), Day1);
        s = LivesClock.Add(s, AdRules.RewardLives, Day1);
        Assert.AreEqual(LivesClock.Max, s.Count);
        Assert.AreEqual(0, s.RefillStartTicks);

        var low = new LivesState { Count = 3, RefillStartTicks = Day1.Ticks };
        low = LivesClock.Add(low, 2, Day1);
        Assert.AreEqual(5, low.Count);
        Assert.AreEqual(Day1.Ticks, low.RefillStartTicks);
    }
}
