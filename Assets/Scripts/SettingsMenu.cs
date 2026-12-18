using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Settings ekrani: muzik sesi, efekt sesi, titresim, grafik kalitesi, dil (Ingilizce / Turkce). Ayarlar PlayerPrefs'e kaydedilir.
// Main Menu ve Pause ekrani ayni scripti kullanir.
public class SettingsMenu : MonoBehaviour
{
    private const string QualityKey = "QualityLevel";

    // Muzik ve efekt: ac/kapa dugmeleri (tik kutusu ya da kaydirici yerine). Grafik: dokundukca sirayla degisen buton.
    [SerializeField] private ToggleSwitch musicSwitch;
    [SerializeField] private ToggleSwitch sfxSwitch;
    [SerializeField] private ToggleSwitch vibrationSwitch;
    [SerializeField] private Button qualityButton;
    [SerializeField] private TMP_Text qualityText;
    [SerializeField] private Button languageButton;
    [SerializeField] private TMP_Text languageText;

    private int quality;

    private void Start()
    {
        float music = AudioManager.LoadMusicVolume();
        float sfx = AudioManager.LoadSfxVolume();
        quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()),
                              0, QualitySettings.names.Length - 1);

        AudioManager.SetMusicVolume(music);
        AudioManager.SetSfxVolume(sfx);
        QualitySettings.SetQualityLevel(quality);

        if (musicSwitch != null)
        {
            musicSwitch.Set(music > 0.01f, false);
            musicSwitch.Changed += OnMusicChanged;
        }
        if (sfxSwitch != null)
        {
            sfxSwitch.Set(sfx > 0.01f, false);
            sfxSwitch.Changed += OnSfxChanged;
        }
        if (vibrationSwitch != null)
        {
            vibrationSwitch.Set(Haptics.Enabled, false);
            vibrationSwitch.Changed += on => Haptics.Enabled = on; // acinca ToggleSwitch zaten titrer
        }
        if (qualityButton != null) qualityButton.onClick.AddListener(OnQualityClicked);
        ShowQuality();

        if (languageButton != null) languageButton.onClick.AddListener(OnLanguageClicked);
        ShowLanguage();
    }

    private void OnLanguageClicked()
    {
        Loc.Set(Loc.Current == Language.English ? Language.Turkish : Language.English);
        ShowLanguage();
        // Ana menude her yazi yeni dille yeniden kurulsun (sayilar, kartlar, harita etiketleri).
        if (SceneManager.GetActiveScene().name == "MainMenu") SceneManager.LoadScene("MainMenu");
    }

    private void ShowLanguage()
    {
        if (languageText != null) languageText.text = Loc.Current == Language.Turkish ? "T\u00DCRK\u00C7E" : "ENGLISH";
    }

    private void OnMusicChanged(bool on)
    {
        float value = on ? 1f : 0f;
        AudioManager.SetMusicVolume(value);
        PlayerPrefs.SetFloat(AudioManager.MusicVolumeKey, value);
    }

    private void OnSfxChanged(bool on)
    {
        float value = on ? 1f : 0f;
        AudioManager.SetSfxVolume(value);
        PlayerPrefs.SetFloat(AudioManager.SfxVolumeKey, value);
    }

    private void OnQualityClicked()
    {
        quality = (quality + 1) % Mathf.Max(1, QualitySettings.names.Length);
        QualitySettings.SetQualityLevel(quality);
        PlayerPrefs.SetInt(QualityKey, quality);
        AudioManager.Play(Sfx.Click, 1f, 0.6f);
        ShowQuality();
    }

    private void ShowQuality()
    {
        if (qualityText == null || QualitySettings.names.Length == 0) return;
        qualityText.text = Loc.T(QualitySettings.names[quality].ToUpperInvariant());
    }
}
