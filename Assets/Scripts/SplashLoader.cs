using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Splash: logo buyuyerek ve belirerek gelir, yukleme cubugu dolar, logo punch yapar,
// ekran kararir (fade out) ve Main Menu kendiliginden acilir.
public class SplashLoader : MonoBehaviour
{
    [SerializeField] private Image loadingFill;
    [SerializeField] private RectTransform logo;
    [SerializeField] private CanvasGroup screenGroup;
    [SerializeField] private string nextSceneName = "MainMenu";
    [SerializeField] private float fillDuration = 1.6f;
    [SerializeField] private float fadeOutDuration = 0.4f;

    private void Start()
    {
        if (logo != null)
        {
            CanvasGroup logoGroup = GetOrAddCanvasGroup(logo.gameObject);
            logoGroup.alpha = 0f;
            DOTween.To(() => logoGroup.alpha, value => logoGroup.alpha = value, 1f, 0.5f)
                .SetLink(logo.gameObject);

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

        // "Done" tepkisi: cubuk dolunca logo ve cubuk punch yapar.
        if (logo != null)
            sequence.Append(logo.DOPunchScale(Vector3.one * 0.15f, 0.35f, 8, 0.8f));
        if (loadingFill != null)
            sequence.Join(loadingFill.rectTransform.parent.DOPunchScale(new Vector3(0.08f, 0.4f, 0f), 0.35f, 8, 0.8f));

        sequence.AppendInterval(0.15f);

        if (screenGroup != null)
            sequence.Append(DOTween.To(() => screenGroup.alpha, value => screenGroup.alpha = value, 0f, fadeOutDuration)
                .SetEase(Ease.InQuad));

        sequence.OnComplete(LoadNextScene);
    }

    private static CanvasGroup GetOrAddCanvasGroup(GameObject target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group == null) group = target.AddComponent<CanvasGroup>();
        return group;
    }

    private void LoadNextScene()
    {
        SceneManager.LoadScene(nextSceneName);
    }
}
