using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Settings ekrani: ses seviyesi, muzik ac/kapa, grafik kalitesi. Ayarlar PlayerPrefs'e kaydedilir.
// Main Menu ve ileride Pause ekrani ayni scripti kullanir.
public class SettingsMenu : MonoBehaviour
{
    private const string VolumeKey = "MasterVolume";
    private const string MusicKey = "MusicOn";
    private const string QualityKey = "QualityLevel";

    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private AudioSource musicSource;

    private void Start()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 0.8f);
        bool musicOn = PlayerPrefs.GetInt(MusicKey, 1) == 1;
        int quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()),
                                  0, QualitySettings.names.Length - 1);

        ApplyVolume(volume);
        ApplyMusic(musicOn);
        QualitySettings.SetQualityLevel(quality);

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.SetValueWithoutNotify(volume);
            volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        if (musicToggle != null)
        {
            musicToggle.SetIsOnWithoutNotify(musicOn);
            musicToggle.onValueChanged.AddListener(OnMusicChanged);
        }

        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();
            qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
            qualityDropdown.SetValueWithoutNotify(quality);
            qualityDropdown.RefreshShownValue();
            qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
        }
    }

    private void OnVolumeChanged(float value)
    {
        ApplyVolume(value);
        PlayerPrefs.SetFloat(VolumeKey, value);
    }

    private void OnMusicChanged(bool isOn)
    {
        ApplyMusic(isOn);
        PlayerPrefs.SetInt(MusicKey, isOn ? 1 : 0);
    }

    private void OnQualityChanged(int index)
    {
        QualitySettings.SetQualityLevel(index);
        PlayerPrefs.SetInt(QualityKey, index);
    }

    private void ApplyVolume(float value)
    {
        AudioListener.volume = value;
    }

    private void ApplyMusic(bool isOn)
    {
        if (musicSource != null) musicSource.mute = !isOn;
    }
}
