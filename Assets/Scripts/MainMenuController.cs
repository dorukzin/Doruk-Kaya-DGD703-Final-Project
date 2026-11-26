using UnityEngine;
using UnityEngine.SceneManagement;

// Main Menu buton fonksiyonlari. Butonlar Inspector'daki OnClick ile buraya bagli.
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;

    [Tooltip("Bos birakilirsa Build Profiles listesindeki bir sonraki sahne yuklenir.")]
    [SerializeField] private string gameSceneName = "";

    private void Start()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void Play()
    {
        if (!string.IsNullOrEmpty(gameSceneName) && Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            SceneManager.LoadScene(gameSceneName);
            return;
        }

        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next < SceneManager.sceneCountInBuildSettings)
            SceneManager.LoadScene(next);
        else
            Debug.Log("Play: Build Profiles'ta yuklenecek oyun sahnesi yok.");
    }

    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void Quit()
    {
        Debug.Log("Quit");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
