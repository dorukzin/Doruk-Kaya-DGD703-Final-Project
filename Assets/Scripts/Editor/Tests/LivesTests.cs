using System;
using NUnit.Framework;

public class LivesTests
{
    private static readonly DateTime T0 = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    private static LivesState Full() => new LivesState { Count = LivesClock.Max };

    [Test]
    public void Lose_DecrementsAndStartsTimer()
    {
        var s = LivesClock.Lose(Full(), T0);
        Assert.AreEqual(9, s.Count);
        Assert.AreEqual(T0.Ticks, s.RefillStartTicks);
        Assert.AreEqual(TimeSpan.FromMinutes(45), LivesClock.NextLifeIn(s, T0));
    }

    [Test]
    public void Refill_After45Minutes_AddsOne()
    {
        var s = LivesClock.Lose(LivesClock.Lose(Full(), T0), T0);
        s = LivesClock.Update(s, T0.AddMinutes(45));
        Assert.AreEqual(9, s.Count);
        Assert.AreEqual(TimeSpan.FromMinutes(45), LivesClock.NextLifeIn(s, T0.AddMinutes(45)));
    }

    [Test]
    public void Refill_After100Minutes_AddsTwoAndKeepsRemainder()
    {
        var s = Full();
        for (int i = 0; i < 5; i++) s = LivesClock.Lose(s, T0);
        s = LivesClock.Update(s, T0.AddMinutes(100));
        Assert.AreEqual(7, s.Count);
        Assert.AreEqual(TimeSpan.FromMinutes(35), LivesClock.NextLifeIn(s, T0.AddMinutes(100)));
    }

    [Test]
    public void LongAbsence_CapsAtMax()
    {
        var s = Full();
        for (int i = 0; i < 10; i++) s = LivesClock.Lose(s, T0);
        Assert.AreEqual(0, s.Count);
        s = LivesClock.Update(s, T0.AddDays(30));
        Assert.AreEqual(LivesClock.Max, s.Count);
        Assert.AreEqual(TimeSpan.Zero, LivesClock.NextLifeIn(s, T0.AddDays(30)));
    }

    [Test]
    public void ClockGoesBackwards_DoesNotCreateOrLoseLives()
    {
        var s = LivesClock.Lose(LivesClock.Lose(Full(), T0), T0);
        var back = T0.AddHours(-5);
        s = LivesClock.Update(s, back);
        Assert.AreEqual(8, s.Count);
        Assert.AreEqual(back.Ticks, s.RefillStartTicks);
        s = LivesClock.Update(s, back.AddMinutes(45));
        Assert.AreEqual(9, s.Count);
        Assert.LessOrEqual(LivesClock.NextLifeIn(s, back.AddMinutes(45)), TimeSpan.FromMinutes(45));
    }

    [Test]
    public void Unlimited_LoseDoesNothing()
    {
        var s = LivesClock.AddUnlimited(Full(), T0, TimeSpan.FromHours(1));
        Assert.IsTrue(LivesClock.IsUnlimited(s, T0.AddMinutes(30)));
        s = LivesClock.Lose(s, T0.AddMinutes(30));
        Assert.AreEqual(10, s.Count);
    }

    [Test]
    public void Unlimited_ExpiresAfterOneHour()
    {
        var s = LivesClock.AddUnlimited(Full(), T0, TimeSpan.FromHours(1));
        Assert.IsFalse(LivesClock.IsUnlimited(s, T0.AddMinutes(61)));
        s = LivesClock.Lose(s, T0.AddMinutes(61));
        Assert.AreEqual(9, s.Count);
    }

    [Test]
    public void Unlimited_Stacks()
    {
        var s = LivesClock.AddUnlimited(Full(), T0, TimeSpan.FromHours(1));
        s = LivesClock.AddUnlimited(s, T0.AddMinutes(30), TimeSpan.FromHours(1));
        Assert.IsTrue(LivesClock.IsUnlimited(s, T0.AddMinutes(110)));
    }

    [Test]
    public void CannotGoBelowZero()
    {
        var s = new LivesState { Count = 0, RefillStartTicks = T0.Ticks };
        s = LivesClock.Lose(s, T0);
        Assert.AreEqual(0, s.Count);
    }

    [Test]
    public void RefillAll_FillsAndStopsTimer()
    {
        var s = LivesClock.Lose(Full(), T0);
        s = LivesClock.RefillAll(s);
        Assert.AreEqual(10, s.Count);
        Assert.AreEqual(TimeSpan.Zero, LivesClock.NextLifeIn(s, T0));
    }

    [Test]
    public void BrokenSave_IsClamped()
    {
        var s = LivesClock.Update(new LivesState { Count = 99 }, T0);
        Assert.AreEqual(10, s.Count);
        s = LivesClock.Update(new LivesState { Count = -4, RefillStartTicks = T0.Ticks }, T0);
        Assert.AreEqual(0, s.Count);
    }
}
