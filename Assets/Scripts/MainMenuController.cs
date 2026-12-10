using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Main Menu buton fonksiyonlari. Butonlar Inspector'daki OnClick ile buraya bagli.
// Sahne gecisleri kisa bir gecikmeyle yapilir ki butonun punch animasyonu gorunsun.
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private PanelAnimator settingsPanel;
    [SerializeField] private RectTransform buttonGroup;
    [SerializeField] private TextMeshProUGUI bestText;
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private float clickDelay = 0.25f;

    private bool isLeaving;

    private void Start()
    {
        Time.timeScale = 1f; // oyundan Pause ile donulduyse diye
        if (settingsPanel != null) settingsPanel.HideInstant();
        PlayButtonsIntro();
        ShowBest();
    }

    private void ShowBest()
    {
        if (bestText == null) return;
        int best = GameManager.BestScore;
        bestText.gameObject.SetActive(best > 0);
        bestText.text = "BEST " + best;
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

    // Settings paneli: fade in + pop ile acilir, daha hizli kapanir (PanelAnimator).
    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.Open();
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.Hide();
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
