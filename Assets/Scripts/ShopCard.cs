using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Magazadaki tek bir kart: onizleme (top ya da gitar), isim ve durum (fiyat / SELECT / EQUIPPED).
// Kartin kendisi (kok obje) sallanir; tiklanan govde (Body) ise ButtonPunch ile punch yapar,
// boylece iki animasyon birbirini bozmaz.
public class ShopCard : MonoBehaviour
{
    [SerializeField] private RectTransform previewRoot;
    [Tooltip("Top kartlarinda: secili topu boyar.")]
    [SerializeField] private SkinView orbPreview;
    [Tooltip("Gitar kartlarinda: kucuk gitar resmi.")]
    [SerializeField] private Image guitarPreview;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private GameObject priceIcon;
    [SerializeField] private Outline outline;
    [SerializeField] private Color equippedColor = new Color(0.18f, 0.95f, 0.82f);
    [SerializeField] private Color selectColor = new Color(0.96f, 0.97f, 1f);
    [SerializeField] private Color priceColor = new Color(1f, 0.82f, 0.25f);
    [SerializeField] private Color lockedColor = new Color(1f, 0.82f, 0.25f, 0.4f);

    public RectTransform PreviewRect => previewRoot;

    // Juice: onizleme kartin icinde hafifce suzulur.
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

    public void ShowOrb(int index, SkinData skin, bool owned, bool selected, bool affordable)
    {
        if (orbPreview != null) orbPreview.Apply(index);
        Show(skin.name, skin.price, owned, selected, affordable);
    }

    public void ShowGuitar(GuitarDesign design, bool owned, bool selected, bool affordable)
    {
        if (guitarPreview != null) guitarPreview.sprite = design.previewSprite;
        Show(design.name, design.price, owned, selected, affordable);
    }

    private void Show(string title, int price, bool owned, bool selected, bool affordable)
    {
        DOTween.Kill(statusText);
        nameText.text = Loc.T(title);
        bool roadOnly = price < 0; // Sohret Yolu'na ozel: notayla alinamaz
        priceIcon.SetActive(!owned && !roadOnly);

        RectTransform statusRect = statusText.rectTransform;
        statusRect.anchoredPosition = new Vector2(owned ? 0f : 18f, statusRect.anchoredPosition.y);

        Color dim = new Color(equippedColor.r, equippedColor.g, equippedColor.b, 0.25f);
        if (selected)
        {
            statusText.text = Loc.T("EQUIPPED");
            statusText.color = equippedColor;
            outline.effectColor = equippedColor;
            outline.effectDistance = new Vector2(4f, -4f);
            return;
        }

        outline.effectColor = dim;
        outline.effectDistance = new Vector2(3f, -3f);
        if (owned)
        {
            statusText.text = Loc.T("SELECT");
            statusText.color = selectColor;
        }
        else
        {
            statusText.text = roadOnly ? Loc.T("FAME ROAD") : price.ToString();
            statusText.color = roadOnly ? lockedColor : affordable ? priceColor : lockedColor;
        }
    }

    // Juice: satin alinca / secilince onizleme buyuyup geri gelir.
    public void Celebrate(bool bought)
    {
        Transform t = previewRoot;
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
