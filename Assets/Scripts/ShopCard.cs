using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Magazadaki tek bir top karti: onizleme, isim ve durum (fiyat / SELECT / EQUIPPED).
// Kartin kendisi (kok obje) sallanir; tiklanan govde (Body) ise ButtonPunch ile punch yapar,
// boylece iki animasyon birbirini bozmaz.
public class ShopCard : MonoBehaviour
{
    [SerializeField] private SkinView preview;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private GameObject priceIcon;
    [SerializeField] private Outline outline;
    [SerializeField] private Color equippedColor = new Color(0.18f, 0.95f, 0.82f);
    [SerializeField] private Color selectColor = new Color(0.96f, 0.97f, 1f);
    [SerializeField] private Color priceColor = new Color(1f, 0.82f, 0.25f);
    [SerializeField] private Color lockedColor = new Color(1f, 0.82f, 0.25f, 0.4f);

    public RectTransform PreviewRect => (RectTransform)preview.transform;

    // Juice: onizleme topu kartin icinde hafifce suzulur.
    private void Start()
    {
        RectTransform rect = PreviewRect;
        float y = rect.anchoredPosition.y;
        DOTween.To(() => rect.anchoredPosition.y, value => rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, value), y + 10f, 1.1f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetDelay(transform.GetSiblingIndex() * 0.15f)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    public void Show(SkinData skin, int index, bool owned, bool selected, bool affordable)
    {
        DOTween.Kill(statusText);
        preview.Apply(index);
        nameText.text = skin.name;
        priceIcon.SetActive(!owned);

        RectTransform statusRect = statusText.rectTransform;
        statusRect.anchoredPosition = new Vector2(owned ? 0f : 18f, statusRect.anchoredPosition.y);

        Color dim = new Color(equippedColor.r, equippedColor.g, equippedColor.b, 0.25f);
        if (selected)
        {
            statusText.text = "EQUIPPED";
            statusText.color = equippedColor;
            outline.effectColor = equippedColor;
            outline.effectDistance = new Vector2(4f, -4f);
            return;
        }

        outline.effectColor = dim;
        outline.effectDistance = new Vector2(3f, -3f);
        if (owned)
        {
            statusText.text = "SELECT";
            statusText.color = selectColor;
        }
        else
        {
            statusText.text = skin.price.ToString();
            statusText.color = affordable ? priceColor : lockedColor;
        }
    }

    // Juice: satin alinca / secilince onizleme topu buyuyup geri gelir.
    public void Celebrate(bool bought)
    {
        Transform t = preview.transform;
        t.DOKill(true);
        t.localScale = Vector3.one;
        t.DOPunchScale(Vector3.one * (bought ? 0.6f : 0.3f), 0.45f, 8, 0.7f).SetUpdate(true).SetLink(gameObject);
    }

    // Juice: yetersiz kivilcim: kart saga sola sallanir, fiyat pembe yanip eski rengine doner.
    public void Deny(Color flash)
    {
        transform.DOKill(true);
        transform.DOPunchPosition(new Vector3(28f, 0f, 0f), 0.4f, 12, 0.6f).SetUpdate(true).SetLink(gameObject);

        // Reddedilen kart hep alinamayan (soluk fiyatli) karttir; oraya geri doner.
        TextMeshProUGUI text = statusText;
        Color back = lockedColor;
        DOTween.Kill(text);
        text.color = flash;
        DOTween.To(() => text.color, color => text.color = color, back, 0.5f)
            .SetDelay(0.3f)
            .SetTarget(text)
            .SetUpdate(true)
            .SetLink(text.gameObject);
    }
}
