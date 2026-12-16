using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// SOHRET YOLU kaydi (PlayerPrefs) ve odul dagitimi. Kurallar FameRoad'da (saf, testli).
public static class Fame
{
    private const string Prefix = "Fame_";
    private const string OffsetKey = "FameClockOffsetDays"; // sadece editor testi: sezon saatini ileri al

    public static event Action Changed;

    private static FameTier[] tiers;

    public static IReadOnlyList<FameTier> Tiers
    {
        get
        {
            if (tiers != null) return tiers;
            var asset = Resources.Load<TextAsset>("Seasons");
            try { tiers = SeasonFile.Parse(asset != null ? asset.text : SeasonFile.Default); }
            catch (FormatException e)
            {
                Debug.LogWarning("Seasons.txt bozuk, varsayilan kullaniliyor: " + e.Message);
                tiers = SeasonFile.Parse(SeasonFile.Default);
            }
            return tiers;
        }
    }

    public static DateTime Now => DateTime.UtcNow.AddDays(PlayerPrefs.GetFloat(OffsetKey, 0f));

    public static int Season => FameRoad.SeasonIndex(Now);

    public static FameState State
    {
        get
        {
            var s = new FameState
            {
                Season = PlayerPrefs.GetInt(Prefix + "Season", 0),
                Sp = PlayerPrefs.GetInt(Prefix + "Sp", 0),
                ClaimedFree = ReadLong(Prefix + "Free"),
                ClaimedStar = ReadLong(Prefix + "Star"),
                BonusClaimed = PlayerPrefs.GetInt(Prefix + "Bonus", 0),
                SuperstarSeason = PlayerPrefs.GetInt(Prefix + "Superstar", 0),
            };
            var now = FameRoad.ForSeason(s, Season);
            if (now.Season != s.Season) Save(now, false);
            return now;
        }
    }

    private static long ReadLong(string key) =>
        long.TryParse(PlayerPrefs.GetString(key, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out long v) ? v : 0;

    private static void Save(FameState s, bool notify = true)
    {
        PlayerPrefs.SetInt(Prefix + "Season", s.Season);
        PlayerPrefs.SetInt(Prefix + "Sp", s.Sp);
        PlayerPrefs.SetString(Prefix + "Free", s.ClaimedFree.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetString(Prefix + "Star", s.ClaimedStar.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetInt(Prefix + "Bonus", s.BonusClaimed);
        PlayerPrefs.SetInt(Prefix + "Superstar", s.SuperstarSeason);
        PlayerPrefs.Save();
        if (notify) Changed?.Invoke();
    }

    public static int Claimable => FameRoad.Claimable(State, Tiers);

    // Bolum sonu: kazanma 25 + yildiz basina 5, kaybetme 5 SP. Kazanilan SP'yi dondurur.
    public static int AddResult(bool won, int stars)
    {
        int sp = FameRoad.SpFor(won, stars);
        Save(FameRoad.AddSp(State, sp));
        return sp;
    }

    // Basamak odulunu alir. Sandiksa ChestPanel acilir (varsa).
    public static bool Claim(int tier, bool star)
    {
        var s = State;
        if (!FameRoad.CanClaim(s, tier, star)) return false;
        Save(FameRoad.Claim(s, tier, star));
        var t = Tiers[tier - 1];
        RewardGrant.Give(star ? t.Star : t.Free);
        return true;
    }

    public static bool ClaimBonus()
    {
        var s = State;
        if (s.BonusClaimed >= FameRoad.BonusChests(s.Sp)) return false;
        Save(FameRoad.ClaimBonus(s));
        RewardGrant.Give(new Reward(RewardKind.Chest, (int)ChestType.Big));
        return true;
    }

    public static bool HasSuperstar => FameRoad.HasSuperstar(State);

    // Superstar yolu bu sezon icin acilir (satin alma Store'dan gelir). Gecilmis basamaklarin odulleri hemen alinabilir.
    public static void UnlockSuperstar()
    {
        var s = State;
        s.SuperstarSeason = s.Season;
        Save(s);
        // Sonradan alan oyuncu gectigi basamaklarin Superstar odullerini hemen alir.
        for (int t = 1; t <= FameRoad.TierOf(s.Sp); t++) Claim(t, true);
    }

    // ---- editor test araclari
    public static void AdvanceClockForTest(float days)
    {
        PlayerPrefs.SetFloat(OffsetKey, PlayerPrefs.GetFloat(OffsetKey, 0f) + days);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static void ResetClockForTest()
    {
        PlayerPrefs.DeleteKey(OffsetKey);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static void AddSpForTest(int sp) => Save(FameRoad.AddSp(State, sp));
}

// Odulleri hesaba isler ve ekranda nasil gorunecegini verir.
public static class RewardGrant
{
    // Sandik odulu acilinca ChestPanel'e gider (sahnede yoksa dogrudan acilip islenir).
    public static Action<ChestType> ChestHandler;

    public static void Give(Reward r)
    {
        switch (r.Kind)
        {
            case RewardKind.Notes: PlayerData.AddNotes(r.Amount); break;
            case RewardKind.Plates: GoldWallet.Add(r.Amount); break;
            case RewardKind.Lives: Lives.Add(r.Amount); break;
            case RewardKind.Unlimited: Lives.AddUnlimited(TimeSpan.FromMinutes(r.Amount)); break;
            case RewardKind.SuperPick:
            case RewardKind.Firework:
            case RewardKind.Smoke: Boosters.Add(r.Kind, r.Amount); break;
            case RewardKind.Guitar: PlayerData.UnlockGuitar(r.Amount); break;
            case RewardKind.Chest:
                if (ChestHandler != null) ChestHandler((ChestType)r.Amount);
                else foreach (var inner in OpenChest((ChestType)r.Amount)) Give(inner);
                break;
        }
    }

    public static List<Reward> OpenChest(ChestType type) => ChestRules.Open(type, Environment.TickCount ^ UnityEngine.Random.Range(0, int.MaxValue));

    // Kisa yazi: "+50", "x2", "30 MIN", "SUPERSTAR".
    public static string AmountText(Reward r)
    {
        switch (r.Kind)
        {
            case RewardKind.Unlimited: return r.Amount >= 60 && r.Amount % 60 == 0 ? Loc.F("{0} H", r.Amount / 60) : Loc.F("{0} MIN", r.Amount);
            case RewardKind.Chest: return Loc.T(ChestName((ChestType)r.Amount));
            case RewardKind.Guitar: return Loc.T("GUITAR");
            case RewardKind.SuperPick:
            case RewardKind.Firework:
            case RewardKind.Smoke: return "x" + r.Amount;
            default: return "+" + r.Amount;
        }
    }

    public static string KindName(RewardKind k)
    {
        switch (k)
        {
            case RewardKind.Notes: return "NOTES";
            case RewardKind.Plates: return "GOLD RECORDS";
            case RewardKind.Lives: return "LIVES";
            case RewardKind.Unlimited: return "UNLIMITED LIVES";
            case RewardKind.SuperPick: return "SUPER PICK";
            case RewardKind.Firework: return "FIREWORK";
            case RewardKind.Smoke: return "SMOKE BOMB";
            case RewardKind.Chest: return "CHEST";
            default: return "GUITAR";
        }
    }

    public static string ChestName(ChestType t) => t == ChestType.Small ? "CHEST" : t == ChestType.Big ? "BIG CHEST" : "SUPER CHEST";
}
