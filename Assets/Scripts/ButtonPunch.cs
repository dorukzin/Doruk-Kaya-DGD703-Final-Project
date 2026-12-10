using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Juice: buton tiklaninca "punch" yapar, ustune gelince hafifce buyur.
// Herhangi bir Button'a eklemek yeterli; OnClick baglantilarini bozmaz.
[RequireComponent(typeof(Button))]
public class ButtonPunch : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float punchStrength = 0.18f;
    [SerializeField] private float punchDuration = 0.3f;
    [SerializeField] private float hoverScale = 1.05f;

    private Vector3 baseScale;
    private Button button;

    private void Awake()
    {
        baseScale = transform.localScale;
        button = GetComponent<Button>();
        button.onClick.AddListener(Punch);
    }

    private void OnDisable()
    {
        transform.DOKill();
        transform.localScale = baseScale;
    }

    public void Punch()
    {
        AudioManager.Play(Sfx.Click);
        transform.DOKill();
        transform.localScale = baseScale;
        // SetUpdate(true): oyun durdurulsa bile (timeScale = 0) calisir.
        transform.DOPunchScale(baseScale * punchStrength, punchDuration, 8, 0.8f)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.interactable) return;
        ScaleTo(baseScale * hoverScale);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ScaleTo(baseScale);
    }

    private void ScaleTo(Vector3 target)
    {
        transform.DOKill();
        transform.DOScale(target, 0.15f)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetLink(gameObject);
    }
}
