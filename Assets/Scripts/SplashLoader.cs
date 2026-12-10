using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Splash: logo buyuyerek gelir, yukleme cubugu dolar, logo punch yapar, Main Menu acilir.
public class SplashLoader : MonoBehaviour
{
    [SerializeField] private Image loadingFill;
    [SerializeField] private RectTransform logo;
    [SerializeField] private string nextSceneName = "MainMenu";
    [SerializeField] private float fillDuration = 1.6f;

    private void Start()
    {
        if (logo != null)
        {
            logo.localScale = Vector3.one * 0.6f;
            logo.DOScale(1f, 0.6f).SetEase(Ease.OutBack).SetLink(logo.gameObject);
        }

        Sequence sequence = DOTween.Sequence().SetLink(gameObject);
        sequence.AppendInterval(0.3f);

        if (loadingFill != null)
        {
            loadingFill.fillAmount = 0f;
            sequence.Append(DOTween.To(() => loadingFill.fillAmount, value => loadingFill.fillAmount = value, 1f, fillDuration)
                .SetEase(Ease.InOutQuad));
        }

        if (logo != null)
            sequence.Append(logo.DOPunchScale(Vector3.one * 0.15f, 0.35f, 8, 0.8f));

        sequence.AppendInterval(0.2f);
        sequence.OnComplete(LoadNextScene);
    }

    private void LoadNextScene()
    {
        SceneManager.LoadScene(nextSceneName);
    }
}
