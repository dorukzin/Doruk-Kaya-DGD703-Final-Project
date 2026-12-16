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
                     "box", "ice", "chain", "superpick", "firework", "smoke", "crate", "drum", "cable", "conveyor", "teleport",
                     MascotGuide.TabHome, MascotGuide.TabAdventure, MascotGuide.TabShop, MascotGuide.TabLeaderboard, MascotGuide.TabStory })
            PlayerPrefs.DeleteKey("GuideSeen_" + key);
        foreach (string s in new[] { "SpeakerRow", "Amp", "Pick", "SuperPick", "Firework", "Smoke" }) PlayerPrefs.DeleteKey("MadeSeen_" + s);
        PlayerPrefs.SetInt("MenuTour", 0);
        PlayerPrefs.DeleteKey("MenuTourGift");
        PlayerPrefs.Save();
        Debug.Log("LEAPLINE: tutorials reset");
    }

    // Yeni engel/guc bolumlerini denemek icin: siradaki bolumu o numaraya ayarlar.
    private static void JumpTo(int level)
    {
        PlayerPrefs.SetInt("PuzzleUnlocked", level);
        PlayerPrefs.Save();
        Debug.Log("LEAPLINE: current level set to " + level + " (test)");
    }

    [MenuItem("Tools/LEAPLINE/Jump To Level/60 Box")] private static void Jump60() => JumpTo(60);
    [MenuItem("Tools/LEAPLINE/Jump To Level/80 Ice")] private static void Jump80() => JumpTo(80);
    [MenuItem("Tools/LEAPLINE/Jump To Level/100 Chain")] private static void Jump100() => JumpTo(100);
    [MenuItem("Tools/LEAPLINE/Jump To Level/101 Super Pick")] private static void Jump101() => JumpTo(101);
    [MenuItem("Tools/LEAPLINE/Jump To Level/120 Firework")] private static void Jump120() => JumpTo(120);
    [MenuItem("Tools/LEAPLINE/Jump To Level/140 Smoke")] private static void Jump140() => JumpTo(140);
    [MenuItem("Tools/LEAPLINE/Jump To Level/160 Crate")] private static void Jump160() => JumpTo(160);
    [MenuItem("Tools/LEAPLINE/Jump To Level/200 Drum")] private static void Jump200() => JumpTo(200);
    [MenuItem("Tools/LEAPLINE/Jump To Level/250 Cable")] private static void Jump250() => JumpTo(250);
    [MenuItem("Tools/LEAPLINE/Jump To Level/300 Conveyor")] private static void Jump300() => JumpTo(300);
    [MenuItem("Tools/LEAPLINE/Jump To Level/350 Teleport")] private static void Jump350() => JumpTo(350);
    [MenuItem("Tools/LEAPLINE/Jump To Level/1000")] private static void Jump1000() => JumpTo(1000);

    // ---- Ekonomi / Sohret Yolu test araclari
    [MenuItem("Tools/LEAPLINE/Economy/Add 500 Gold Records (Test)")]
    private static void AddPlates() { GoldWallet.Add(500); Debug.Log("LEAPLINE: plates = " + GoldWallet.Plates); }

    [MenuItem("Tools/LEAPLINE/Economy/Add 3 Of Each Booster (Test)")]
    private static void AddBoosters() { foreach (var k in GoldRules.Boosters) Boosters.Add(k, 3); }

    [MenuItem("Tools/LEAPLINE/Economy/Add 1000 SP (Test)")]
    private static void AddSp() { Fame.AddSpForTest(1000); Debug.Log("LEAPLINE: SP = " + Fame.State.Sp); }

    [MenuItem("Tools/LEAPLINE/Economy/Season Clock +10 Days (Test)")]
    private static void SeasonForward() { Fame.AdvanceClockForTest(10f); Debug.Log("LEAPLINE: season " + Fame.Season + ", " + FameRoad.TimeLeft(Fame.Now)); }

    [MenuItem("Tools/LEAPLINE/Economy/Reset Season Clock (Test)")]
    private static void SeasonReset() { Fame.ResetClockForTest(); }

    [MenuItem("Tools/LEAPLINE/Economy/Unlock Superstar (Test)")]
    private static void Superstar() { Fame.UnlockSuperstar(); }

    [MenuItem("Tools/LEAPLINE/Economy/Reset Economy (Test)")]
    private static void ResetEconomy()
    {
        foreach (string k in new[] { "GoldPlates", "GoldPlatesGranted", "Fame_Season", "Fame_Sp", "Fame_Free", "Fame_Star", "Fame_Bonus", "Fame_Superstar", "FameClockOffsetDays" })
            PlayerPrefs.DeleteKey(k);
        foreach (var k in GoldRules.Boosters) PlayerPrefs.DeleteKey("Booster_" + k);
        PlayerPrefs.Save();
        Debug.Log("LEAPLINE: economy reset (100 gold records on next read)");
    }

    [MenuItem("Tools/LEAPLINE/Reset Level Progress (Test)")]
    private static void ResetLevelProgress()
    {
        PlayerPrefs.DeleteKey("PuzzleUnlocked");
        int last = Mathf.Min(PuzzleCatalog.Count, PlayerPrefs.GetInt("PuzzleUnlocked", 1) + 1);
        for (int i = 1; i <= last; i++) PlayerPrefs.DeleteKey("PuzzleStars_" + i);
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
