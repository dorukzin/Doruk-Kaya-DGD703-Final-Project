using UnityEngine;

// Kalici oyuncu verisi (PlayerPrefs): en iyi skor, kivilcim kasasi, acilan toplar ve secili top.
public static class PlayerData
{
    private const string BestKey = "BestScore";
    private const string SparksKey = "Sparks";
    private const string SelectedKey = "SkinSelected";
    private const string OwnedPrefix = "SkinOwned_";

    public static int BestScore
    {
        get => PlayerPrefs.GetInt(BestKey, 0);
        set
        {
            PlayerPrefs.SetInt(BestKey, value);
            PlayerPrefs.Save();
        }
    }

    // Kasadaki kivilcim (magazada harcanir).
    public static int Sparks => PlayerPrefs.GetInt(SparksKey, 0);

    public static void AddSparks(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(SparksKey, Sparks + amount);
        PlayerPrefs.Save();
    }

    public static bool TrySpend(int amount)
    {
        if (Sparks < amount) return false;
        PlayerPrefs.SetInt(SparksKey, Sparks - amount);
        PlayerPrefs.Save();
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
}
