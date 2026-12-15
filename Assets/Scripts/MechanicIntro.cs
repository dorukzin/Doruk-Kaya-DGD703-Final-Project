using System;

// Yeni mekanik tanitimi icin kanca. Bolumun "intro" anahtari (speaker, amp, pick, curtain) gelir.
// Simdilik bos: karakter (maskot) isi bunu dolduracak (ekran kararir, karakter gelip anlatir, kosup gider).
public static class MechanicIntro
{
    public static Action<string, Action> Handler;

    public static void Show(string key, Action done)
    {
        if (string.IsNullOrEmpty(key) || Handler == null)
        {
            done?.Invoke();
            return;
        }
        Handler(key, done);
    }
}
