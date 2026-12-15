// Menuden oyuna gecerken hangi modun (ve REGULAR'da hangi bolumun) oynanacagini tasir.
// Statik alanlar sahne degisince silinmez. Game sahnesi dogrudan acilirsa ADVENTURE oynanir.
public enum GameMode
{
    Adventure,
    Regular
}

public static class GameSession
{
    public static GameMode Mode = GameMode.Adventure;

    // REGULAR'da oynanan bolum (1'den baslar).
    public static int Level = 1;

    // Sahne sovunda (hikaye perdesi) oynanan perde (0'dan baslar).
    public static int StageAct = 0;

    // Eski kosu bolumleri artik kullanilmiyor: Game sahnesi her zaman MACERA oynar.
    public static LevelData CurrentLevel => null;

    public static PuzzleLevel CurrentPuzzle => PuzzleCatalog.Get(Level);

    public static void StartAdventure()
    {
        Mode = GameMode.Adventure;
    }

    public static void StartLevel(int level)
    {
        Mode = GameMode.Regular;
        Level = UnityEngine.Mathf.Clamp(level, 1, PuzzleCatalog.Count);
    }
}
