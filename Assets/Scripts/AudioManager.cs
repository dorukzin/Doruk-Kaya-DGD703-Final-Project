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
        musicSource.volume = MusicVolume * LoadMusicVolume();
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
        if (instance != null) instance.musicSource.volume = MusicVolume * Mathf.Clamp01(value);
    }

    public static void SetSfxVolume(float value)
    {
        if (instance != null) instance.sfxVolume = Mathf.Clamp01(value);
    }
}
