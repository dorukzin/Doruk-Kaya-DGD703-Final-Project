using UnityEngine;

// Muzik ve ses efektleri. Oyun acilir acilmaz kendini kurar ve sahneler arasinda yasar,
// bu yuzden hangi sahneden Play'e basilirsa basilsin ses calar.
// Ses seviyesi AudioListener.volume ile (SettingsMenu), muzik ac/kapa SetMusicOn ile ayarlanir.
public class AudioManager : MonoBehaviour
{
    private const string MusicKey = "MusicOn";
    private const float MusicVolume = 0.45f;

    private static AudioManager instance;

    private AudioLibrary library;
    private AudioSource musicSource;
    private AudioSource sfxSource;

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
        musicSource.volume = MusicVolume;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        if (library != null && library.music != null)
        {
            musicSource.clip = library.music;
            musicSource.mute = PlayerPrefs.GetInt(MusicKey, 1) == 0;
            musicSource.Play();
        }
    }

    public static void Play(Sfx sfx, float pitch = 1f, float volume = 1f)
    {
        if (instance == null || instance.library == null) return;
        AudioClip clip = instance.library.Get(sfx);
        if (clip == null) return;

        // PlayOneShot pitch'i kaynaktan alir; ust uste binen seslerde son pitch gecerli olur, bu oyun icin yeterli.
        instance.sfxSource.pitch = pitch;
        instance.sfxSource.PlayOneShot(clip, volume);
    }

    public static void SetMusicOn(bool isOn)
    {
        if (instance != null) instance.musicSource.mute = !isOn;
    }
}
