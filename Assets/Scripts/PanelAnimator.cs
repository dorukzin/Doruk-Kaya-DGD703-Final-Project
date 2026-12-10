using System;
using DG.Tweening;
using UnityEngine;

// Butun acilir paneller icin ortak animasyon (Settings, Pause, Game Over / Win).
// Acilis: panel belirir (fade in) ve pencere "pop" eder. Kapanis daha hizli: fade out + kuculme.
// Zaman olceginden bagimsiz calisir (SetUpdate(true)), boylece oyun durmusken de oynar.
[RequireComponent(typeof(CanvasGroup))]
public class PanelAnimator : MonoBehaviour
{
    [SerializeField] private RectTransform window;
    [SerializeField] private float openDuration = 0.3f;
    [SerializeField] private float closeDuration = 0.15f;

    private CanvasGroup group;

    public bool IsOpen => gameObject.activeSelf && Group.interactable;

    private CanvasGroup Group
    {
        get
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            return group;
        }
    }

    public void Open()
    {
        gameObject.SetActive(true);
        CanvasGroup g = Group;
        g.DOKill();
        g.alpha = 0f;
        g.interactable = true;
        g.blocksRaycasts = true;
        DOTween.To(() => g.alpha, value => g.alpha = value, 1f, openDuration * 0.7f)
            .SetTarget(g)
            .SetUpdate(true)
            .SetLink(gameObject);

        if (window == null) return;
        window.DOKill();
        window.localScale = Vector3.one * 0.8f;
        window.DOScale(1f, openDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    // Butonlarin OnClick'ine baglanabilen parametresiz kapanis.
    public void Hide()
    {
        Close(null);
    }

    public void Close(Action onClosed)
    {
        if (!gameObject.activeSelf)
        {
            onClosed?.Invoke();
            return;
        }

        CanvasGroup g = Group;
        g.DOKill();
        g.interactable = false; // kapanirken ikinci tiklamayi engelle
        DOTween.To(() => g.alpha, value => g.alpha = value, 0f, closeDuration)
            .SetTarget(g)
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                gameObject.SetActive(false);
                onClosed?.Invoke();
            });

        if (window == null) return;
        window.DOKill();
        window.DOScale(0.8f, closeDuration)
            .SetEase(Ease.InBack)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    public void HideInstant()
    {
        Group.DOKill();
        gameObject.SetActive(false);
    }
}
