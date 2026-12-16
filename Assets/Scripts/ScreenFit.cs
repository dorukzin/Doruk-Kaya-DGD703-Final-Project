// Ekran sekline gore arayuz olcegi (saf, testli).
// Tasarim 1080x1920 (9:16). Telefon bundan uzunsa genislige oturur (alt-ustte yer artar);
// iPad gibi bundan genisse yukseklige oturur (yanlarda yer artar). Boylece tasarim hicbir ekranda sikismaz.
public static class ScreenFit
{
    public const float Width = 1080f;
    public const float Height = 1920f;

    // CanvasScaler.matchWidthOrHeight: 0 = genislige, 1 = yukseklige otur.
    public static float Match(int screenWidth, int screenHeight)
    {
        if (screenWidth <= 0 || screenHeight <= 0) return 0f;
        return (float)screenWidth / screenHeight > Width / Height ? 1f : 0f;
    }

    // Bir arayuz birimi kac piksel.
    public static float Scale(int screenWidth, int screenHeight)
    {
        if (screenWidth <= 0 || screenHeight <= 0) return 1f;
        float byWidth = screenWidth / Width;
        float byHeight = screenHeight / Height;
        return byWidth < byHeight ? byWidth : byHeight;
    }
}
