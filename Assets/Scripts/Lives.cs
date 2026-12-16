using System;
using System.Globalization;
using UnityEngine;

// NORMAL modun canlari (PlayerPrefs). Hesap LivesClock'ta; burasi sadece okuyup yazar.
public static class Lives
{
    private const string CountKey = "LivesCount";
    private const string RefillKey = "LivesRefillStart";
    private const string UnlimitedKey = "LivesUnlimitedUntil";

    public static event Action Changed;

    private static DateTime Now => DateTime.UtcNow;

    private static LivesState Load()
    {
        var s = new LivesState
        {
            Count = PlayerPrefs.GetInt(CountKey, LivesClock.Max),
            RefillStartTicks = ReadTicks(RefillKey),
            UnlimitedUntilTicks = ReadTicks(UnlimitedKey)
        };
        var updated = LivesClock.Update(s, Now);
        if (updated.Count != s.Count || updated.RefillStartTicks != s.RefillStartTicks) Save(updated, false);
        return updated;
    }

    private static void Save(LivesState s, bool notify = true)
    {
        PlayerPrefs.SetInt(CountKey, s.Count);
        PlayerPrefs.SetString(RefillKey, s.RefillStartTicks.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetString(UnlimitedKey, s.UnlimitedUntilTicks.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
        if (notify) Changed?.Invoke();
    }

    private static long ReadTicks(string key) =>
        long.TryParse(PlayerPrefs.GetString(key, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out long t) ? t : 0;

    public static int Count => Load().Count;
    public static bool IsUnlimited => LivesClock.IsUnlimited(Load(), Now);
    public static bool IsFull => Load().Count >= LivesClock.Max;
    public static TimeSpan NextLifeIn => LivesClock.NextLifeIn(Load(), Now);
    public static TimeSpan UnlimitedLeft => LivesClock.UnlimitedLeft(Load(), Now);
    public static bool CanPlay => IsUnlimited || Count > 0;

    public static void Lose() => Save(LivesClock.Lose(Load(), Now));
    public static void RefillAll() => Save(LivesClock.RefillAll(Load()));
    public static void Add(int n) => Save(LivesClock.Add(Load(), n, Now));
    public static void AddUnlimitedHour() => AddUnlimited(TimeSpan.FromHours(1));
    public static void AddUnlimited(TimeSpan duration) => Save(LivesClock.AddUnlimited(Load(), Now, duration));

    // Test araci: canlari sifirlar.
    public static void EmptyForTest()
    {
        var s = Load();
        s.Count = 0;
        s.RefillStartTicks = Now.Ticks;
        s.UnlimitedUntilTicks = 0;
        Save(s);
    }
}
