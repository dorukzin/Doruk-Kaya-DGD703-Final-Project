using System;

// Reklam kurallari (saf mantik, Unity'siz, testli):
// - Hamle bitince reklam izleyip +5 hamle: bir denemede en fazla 2 kez.
// - Her 10 bitirilen bolumde bir zorunlu (gecis) reklami.
// - Magazada reklam izleyip +2 can: gunde en fazla LifeAdsPerDay kez.
public struct AdLifeState
{
    public long DayTicks;   // sayacin ait oldugu gunun baslangici (UTC)
    public int Used;        // o gun izlenen can reklami
}

public static class AdRules
{
    public const int ContinueMoves = 5;
    public const int MaxContinues = 2;
    public const int InterstitialEvery = 10;
    public const int RewardLives = 2;
    public const int LifeAdsPerDay = 5;

    public static bool CanContinue(int continuesUsed) => continuesUsed < MaxContinues;

    public static bool InterstitialDue(int levelsSinceAd) => levelsSinceAd >= InterstitialEvery;

    private static long DayOf(DateTime nowUtc) => nowUtc.Date.Ticks;

    public static int LifeAdsLeft(AdLifeState s, DateTime nowUtc) =>
        s.DayTicks == DayOf(nowUtc) ? Math.Max(0, LifeAdsPerDay - s.Used) : LifeAdsPerDay;

    public static bool CanWatchLifeAd(AdLifeState s, DateTime nowUtc) => LifeAdsLeft(s, nowUtc) > 0;

    public static AdLifeState UseLifeAd(AdLifeState s, DateTime nowUtc)
    {
        long day = DayOf(nowUtc);
        if (s.DayTicks != day) { s.DayTicks = day; s.Used = 0; }
        s.Used++;
        return s;
    }
}
