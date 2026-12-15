using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Gelistirme icin kucuk test araclari (sadece editorde).
public static class LeaplineTestTools
{
    private const string AutoPilotMenu = "Tools/LEAPLINE/Toggle Autopilot (Test)";

    // Oyun sahnesinde top kendi kendine oynar: bolum hedeflerini, yildizlari ve sonuc ekranini hizlica denemek icin.
    [MenuItem(AutoPilotMenu)]
    private static void ToggleAutoPilot()
    {
        GameManager.AutoPilot = !GameManager.AutoPilot;
    }

    [MenuItem(AutoPilotMenu, true)]
    private static bool ToggleAutoPilotValidate()
    {
        Menu.SetChecked(AutoPilotMenu, GameManager.AutoPilot);
        return true;
    }

    // Butun bolumleri acar (PlayerPrefs). Test bitince Tools > LEAPLINE > Reset Level Progress ile geri alinir.
    [MenuItem("Tools/LEAPLINE/Unlock All Levels (Test)")]
    private static void UnlockAllLevels()
    {
        PlayerPrefs.SetInt("PuzzleUnlocked", PuzzleCatalog.Count);
        PlayerPrefs.Save();
        Debug.Log("LEAPLINE: all levels unlocked (test)");
    }

    // Butun ogreticiler (ROKO anlatimlari, ilk acilis turu, "ilk kez yaptin" ipuclari) yeniden gorunsun.
    [MenuItem("Tools/LEAPLINE/Reset Tutorials (Test)")]
    private static void ResetTutorials()
    {
        foreach (string key in new[] { MascotGuide.BasicsKey, "speaker", "amp", "pick", "curtain",
                     MascotGuide.TabHome, MascotGuide.TabAdventure, MascotGuide.TabShop, MascotGuide.TabLeaderboard, MascotGuide.TabStory })
            PlayerPrefs.DeleteKey("GuideSeen_" + key);
        foreach (string s in new[] { "SpeakerRow", "Amp", "Pick" }) PlayerPrefs.DeleteKey("MadeSeen_" + s);
        PlayerPrefs.SetInt("MenuTour", 0);
        PlayerPrefs.DeleteKey("MenuTourGift");
        PlayerPrefs.Save();
        Debug.Log("LEAPLINE: tutorials reset");
    }

    [MenuItem("Tools/LEAPLINE/Reset Level Progress (Test)")]
    private static void ResetLevelProgress()
    {
        PlayerPrefs.DeleteKey("PuzzleUnlocked");
        for (int i = 1; i <= PuzzleCatalog.Count; i++) PlayerPrefs.DeleteKey("PuzzleStars_" + i);
        PlayerPrefs.Save();
        Debug.Log("LEAPLINE: level progress reset");
    }

    [MenuItem("Tools/LEAPLINE/Lives/Empty (Test)")]
    private static void EmptyLives()
    {
        Lives.EmptyForTest();
        Debug.Log("LEAPLINE: lives emptied (test)");
    }

    [MenuItem("Tools/LEAPLINE/Lives/Refill (Test)")]
    private static void RefillLives()
    {
        Lives.RefillAll();
        Debug.Log("LEAPLINE: lives refilled (test)");
    }

    [MenuItem("Tools/LEAPLINE/Puzzle/Win Now (Test)")]
    private static void PuzzleWin()
    {
        var c = Object.FindFirstObjectByType<PuzzleGameController>();
        if (c != null) c.DebugWin();
    }

    [MenuItem("Tools/LEAPLINE/Puzzle/Last Move (Test)")]
    private static void PuzzleLastMove()
    {
        var c = Object.FindFirstObjectByType<PuzzleGameController>();
        if (c != null) c.DebugLastMove();
    }

    [MenuItem("Tools/LEAPLINE/Toggle Language (Test)")]
    private static void ToggleLanguage()
    {
        Loc.Set(Loc.Current == Language.English ? Language.Turkish : Language.English);
        Debug.Log("LEAPLINE: language " + Loc.Current);
    }

    // Play modunda istenen eslestirme bolumunu dogrudan acar.

    [MenuItem("Tools/LEAPLINE/Jump To Level (Play Mode)/01 First Chords")] private static void Jump01() => Jump(1);
    [MenuItem("Tools/LEAPLINE/Jump To Level (Play Mode)/02 Pick")] private static void Jump02() => Jump(2);
    [MenuItem("Tools/LEAPLINE/Jump To Level (Play Mode)/03 Speaker")] private static void Jump03() => Jump(3);
    [MenuItem("Tools/LEAPLINE/Jump To Level (Play Mode)/07 Amp")] private static void Jump07() => Jump(7);
    [MenuItem("Tools/LEAPLINE/Jump To Level (Play Mode)/12 Curtain")] private static void Jump12() => Jump(12);
    [MenuItem("Tools/LEAPLINE/Jump To Level (Play Mode)/16 Shaped Board")] private static void Jump16() => Jump(16);
    [MenuItem("Tools/LEAPLINE/Jump To Level (Play Mode)/20 Double Curtain")] private static void Jump20() => Jump(20);
    [MenuItem("Tools/LEAPLINE/Jump To Level (Play Mode)/50 Last")] private static void Jump50() => Jump(50);

    private static void Jump(int level)
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogWarning("LEAPLINE: enter Play mode first");
            return;
        }
        GameSession.StartLevel(level);
        Time.timeScale = 1f;
        SceneManager.LoadScene("Puzzle");
    }
}
