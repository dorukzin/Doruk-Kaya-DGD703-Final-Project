using System;

// Can durumu (kayit icin sade veri).
public struct LivesState
{
    public int Count;
    public long RefillStartTicks;     // 0 = sayac calismiyor (canlar dolu)
    public long UnlimitedUntilTicks;  // 0 = sinirsiz can yok
}

// Saf can hesabi: en fazla 10, kayipta -1, her 45 dakikada +1, sinirsiz sure. Saat geri alinirsa
// sayac yeniden baslar ama can eklenmez ya da silinmez.
public static class LivesClock
{
    public const int Max = 10;
    public static readonly TimeSpan RefillTime = TimeSpan.FromMinutes(45);

    public static LivesState Update(LivesState s, DateTime nowUtc)
    {
        long now = nowUtc.Ticks;
        s.Count = Math.Max(0, Math.Min(Max, s.Count));
        if (s.Count >= Max)
        {
            s.RefillStartTicks = 0;
            return s;
        }
        if (s.RefillStartTicks <= 0 || now < s.RefillStartTicks)
        {
            s.RefillStartTicks = now;
            return s;
        }
        long gained = (now - s.RefillStartTicks) / RefillTime.Ticks;
        if (gained <= 0) return s;
        if (s.Count + gained >= Max)
        {
            s.Count = Max;
            s.RefillStartTicks = 0;
        }
        else
        {
            s.Count += (int)gained;
            s.RefillStartTicks += gained * RefillTime.Ticks;
        }
        return s;
    }

    public static LivesState Lose(LivesState s, DateTime nowUtc)
    {
        s = Update(s, nowUtc);
        if (IsUnlimited(s, nowUtc) || s.Count <= 0) return s;
        bool wasFull = s.Count >= Max;
        s.Count--;
        if (wasFull) s.RefillStartTicks = nowUtc.Ticks;
        return s;
    }

    // Reklam odulu gibi: n can ekler (en fazla Max). Dolunca sayac durur.
    public static LivesState Add(LivesState s, int n, DateTime nowUtc)
    {
        s = Update(s, nowUtc);
        s.Count = Math.Min(Max, s.Count + Math.Max(0, n));
        if (s.Count >= Max) s.RefillStartTicks = 0;
        return s;
    }

    public static LivesState RefillAll(LivesState s)
    {
        s.Count = Max;
        s.RefillStartTicks = 0;
        return s;
    }

    public static LivesState AddUnlimited(LivesState s, DateTime nowUtc, TimeSpan duration)
    {
        long from = Math.Max(nowUtc.Ticks, s.UnlimitedUntilTicks);
        s.UnlimitedUntilTicks = from + duration.Ticks;
        return s;
    }

    public static bool IsUnlimited(LivesState s, DateTime nowUtc) => nowUtc.Ticks < s.UnlimitedUntilTicks;

    public static TimeSpan UnlimitedLeft(LivesState s, DateTime nowUtc) =>
        IsUnlimited(s, nowUtc) ? TimeSpan.FromTicks(s.UnlimitedUntilTicks - nowUtc.Ticks) : TimeSpan.Zero;

    public static TimeSpan NextLifeIn(LivesState s, DateTime nowUtc)
    {
        if (s.Count >= Max || s.RefillStartTicks <= 0) return TimeSpan.Zero;
        long left = s.RefillStartTicks + RefillTime.Ticks - nowUtc.Ticks;
        if (left > RefillTime.Ticks) left = RefillTime.Ticks;
        return TimeSpan.FromTicks(Math.Max(0, left));
    }
}
