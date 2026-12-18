using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Juice: parmakla basinca jole gibi ezilir (genis-basik), birakinca yaylanip "punch" yapar.
// Farede ustune gelince hafifce buyur (dokunmatikte buyume yok, ezilme var).
// Herhangi bir Button'a eklemek yeterli; OnClick baglantilarini bozmaz.
[RequireComponent(typeof(Button))]
public class ButtonPunch : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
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
        Haptics.Tap();
        transform.DOKill();
        transform.localScale = baseScale;
        // SetUpdate(true): oyun durdurulsa bile (timeScale = 0) calisir.
        transform.DOPunchScale(baseScale * punchStrength, punchDuration, 8, 0.8f)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!button.interactable) return;
        transform.DOKill();
        transform.DOScale(Vector3.Scale(baseScale, new Vector3(1.07f, 0.9f, 1f)), 0.08f)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    // Tiklama olursa Punch zaten olcegi sifirlayip oynatir; parmak disari kayarsa buton geri esner.
    public void OnPointerUp(PointerEventData eventData)
    {
        transform.DOKill();
        transform.DOScale(baseScale, 0.22f)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.interactable) return;
        if (eventData.pointerId >= 0) return; // dokunmatik: parmak "ustune gelmez", basar
        ScaleTo(baseScale * hoverScale);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Dokunmatikte Exit parmak kalkinca gelir; tiklama punch'ini yarida kesmesin.
        if (eventData.pointerId >= 0) return;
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
