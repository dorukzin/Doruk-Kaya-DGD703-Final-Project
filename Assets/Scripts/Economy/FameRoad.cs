using System;
using System.Collections.Generic;

// Oyuncunun Sohret Yolu durumu (kayit icin sade veri).
public struct FameState
{
    public int Season;
    public int Sp;
    public long ClaimedFree;     // bit (basamak-1)
    public long ClaimedStar;
    public int BonusClaimed;     // 50. basamaktan sonra alinan bonus sandik sayisi
    public int SuperstarSeason;  // Superstar yolunun alindigi sezon (her sezon ayri satin alinir)
}

// SOHRET YOLU kurallari (saf, testli): 60 gunluk sezonlar, 50 basamak x 360 SP, 50'den sonra her 1000 SP'de bonus sandik.
public static class FameRoad
{
    public static readonly DateTime FirstSeason = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    public const int SeasonDays = 60;
    public const int Tiers = 50;
    public const int SpPerTier = 360;
    public const int BonusEvery = 1000;
    public const int WarningDays = 3;

    public static int SeasonIndex(DateTime nowUtc)
    {
        if (nowUtc < FirstSeason) return 1;
        return (int)((nowUtc - FirstSeason).TotalDays / SeasonDays) + 1;
    }

    public static DateTime SeasonEnd(int season) => FirstSeason.AddDays(SeasonDays * season);

    public static TimeSpan TimeLeft(DateTime nowUtc) => SeasonEnd(SeasonIndex(nowUtc)) - nowUtc;

    public static bool EndWarning(DateTime nowUtc) => TimeLeft(nowUtc) <= TimeSpan.FromDays(WarningDays);

    public static int SpFor(bool won, int stars) => won ? 25 + 5 * Math.Max(0, stars) : 5;

    public static int TierOf(int sp) => Math.Min(Tiers, Math.Max(0, sp) / SpPerTier);

    // Bir sonraki basamaga kalan ilerleme (0..1); 50'de bonus sandiga ilerleme.
    public static float Progress(int sp)
    {
        if (TierOf(sp) >= Tiers) return (sp - Tiers * SpPerTier) % BonusEvery / (float)BonusEvery;
        return sp % SpPerTier / (float)SpPerTier;
    }

    public static int BonusChests(int sp) => Math.Max(0, sp - Tiers * SpPerTier) / BonusEvery;

    public static bool HasSuperstar(FameState s) => s.SuperstarSeason == s.Season && s.Season > 0;

    private static bool Bit(long mask, int tier) => (mask & (1L << (tier - 1))) != 0;

    public static bool IsClaimed(FameState s, int tier, bool star) => Bit(star ? s.ClaimedStar : s.ClaimedFree, tier);

    public static bool CanClaim(FameState s, int tier, bool star)
    {
        if (tier < 1 || tier > TierOf(s.Sp) || IsClaimed(s, tier, star)) return false;
        return !star || HasSuperstar(s);
    }

    public static int Claimable(FameState s, IReadOnlyList<FameTier> tiers)
    {
        int n = 0;
        for (int t = 1; t <= tiers.Count; t++)
        {
            if (CanClaim(s, t, false)) n++;
            if (CanClaim(s, t, true)) n++;
        }
        return n + Math.Max(0, BonusChests(s.Sp) - s.BonusClaimed);
    }

    public static FameState Claim(FameState s, int tier, bool star)
    {
        if (!CanClaim(s, tier, star)) return s;
        if (star) s.ClaimedStar |= 1L << (tier - 1);
        else s.ClaimedFree |= 1L << (tier - 1);
        return s;
    }

    public static FameState ClaimBonus(FameState s)
    {
        if (s.BonusClaimed < BonusChests(s.Sp)) s.BonusClaimed++;
        return s;
    }

    public static FameState AddSp(FameState s, int sp)
    {
        s.Sp = Math.Max(0, s.Sp + sp);
        return s;
    }

    // Sezon degistiyse her sey sifirlanir: SP, alinmamis oduller ve Superstar.
    public static FameState ForSeason(FameState s, int season) =>
        s.Season == season ? s : new FameState { Season = season };
}
