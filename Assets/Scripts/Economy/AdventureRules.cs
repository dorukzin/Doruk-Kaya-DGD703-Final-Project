using System;

// MACERA kurallari: puan gidilen yola gore artar (sure yok), her nota kasaya 1 nota (altin nota 5) yazar,
// ama gunde en fazla DailyNoteCap kadar. Sinir dolunca oyuncu rekor icin oynamaya devam eder.
public static class AdventureRules
{
    public const int DailyNoteCap = 500;
    // Pistte bu kadar piksel yol = 1 puan (baslangic hizinda saniyede ~5 puan).
    public const float PixelsPerPoint = 100f;

    // Bugun daha ne kadar nota verilebilir: istenen ile kalan hak arasindaki kucuk olan.
    public static int Grant(int requested, int earnedToday) =>
        Math.Max(0, Math.Min(requested, DailyNoteCap - Math.Max(0, earnedToday)));

    // Kayitli gun bugun degilse sayac sifirdan baslar.
    public static int EarnedToday(string savedDay, string today, int savedEarned) =>
        savedDay == today ? Math.Max(0, savedEarned) : 0;

    public static int DistancePoints(float pixels) => (int)(Math.Max(0f, pixels) / PixelsPerPoint);
}
