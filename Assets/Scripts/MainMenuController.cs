using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

// Main Menu buton fonksiyonlari. Butonlar Inspector'daki OnClick ile buraya bagli.
// Sahne gecisleri kisa bir gecikmeyle yapilir ki butonun punch animasyonu gorunsun.
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private RectTransform settingsWindow;
    [SerializeField] private RectTransform buttonGroup;
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private float clickDelay = 0.25f;

    private bool isLeaving;

    private void Start()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        PlayButtonsIntro();
    }

    // Juice: butonlar sirayla "pop" ederek ekrana gelir.
    private void PlayButtonsIntro()
    {
        if (buttonGroup == null) return;

        for (int i = 0; i < buttonGroup.childCount; i++)
        {
            Transform button = buttonGroup.GetChild(i);
            button.localScale = Vector3.zero;
            button.DOScale(1f, 0.4f)
                .SetEase(Ease.OutBack)
                .SetDelay(0.15f + i * 0.08f)
                .SetLink(button.gameObject);
        }
    }

    public void Play()
    {
        if (isLeaving) return;
        isLeaving = true;
        DOVirtual.DelayedCall(clickDelay, LoadGame, true);
    }

    private void LoadGame()
    {
        if (Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            SceneManager.LoadScene(gameSceneName);
            return;
        }

        Debug.LogWarning("Play: '" + gameSceneName + "' sahnesi Build Profiles listesinde yok.");
        isLeaving = false;
    }

    // Juice: Settings penceresi kucukten buyuyerek acilir.
    public void OpenSettings()
    {
        if (settingsPanel == null) return;
        settingsPanel.SetActive(true);

        if (settingsWindow == null) return;
        settingsWindow.DOKill();
        settingsWindow.localScale = Vector3.one * 0.8f;
        settingsWindow.DOScale(1f, 0.3f)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .SetLink(settingsWindow.gameObject);
    }

    public void CloseSettings()
    {
        if (settingsPanel == null) return;

        if (settingsWindow == null)
        {
            settingsPanel.SetActive(false);
            return;
        }

        settingsWindow.DOKill();
        settingsWindow.DOScale(0.8f, 0.15f)
            .SetEase(Ease.InBack)
            .SetUpdate(true)
            .SetLink(settingsWindow.gameObject)
            .OnComplete(() => settingsPanel.SetActive(false));
    }

    public void Quit()
    {
        if (isLeaving) return;
        isLeaving = true;
        DOVirtual.DelayedCall(clickDelay, QuitGame, true);
    }

    private void QuitGame()
    {
        Debug.Log("Quit");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
