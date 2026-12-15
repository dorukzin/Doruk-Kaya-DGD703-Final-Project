using System;
using System.Collections.Generic;
using UnityEngine;

public enum Language
{
    English,
    Turkish
}

// Basit dil sistemi. Anahtar = oyundaki Ingilizce yazinin kendisi; Resources/Strings.txt ona
// Turkce karsiligini verir ("PLAY = OYNA"). Ceviri yoksa Ingilizce yazi aynen kalir.
// Bicimli yazilar {0}, {1} kullanir: Loc.F("LEVEL {0}", 5).
public static class Loc
{
    private const string LanguageKey = "Language";

    private static Dictionary<string, string> turkish;
    private static Language? current;

    public static event Action Changed;

    public static Language Current
    {
        get
        {
            if (current == null)
            {
                int saved = PlayerPrefs.GetInt(LanguageKey, -1);
                current = saved >= 0 ? (Language)saved
                    : Application.systemLanguage == SystemLanguage.Turkish ? Language.Turkish : Language.English;
            }
            return current.Value;
        }
    }

    public static bool HasChosen => PlayerPrefs.HasKey(LanguageKey);

    public static void Set(Language language)
    {
        PlayerPrefs.SetInt(LanguageKey, (int)language);
        PlayerPrefs.Save();
        if (current == language) return;
        current = language;
        Changed?.Invoke();
    }

    // Testler icin: kaydetmeden dil degistirir / kayitli dile doner.
    public static void UseForTest(Language language) => current = language;
    public static void ResetForTest() => current = null;

    public static string T(string english)
    {
        if (string.IsNullOrEmpty(english) || Current == Language.English) return english;
        Load();
        return turkish.TryGetValue(english, out string value) ? value : english;
    }

    public static string F(string english, params object[] args)
    {
        return string.Format(T(english), args);
    }

    public static bool Has(string english)
    {
        Load();
        return !string.IsNullOrEmpty(english) && turkish.ContainsKey(english);
    }

    private static void Load()
    {
        if (turkish != null) return;
        turkish = new Dictionary<string, string>();
        var asset = Resources.Load<TextAsset>("Strings");
        if (asset == null) return;
        foreach (string raw in asset.text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith("#")) continue;
            int split = line.LastIndexOf(" = ", StringComparison.Ordinal); // anahtarda "=" olabilir, Turkcede yok
            if (split <= 0) continue;
            string key = line.Substring(0, split).Trim().Replace("\\n", "\n");
            string value = line.Substring(split + 3).Trim().Replace("\\n", "\n");
            turkish[key] = value;
        }
    }

#if UNITY_EDITOR
    // Play Mode'a domain reload kapaliyken girilirse eski dil kalmasin.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        turkish = null;
        current = null;
        Changed = null;
    }
#endif
}
