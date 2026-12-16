// Android geri tusu kurallari (saf, testli). BackKey bunlari kullanir.
public static class BackKeyRules
{
    // Ana sayfada ikinci basis bu kadar saniye icinde gelirse oyundan cikilir.
    public const float QuitWindow = 2f;
    public const float NeverPressed = -1000f;

    // Acik pencerede geri tusunun basacagi buton: kapat (X), geri, devam.
    public static bool IsCloseButton(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        return name.EndsWith("CloseButton") || name == "BackButton" || name == "ResumeButton";
    }

    public static bool ShouldQuit(float lastPress, float now) => now - lastPress <= QuitWindow;
}
