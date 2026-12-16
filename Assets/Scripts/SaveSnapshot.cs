using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Kayit deposu: oyunda PlayerPrefs, testlerde bellekteki sozluk.
public interface IPrefStore
{
    bool HasKey(string key);
    int GetInt(string key);
    string GetString(string key);
    void SetInt(string key, int value);
    void SetString(string key, string value);
    void DeleteKey(string key);
}

// Oyuncunun ilerlemesinin bulut kopyasi (saf, testli). Sadece oyun ilerlemesi girer:
// ses, grafik ve dil gibi cihaz ayarlari telefonda kalir.
// Metin bicimi: ilk satir "RIFFSAVE1", sonra "i<TAB>anahtar<TAB>sayi", "s<TAB>anahtar<TAB>yazi" ve
// "p<TAB>yildizlar" (1. bolumden baslayarak her bolumun yildizi tek rakam).
public sealed class SaveSnapshot
{
    private const string Header = "RIFFSAVE1";
    private const string UnlockedKey = "PuzzleUnlocked";
    private const string StarsPrefix = "PuzzleStars_";
    private const string PlatesKey = "GoldPlates";
    private const int OwnedSlots = 64;

    // ROKO'nun anlattigi ogretici anahtarlari (MascotGuide). Gorulduyse bir daha cikmasin.
    public static readonly string[] GuideKeys =
    {
        "basics", "speaker", "amp", "pick", "curtain", "box", "ice", "chain", "superpick", "firework", "smoke",
        "crate", "drum", "cable", "conveyor", "teleport",
        "tab_home", "tab_adventure", "tab_shop", "tab_leaderboard", "tab_story"
    };

    private static readonly string[] FixedInts =
    {
        "BestScore", "Sparks", "SkinSelected", "GuitarSelected", UnlockedKey, PlatesKey, "GoldPlatesGranted",
        "LivesCount", "MenuTour", "MenuTourGift",
        "Fame_Season", "Fame_Sp", "Fame_Bonus", "Fame_Superstar",
        "AdLevelsSinceAd", "AdLifeUsed"
    };

    private static readonly string[] FixedStrings =
    {
        "LivesRefillStart", "LivesUnlimitedUntil", "Fame_Free", "Fame_Star", "AdLifeDay"
    };

    private static HashSet<string> intKeys;
    private static HashSet<string> stringKeys;

    private readonly Dictionary<string, int> ints = new Dictionary<string, int>();
    private readonly Dictionary<string, string> strings = new Dictionary<string, string>();
    private string stars = "";

    // Ozet (hesap ekraninda "Seviye 12, 340 plak" gibi gosterilir).
    public int UnlockedLevel => ints.TryGetValue(UnlockedKey, out int v) ? Math.Max(1, v) : 1;
    public int Plates => ints.TryGetValue(PlatesKey, out int v) ? v : 0;

    private static HashSet<string> IntKeys
    {
        get
        {
            if (intKeys != null) return intKeys;
            var keys = new HashSet<string>(FixedInts);
            for (int i = 0; i < OwnedSlots; i++)
            {
                keys.Add("SkinOwned_" + i);
                keys.Add("GuitarOwned_" + i);
            }
            for (int act = 0; act <= StoryBook.ActCount + 4; act++)
            {
                keys.Add("StageStars_" + act);
                keys.Add("StoryRead_" + act);
            }
            foreach (string kind in Enum.GetNames(typeof(RewardKind))) keys.Add("Booster_" + kind);
            foreach (string key in GuideKeys) keys.Add("GuideSeen_" + key);
            foreach (string special in Enum.GetNames(typeof(Special)))
                if (special != nameof(Special.None) && special != nameof(Special.SpeakerColumn)) keys.Add("MadeSeen_" + special);
            intKeys = keys;
            return keys;
        }
    }

    private static HashSet<string> StringKeys => stringKeys ??= new HashSet<string>(FixedStrings);

    public static SaveSnapshot Capture(IPrefStore store, int maxLevel)
    {
        var snap = new SaveSnapshot();
        foreach (string key in IntKeys)
            if (store.HasKey(key)) snap.ints[key] = store.GetInt(key);
        foreach (string key in StringKeys)
            if (store.HasKey(key)) snap.strings[key] = Clean(store.GetString(key));

        int last = Math.Min(maxLevel, Math.Max(1, store.GetInt(UnlockedKey)));
        var digits = new StringBuilder(last);
        for (int level = 1; level <= last; level++)
            digits.Append((char)('0' + Math.Max(0, Math.Min(9, store.GetInt(StarsPrefix + level)))));
        snap.stars = digits.ToString().TrimEnd('0');
        return snap;
    }

    // Telefondaki ilerlemeyi bu kopyayla degistirir. Kopyada olmayan ilerleme silinir.
    public void ApplyTo(IPrefStore store, int maxLevel)
    {
        int oldLast = Math.Min(maxLevel, Math.Max(1, store.GetInt(UnlockedKey)));
        for (int level = 1; level <= Math.Max(oldLast, Math.Min(maxLevel, stars.Length)); level++)
            store.DeleteKey(StarsPrefix + level);

        foreach (string key in IntKeys)
        {
            if (ints.TryGetValue(key, out int value)) store.SetInt(key, value);
            else store.DeleteKey(key);
        }
        foreach (string key in StringKeys)
        {
            if (strings.TryGetValue(key, out string value)) store.SetString(key, value);
            else store.DeleteKey(key);
        }
        for (int i = 0; i < stars.Length && i < maxLevel; i++)
            if (stars[i] != '0') store.SetInt(StarsPrefix + (i + 1), stars[i] - '0');
    }

    public string Serialize()
    {
        var sb = new StringBuilder(Header);
        foreach (KeyValuePair<string, int> pair in ints)
            sb.Append("\ni\t").Append(pair.Key).Append('\t').Append(pair.Value.ToString(CultureInfo.InvariantCulture));
        foreach (KeyValuePair<string, string> pair in strings)
            sb.Append("\ns\t").Append(pair.Key).Append('\t').Append(pair.Value);
        sb.Append("\np\t").Append(stars);
        return sb.ToString();
    }

    // Bozuk ya da baska surumden metin gelirse null.
    public static SaveSnapshot Parse(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        string[] lines = text.Replace("\r", "").Split('\n');
        if (lines[0] != Header) return null;

        var snap = new SaveSnapshot();
        for (int i = 1; i < lines.Length; i++)
        {
            string[] parts = lines[i].Split('\t');
            if (parts.Length == 2 && parts[0] == "p")
            {
                foreach (char c in parts[1]) if (c < '0' || c > '9') return null;
                snap.stars = parts[1];
                continue;
            }
            if (parts.Length != 3) continue;
            if (parts[0] == "i" && IntKeys.Contains(parts[1]) &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                snap.ints[parts[1]] = value;
            else if (parts[0] == "s" && StringKeys.Contains(parts[1]))
                snap.strings[parts[1]] = parts[2];
        }
        return snap;
    }

    private static string Clean(string value) => (value ?? "").Replace("\t", " ").Replace("\n", " ").Replace("\r", " ");
}
