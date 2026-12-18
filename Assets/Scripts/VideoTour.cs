using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Teslim videosu icin otomatik tur (sadece editorde). Builds/Video/.tour dosyasi varsa Play'e basinca oyun
// brifteki sirayla kendi kendine gezer: Splash -> Menu -> Settings -> Menu -> Oyun -> Pause -> Resume -> Bitis -> Menu.
// Kaydi editor tarafi (Editor/LeaplineVideoTour) Unity Recorder ile alir. Oyuncunun kayitlari tur bitince geri yuklenir.
public class VideoTour : MonoBehaviour
{
    public const string Folder = "Builds/Video";
    public const string FlagFile = Folder + "/.tour";

    public static bool Active { get; private set; }

    // Editor bu olaylara baglanir: (dosya adi, genislik, yukseklik) ile kayit baslar / durur, tur bitince Play kapanir.
    public static event Action<string, int, int> RecordStart;
    public static event Action RecordStop;
    public static event Action Finished;

#if UNITY_EDITOR
    private readonly StringBuilder markers = new StringBuilder();
    private float clipStart;
    private SaveSnapshot saved;
    private int savedQuality;
    private string savedNotesDay;
    private int savedNotesEarned;
    private float savedMusic;
    private bool hadMusicKey;
    private bool restored;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        Active = File.Exists(FlagFile);
        if (!Active) return;
        var go = new GameObject("VideoTour");
        DontDestroyOnLoad(go);
        go.AddComponent<VideoTour>();
    }

    private void Start()
    {
        saved = SaveSnapshot.Capture(new UnityPrefStore(), PuzzleCatalog.Count);
        savedQuality = PlayerPrefs.GetInt("QualityLevel", QualitySettings.GetQualityLevel());
        savedNotesDay = PlayerPrefs.GetString("AdventureNotesDay", "");
        savedNotesEarned = PlayerPrefs.GetInt("AdventureNotesEarned", 0);
        hadMusicKey = PlayerPrefs.HasKey(AudioManager.MusicVolumeKey);
        savedMusic = AudioManager.LoadMusicVolume();

        // Videoda muzik acik olsun; ROKO'nun bir kerelik ipuclari ekrani kapatmasin (hepsi tur sonunda geri yuklenir).
        AudioManager.SetMusicVolume(1f);
        PlayerPrefs.SetFloat(AudioManager.MusicVolumeKey, 1f);
        foreach (string key in SaveSnapshot.GuideKeys) PlayerPrefs.SetInt("GuideSeen_" + key, 1);
        foreach (string special in new[] { "SpeakerRow", "Amp", "Pick", "SuperPick", "Firework", "Smoke" })
            PlayerPrefs.SetInt("MadeSeen_" + special, 1);
        StartCoroutine(Run());
    }

    private void OnDestroy() => Restore();

    private void Restore()
    {
        if (restored || saved == null) return;
        restored = true;
        GameManager.AutoPilot = false;
        saved.ApplyTo(new UnityPrefStore(), PuzzleCatalog.Count);
        PlayerPrefs.SetInt("QualityLevel", savedQuality);
        QualitySettings.SetQualityLevel(savedQuality);
        PlayerPrefs.SetString("AdventureNotesDay", savedNotesDay);
        PlayerPrefs.SetInt("AdventureNotesEarned", savedNotesEarned);
        if (hadMusicKey) PlayerPrefs.SetFloat(AudioManager.MusicVolumeKey, savedMusic);
        else PlayerPrefs.DeleteKey(AudioManager.MusicVolumeKey);
        AudioManager.SetMusicVolume(savedMusic);
        PlayerPrefs.Save();
        Active = false;
    }

    // ------------------------------------------------------------ TUR

    private IEnumerator Run()
    {
        yield return null;
        BeginClip("Tour_Portrait", 720, 1280);

        Mark("Splash");
        yield return WaitScene("MainMenu", 20f);
        yield return Wait(2.5f);

        Mark("Main Menu");
        var menu = FindFirstObjectByType<MainMenuController>();
        var pager = FindFirstObjectByType<MenuPager>();
        yield return Wait(1.5f);
        pager.GoTo(MainMenuController.PageAdventure);
        yield return Wait(2.2f);
        pager.GoTo(MainMenuController.PageShop);
        yield return Wait(2.8f);
        pager.GoTo(MainMenuController.PageSoon);
        yield return Wait(2.5f);
        pager.GoTo(MainMenuController.PageHome);
        yield return Wait(2f);

        Mark("Settings");
        menu.OpenSettings();
        yield return Wait(1.8f);
        ToggleSwitch vibration = FindActive<ToggleSwitch>("VibrationSwitch");
        if (vibration != null)
        {
            vibration.Set(false, true);
            yield return Wait(1f);
            vibration.Set(true, true);
            yield return Wait(1f);
        }
        Button quality = FindActive<Button>("QualityButton");
        if (quality != null)
        {
            quality.onClick.Invoke();
            yield return Wait(1.4f);
            quality.onClick.Invoke();
            yield return Wait(1.2f);
        }
        menu.CloseSettings();
        Mark("Back to Main Menu");
        yield return Wait(2f);

        // ---- REGULAR (match-3)
        Mark("Game Play: REGULAR");
        // Videoda tanidik bir bolum: 10. seviye (iki hedefli, ozel taslar cikiyor).
        var popup = FindFirstObjectByType<LevelPopup>(FindObjectsInactive.Include);
        popup.Show(10);
        yield return Wait(2.5f);
        popup.Play();
        yield return WaitScene("Puzzle", 10f);
        yield return Wait(3f);
        var puzzle = FindFirstObjectByType<PuzzleGameController>();
        for (int i = 0; i < 5; i++) yield return PuzzleMove(puzzle);

        Mark("Pause");
        puzzle.Pause();
        yield return Wait(2.2f);
        puzzle.OpenSettings();
        yield return Wait(2f);
        Button back = FindActive<Button>("BackButton");
        if (back != null) back.onClick.Invoke();
        yield return Wait(1.2f);
        Mark("Resume");
        puzzle.Resume();
        yield return Wait(1.2f);
        for (int i = 0; i < 3; i++) yield return PuzzleMove(puzzle);

        Mark("Win");
        yield return WaitUntil(() => puzzle.TourIdle, 6f);
        puzzle.DebugWin();
        yield return WaitUntil(() => FindActive<Transform>("ResultPanel") != null, 40f);
        yield return Wait(6f);

        Mark("Main Menu");
        puzzle.GoToMainMenu();
        yield return WaitScene("MainMenu", 10f);
        yield return Wait(3f);

        // ---- ADVENTURE (runner)
        Mark("Game Play: ADVENTURE");
        menu = FindFirstObjectByType<MainMenuController>();
        menu.SelectAdventure();
        yield return Wait(2.2f);
        GameManager.AutoPilot = true;
        menu.PlayAdventure();
        yield return WaitScene("Game", 10f);
        yield return Wait(26f);

        var game = FindFirstObjectByType<GameManager>();
        Mark("Pause");
        game.Pause();
        yield return Wait(2.5f);
        Mark("Resume");
        game.Resume();
        yield return Wait(9f);

        // Otopilot kapaninca top yerinde kalir, notalari kacirir ve canlar biter.
        Mark("Game Over");
        GameManager.AutoPilot = false;
        yield return WaitUntil(() => FindActive<Transform>("ResultPanel") != null, 30f);
        yield return Wait(6f);

        Mark("Restart");
        GameManager.AutoPilot = true;
        game.Restart();
        yield return Wait(1f);
        yield return WaitScene("Game", 10f);
        yield return Wait(8f);
        game = FindFirstObjectByType<GameManager>();
        game.Pause();
        yield return Wait(1.5f);
        Mark("Main Menu");
        GameManager.AutoPilot = false;
        game.GoToMainMenu();
        yield return WaitScene("MainMenu", 10f);
        yield return Wait(3.5f);
        EndClip();

        // ---- 4:3 (responsive kaniti)
        yield return Wait(0.5f);
        BeginClip("Tour_4x3", 960, 720);
        Mark("Responsive: 4:3");
        menu = FindFirstObjectByType<MainMenuController>();
        pager = FindFirstObjectByType<MenuPager>();
        yield return Wait(2.5f);
        menu.SelectRegular();
        yield return Wait(2f);
        pager.GoTo(MainMenuController.PageShop);
        yield return Wait(2.5f);
        pager.GoTo(MainMenuController.PageHome);
        yield return Wait(1.5f);
        menu.OpenSettings();
        yield return Wait(2.5f);
        menu.CloseSettings();
        yield return Wait(1.5f);
        EndClip();

        Restore();
        File.WriteAllText(Path.Combine(Folder, "markers.txt"), markers.ToString());
        Finished?.Invoke();
    }

    private IEnumerator PuzzleMove(PuzzleGameController puzzle)
    {
        yield return WaitUntil(() => puzzle.TourIdle, 6f);
        yield return Wait(0.6f);
        puzzle.TourMove();
        yield return Wait(1.2f);
    }

    // ------------------------------------------------------------ YARDIMCILAR

    private void BeginClip(string file, int width, int height)
    {
        clipStart = Time.unscaledTime;
        markers.AppendLine("clip " + file);
        RecordStart?.Invoke(file, width, height);
    }

    private void EndClip() => RecordStop?.Invoke();

    private void Mark(string label)
    {
        markers.AppendLine((Time.unscaledTime - clipStart).ToString("0.00", CultureInfo.InvariantCulture) + " " + label);
    }

    // Oyun zamani kayitla ayni saati kullanir (Recorder sabit kare hizinda calisir).
    private static IEnumerator Wait(float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end) yield return null;
    }

    private static IEnumerator WaitScene(string scene, float timeout)
    {
        float end = Time.unscaledTime + timeout;
        while (SceneManager.GetActiveScene().name != scene && Time.unscaledTime < end) yield return null;
        yield return null;
    }

    private static IEnumerator WaitUntil(Func<bool> done, float timeout)
    {
        float end = Time.unscaledTime + timeout;
        while (!done() && Time.unscaledTime < end) yield return null;
    }

    private static T FindActive<T>(string name) where T : Component
    {
        foreach (T item in FindObjectsByType<T>(FindObjectsSortMode.None))
            if (item.name == name && item.gameObject.activeInHierarchy) return item;
        return null;
    }
#endif
}
