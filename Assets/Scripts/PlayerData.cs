using UnityEngine;

// Kalici oyuncu verisi (PlayerPrefs): en iyi skor, nota kasasi, acilan toplar ve gitarlar, secililer.
public static class PlayerData
{
    private const string BestKey = "BestScore";
    private const string SparksKey = "Sparks";
    private const string SelectedKey = "SkinSelected";
    private const string OwnedPrefix = "SkinOwned_";
    private const string GuitarSelectedKey = "GuitarSelected";
    private const string GuitarOwnedPrefix = "GuitarOwned_";

    public static int BestScore
    {
        get => PlayerPrefs.GetInt(BestKey, 0);
        set
        {
            PlayerPrefs.SetInt(BestKey, value);
            PlayerPrefs.Save();
        }
    }

    // Kasadaki nota (para birimi). Kayit anahtari eski adiyla "Sparks" kalir: birikim kaybolmaz.
    public static int Notes => PlayerPrefs.GetInt(SparksKey, 0);

    // Kasa degisince (sandik, Sohret Yolu, magaza) ekrandaki sayaclar guncellenir.
    public static event System.Action NotesChanged;

    public static void AddNotes(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(SparksKey, Notes + amount);
        PlayerPrefs.Save();
        NotesChanged?.Invoke();
    }

    // MACERA gunluk nota hakki (AdventureRules.DailyNoteCap). Gun degisince sifirlanir.
    private const string AdventureDayKey = "AdventureNotesDay";
    private const string AdventureEarnedKey = "AdventureNotesEarned";

    private static string Today => System.DateTime.Now.ToString("yyyyMMdd");

    public static int AdventureNotesToday =>
        AdventureRules.EarnedToday(PlayerPrefs.GetString(AdventureDayKey, ""), Today, PlayerPrefs.GetInt(AdventureEarnedKey, 0));

    // Toplanan notalarin gunluk hakka sigan kismini kasaya yazar; kac tanesinin yazildigini dondurur.
    public static int GrantAdventureNotes(int requested)
    {
        int earned = AdventureNotesToday;
        int give = AdventureRules.Grant(requested, earned);
        if (give <= 0) return 0;
        PlayerPrefs.SetString(AdventureDayKey, Today);
        PlayerPrefs.SetInt(AdventureEarnedKey, earned + give);
        AddNotes(give);
        return give;
    }

    public static bool TrySpend(int amount)
    {
        if (Notes < amount) return false;
        PlayerPrefs.SetInt(SparksKey, Notes - amount);
        PlayerPrefs.Save();
        NotesChanged?.Invoke();
        return true;
    }

    // 0 numarali top (NEON) herkeste acik gelir.
    public static bool IsOwned(int skin) => skin == 0 || PlayerPrefs.GetInt(OwnedPrefix + skin, 0) == 1;

    public static void Unlock(int skin)
    {
        PlayerPrefs.SetInt(OwnedPrefix + skin, 1);
        PlayerPrefs.Save();
    }

    public static int SelectedSkin
    {
        get => PlayerPrefs.GetInt(SelectedKey, 0);
        set
        {
            PlayerPrefs.SetInt(SelectedKey, value);
            PlayerPrefs.Save();
        }
    }

    // ---- REGULAR mod ilerlemesi

    // Eslestirme bolumleri eski kosu bolumlerinden farkli: ilerleme yeni anahtarlarla tutulur.
    private const string LevelUnlockedKey = "PuzzleUnlocked";
    private const string LevelStarsPrefix = "PuzzleStars_";

    // Acilmis en yuksek bolum (1'den baslar). Bir bolum bitince bir sonraki acilir.
    public static int UnlockedLevel => Mathf.Clamp(PlayerPrefs.GetInt(LevelUnlockedKey, 1), 1, PuzzleCatalog.Count);

    public static int LevelStars(int level) => PlayerPrefs.GetInt(LevelStarsPrefix + level, 0);

    public static bool IsLevelCleared(int level) => LevelStars(level) > 0;

    // Bolum bitti: en iyi yildiz sayisi saklanir, sonraki bolum acilir. Ilk kez mi bitti, onu dondurur.
    public static bool CompleteLevel(int level, int stars)
    {
        bool firstClear = !IsLevelCleared(level);
        if (stars > LevelStars(level)) PlayerPrefs.SetInt(LevelStarsPrefix + level, stars);
        if (level + 1 > PlayerPrefs.GetInt(LevelUnlockedKey, 1))
            PlayerPrefs.SetInt(LevelUnlockedKey, Mathf.Min(level + 1, PuzzleCatalog.Count));
        PlayerPrefs.Save();
        return firstClear;
    }

    public static int TotalStars
    {
        get
        {
            int total = 0;
            // Kilidi acilmamis bolumde yildiz olamaz: 10.000 bolumu tek tek okumaya gerek yok.
            int last = Mathf.Min(PuzzleCatalog.Count, UnlockedLevel);
            for (int level = 1; level <= last; level++) total += LevelStars(level);
            return total;
        }
    }

    // 0 numarali gitar (MAPLE) herkeste acik gelir.
    public static bool IsGuitarOwned(int guitar) => guitar == 0 || PlayerPrefs.GetInt(GuitarOwnedPrefix + guitar, 0) == 1;

    public static void UnlockGuitar(int guitar)
    {
        PlayerPrefs.SetInt(GuitarOwnedPrefix + guitar, 1);
        PlayerPrefs.Save();
    }

    public static int SelectedGuitar
    {
        get => PlayerPrefs.GetInt(GuitarSelectedKey, 0);
        set
        {
            PlayerPrefs.SetInt(GuitarSelectedKey, value);
            PlayerPrefs.Save();
        }
    }
}
