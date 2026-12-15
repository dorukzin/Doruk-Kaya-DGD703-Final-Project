using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Settings ekrani: muzik sesi, efekt sesi, grafik kalitesi, dil (Ingilizce / Turkce). Ayarlar PlayerPrefs'e kaydedilir.
// Main Menu ve Pause ekrani ayni scripti kullanir.
public class SettingsMenu : MonoBehaviour
{
    private const string QualityKey = "QualityLevel";

    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private Button languageButton;
    [SerializeField] private TMP_Text languageText;

    private void Start()
    {
        float music = AudioManager.LoadMusicVolume();
        float sfx = AudioManager.LoadSfxVolume();
        int quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()),
                                  0, QualitySettings.names.Length - 1);

        AudioManager.SetMusicVolume(music);
        AudioManager.SetSfxVolume(sfx);
        QualitySettings.SetQualityLevel(quality);

        SetupSlider(musicSlider, music, OnMusicChanged);
        SetupSlider(sfxSlider, sfx, OnSfxChanged);

        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();
            qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
            qualityDropdown.SetValueWithoutNotify(quality);
            qualityDropdown.RefreshShownValue();
            qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
        }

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

    private static void SetupSlider(Slider slider, float value, UnityEngine.Events.UnityAction<float> onChanged)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(onChanged);
    }

    private void OnMusicChanged(float value)
    {
        AudioManager.SetMusicVolume(value);
        PlayerPrefs.SetFloat(AudioManager.MusicVolumeKey, value);
    }

    private void OnSfxChanged(float value)
    {
        AudioManager.SetSfxVolume(value);
        PlayerPrefs.SetFloat(AudioManager.SfxVolumeKey, value);
        AudioManager.Play(Sfx.Click, 1f, 0.6f);
    }

    private void OnQualityChanged(int index)
    {
        QualitySettings.SetQualityLevel(index);
        PlayerPrefs.SetInt(QualityKey, index);
    }

}
