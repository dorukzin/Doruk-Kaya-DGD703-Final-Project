using System;
using System.Linq;
using NUnit.Framework;

public class EconomyTests
{
    [Test]
    public void ContinuePrice_Climbs25_40_60ThenStays()
    {
        Assert.AreEqual(25, GoldRules.ContinuePrice(0));
        Assert.AreEqual(40, GoldRules.ContinuePrice(1));
        Assert.AreEqual(60, GoldRules.ContinuePrice(2));
        Assert.AreEqual(60, GoldRules.ContinuePrice(7));
        Assert.AreEqual(100, GoldRules.StartGold);
    }

    [Test]
    public void Chest_SameSeed_SameRewards_AndRollCount()
    {
        var a = ChestRules.Open(ChestType.Small, 42);
        var b = ChestRules.Open(ChestType.Small, 42);
        Assert.AreEqual(ChestRules.Rolls(ChestType.Small), a.Count);
        CollectionAssert.AreEqual(a, b);
        Assert.Greater(ChestRules.Open(ChestType.Super, 1).Count, a.Count);
        Assert.IsTrue(a.All(r => r.Amount > 0));
    }

    [Test]
    public void Chest_OddsAddUpTo100()
    {
        foreach (ChestType t in Enum.GetValues(typeof(ChestType)))
            Assert.AreEqual(100, ChestRules.Odds(t).Sum(o => o.Percent), t.ToString());
    }

    [Test]
    public void Season_IndexAndBounds()
    {
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.AreEqual(1, FameRoad.SeasonIndex(start));
        Assert.AreEqual(1, FameRoad.SeasonIndex(start.AddDays(59.9)));
        Assert.AreEqual(2, FameRoad.SeasonIndex(start.AddDays(60)));
        Assert.AreEqual(1, FameRoad.SeasonIndex(start.AddDays(-5)));
        Assert.AreEqual(start.AddDays(120), FameRoad.SeasonEnd(2));
        Assert.IsTrue(FameRoad.EndWarning(start.AddDays(57.5)));
        Assert.IsFalse(FameRoad.EndWarning(start.AddDays(50)));
    }

    [Test]
    public void Sp_WinAndLoss()
    {
        Assert.AreEqual(40, FameRoad.SpFor(true, 3));
        Assert.AreEqual(25, FameRoad.SpFor(true, 0));
        Assert.AreEqual(5, FameRoad.SpFor(false, 2));
    }

    [Test]
    public void Tier_CapsAt50_ThenBonusEvery1000()
    {
        Assert.AreEqual(0, FameRoad.TierOf(359));
        Assert.AreEqual(1, FameRoad.TierOf(360));
        Assert.AreEqual(50, FameRoad.TierOf(50 * 360));
        Assert.AreEqual(50, FameRoad.TierOf(99999));
        Assert.AreEqual(0, FameRoad.BonusChests(50 * 360 + 999));
        Assert.AreEqual(2, FameRoad.BonusChests(50 * 360 + 2000));
    }

    [Test]
    public void SeasonFile_ParsesAll50Tiers_WithChestsAndSkin()
    {
        var tiers = SeasonFile.Parse(SeasonFile.Default);
        Assert.AreEqual(50, tiers.Length);
        for (int t = 5; t <= 50; t += 5) Assert.AreEqual(RewardKind.Chest, tiers[t - 1].Free.Kind, "tier " + t);
        Assert.AreEqual((int)ChestType.Big, tiers[24].Free.Amount);
        Assert.AreEqual((int)ChestType.Big, tiers[49].Free.Amount);
        Assert.AreEqual(RewardKind.Guitar, tiers[49].Star.Kind);
        Assert.IsTrue(tiers.All(t => t.Free.Amount > 0 && t.Star.Amount >= 0));
    }

    [Test]
    public void SeasonFile_BadLine_Throws()
    {
        Assert.Throws<FormatException>(() => SeasonFile.Parse("1 bananas:5 plates:10"));
    }

    [Test]
    public void Claim_OnlyReachedTiers_StarNeedsPass_NewSeasonResets()
    {
        var tiers = SeasonFile.Parse(SeasonFile.Default);
        var s = new FameState { Season = 1, Sp = 360 * 3 };
        Assert.AreEqual(3, FameRoad.Claimable(s, tiers));
        Assert.IsTrue(FameRoad.CanClaim(s, 3, false));
        Assert.IsFalse(FameRoad.CanClaim(s, 4, false));
        Assert.IsFalse(FameRoad.CanClaim(s, 1, true));
        s = FameRoad.Claim(s, 1, false);
        Assert.IsFalse(FameRoad.CanClaim(s, 1, false));
        Assert.AreEqual(2, FameRoad.Claimable(s, tiers));

        s.SuperstarSeason = 1;
        Assert.AreEqual(5, FameRoad.Claimable(s, tiers));

        var next = FameRoad.ForSeason(s, 2);
        Assert.AreEqual(0, next.Sp);
        Assert.AreEqual(0, FameRoad.Claimable(next, tiers));
        Assert.AreNotEqual(2, next.SuperstarSeason);
        Assert.AreEqual(s.Sp, FameRoad.ForSeason(s, 1).Sp);
    }

    [Test]
    public void BonusChest_ClaimsCountDown()
    {
        var tiers = SeasonFile.Parse(SeasonFile.Default);
        var s = new FameState { Season = 1, Sp = 50 * 360 + 3000 };
        int before = FameRoad.Claimable(s, tiers);
        s = FameRoad.ClaimBonus(s);
        Assert.AreEqual(1, s.BonusClaimed);
        Assert.AreEqual(before - 1, FameRoad.Claimable(s, tiers));
    }
}
