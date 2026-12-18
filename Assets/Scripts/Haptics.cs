using UnityEngine;

// Kisa titresim (telefon / tablet). Ayarlardan kapatilabilir; kayit PlayerPrefs "Vibration".
// Android'de 25 ms'lik hafif tik; iOS'ta sistemin tek titresimi (daha uzun oldugu icin sadece onemli anlarda).
public static class Haptics
{
    public const string PrefKey = "Vibration";

    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // Buton, eslestirme gibi hafif dokunuslar.
    public static void Tap() => Vibrate(25);

    // Carpma, kaybetme gibi guclu anlar.
    public static void Heavy() => Vibrate(70);

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject vibrator;

    // Hic cagrilmaz: Unity bu cagriyi gorunce manifeste VIBRATE iznini ekler.
    private static void KeepVibratePermission() => Handheld.Vibrate();

    private static void Vibrate(long ms)
    {
        if (!Enabled) return;
        try
        {
            if (vibrator == null)
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            vibrator?.Call("vibrate", ms);
        }
        catch (System.Exception) { /* titresim yoksa sessizce gec */ }
    }
#elif UNITY_IOS && !UNITY_EDITOR
    private static void Vibrate(long ms)
    {
        if (Enabled && ms >= 50) Handheld.Vibrate();
    }
#else
    private static void Vibrate(long ms) { }
#endif
}
