using UnityEngine;

// Muzik ve ses efektleri. Oyun acilir acilmaz kendini kurar ve sahneler arasinda yasar,
// bu yuzden hangi sahneden Play'e basilirsa basilsin ses calar.
// Muzik ve efekt sesi ayri ayarlanir (SettingsMenu): SetMusicVolume / SetSfxVolume, PlayerPrefs'te saklanir.
// Efektler kucuk bir kaynak havuzundan calar: her sesin kendi perdesi olur (tel notalari ust uste
// binince birbirinin perdesini bozmaz).
public class AudioManager : MonoBehaviour
{
    public const string MusicVolumeKey = "MusicVolume";
    public const string SfxVolumeKey = "SfxVolume";
    private const float MusicVolume = 0.4f;
    private float sfxVolume = 1f;
    // Ayni ses cok sik ust uste binmesin (hizli zincirler, bitis gosterisi): en az bu kadar gercek saniye arayla.
    private const float MinGap = 0.06f;
    private readonly System.Collections.Generic.Dictionary<Sfx, float> lastPlayed = new System.Collections.Generic.Dictionary<Sfx, float>();
    private const int Voices = 10;

    private static AudioManager instance;

    private AudioLibrary library;
    private AudioSource musicSource;
    private AudioSource actionSource;
    private bool actionOn;
    private float musicLevel = 1f;
    private AudioSource[] voices;
    private int nextVoice;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        library = Resources.Load<AudioLibrary>("AudioLibrary");

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicLevel = LoadMusicVolume();
        musicSource.volume = MusicVolume * musicLevel;
        actionSource = gameObject.AddComponent<AudioSource>();
        actionSource.loop = true;
        actionSource.playOnAwake = false;
        actionSource.volume = 0f;
        // Oyun sahnesi disinda hep sakin muzik; oyun sahnesinde GameManager karar verir.
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, _) => { if (scene.name != "Game") SetAdventureMusic(false); };
        sfxVolume = LoadSfxVolume();
        AudioListener.volume = 1f;

        voices = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
        }

        if (library != null && library.music != null)
        {
            musicSource.clip = library.music;
            musicSource.Play();
        }
    }

    public static void Play(Sfx sfx, float pitch = 1f, float volume = 1f)
    {
        if (instance == null || instance.library == null) return;
        AudioClip clip = instance.library.Get(sfx);
        if (clip == null) return;
        float now = Time.unscaledTime;
        if (sfx != Sfx.PianoNote && instance.lastPlayed.TryGetValue(sfx, out float last) && now - last < MinGap) return;
        instance.lastPlayed[sfx] = now;
        // Hizlandirilmis gosteride sesler daha kisik.
        if (Time.timeScale > 1.01f) volume *= 0.55f;

        AudioSource voice = instance.NextVoice();
        voice.clip = clip;
        voice.pitch = pitch;
        voice.volume = volume * instance.sfxVolume;
        voice.Play();
    }

    // Bos bir kaynak; hepsi caliyorsa en eskisi.
    private AudioSource NextVoice()
    {
        for (int i = 0; i < Voices; i++)
        {
            AudioSource voice = voices[(nextVoice + i) % Voices];
            if (voice.isPlaying) continue;
            nextVoice = (nextVoice + i + 1) % Voices;
            return voice;
        }
        AudioSource oldest = voices[nextVoice];
        nextVoice = (nextVoice + 1) % Voices;
        return oldest;
    }

    // Eski ayarlardan gecis: muzik kapaliysa 0, eski genel ses seviyesi efekt sesi olur.
    public static float LoadMusicVolume() =>
        PlayerPrefs.GetFloat(MusicVolumeKey, PlayerPrefs.GetInt("MusicOn", 1) == 0 ? 0f : 0.8f);

    public static float LoadSfxVolume() =>
        PlayerPrefs.GetFloat(SfxVolumeKey, PlayerPrefs.GetFloat("MasterVolume", 0.8f));

    public static void SetMusicVolume(float value)
    {
        if (instance == null) return;
        instance.musicLevel = Mathf.Clamp01(value);
        instance.musicSource.volume = instance.actionOn ? 0f : MusicVolume * instance.musicLevel;
        instance.actionSource.volume = instance.actionOn ? MusicVolume * instance.musicLevel : 0f;
    }

    // ADVENTURE kosusu: sakin gitar muzigi yerine hizli rock calar (yumusak gecisle).
    // Her sahne yuklenince sakin muzige doner; oyun sahnesi ADVENTURE'sa GameManager tekrar acar.
    public static void SetAdventureMusic(bool on)
    {
        if (instance == null || instance.library == null || instance.library.adventureMusic == null) return;
        if (instance.actionOn == on) return;
        instance.actionOn = on;
        instance.StopAllCoroutines();
        instance.StartCoroutine(instance.Crossfade(on));
    }

    private System.Collections.IEnumerator Crossfade(bool toAction)
    {
        AudioSource from = toAction ? musicSource : actionSource;
        AudioSource to = toAction ? actionSource : musicSource;
        if (toAction && actionSource.clip == null) actionSource.clip = library.adventureMusic;
        if (toAction) { actionSource.time = 0f; actionSource.Play(); }
        else if (!musicSource.isPlaying && musicSource.clip != null) musicSource.Play();
        float startFrom = from.volume;
        const float duration = 0.6f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = t / duration;
            float target = MusicVolume * musicLevel;
            from.volume = Mathf.Lerp(startFrom, 0f, k);
            to.volume = Mathf.Lerp(0f, target, k);
            yield return null;
        }
        from.volume = 0f;
        to.volume = MusicVolume * musicLevel;
        if (!toAction) actionSource.Stop();
    }

    public static void SetSfxVolume(float value)
    {
        if (instance != null) instance.sfxVolume = Mathf.Clamp01(value);
    }
}
