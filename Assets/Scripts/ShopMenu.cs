using DG.Tweening;
using TMPro;
using UnityEngine;

// Magaza: oyunlarda toplanan kivilcimlarla yeni toplar (renk + sekil) acilir.
// Acik bir karta dokununca o top secilir; kilitliye dokununca kivilcim yetiyorsa satin alinir.
// Secilen top hem menudeki topta hem oyunda gorunur (SkinView).
public class ShopMenu : MonoBehaviour
{
    [SerializeField] private PanelAnimator panel;
    [SerializeField] private ShopCard[] cards;
    [SerializeField] private TextMeshProUGUI walletText;
    [SerializeField] private RectTransform walletPill;
    [SerializeField] private TextMeshProUGUI menuWalletText;
    [SerializeField] private SkinView menuOrb;
    [SerializeField] private RectTransform fxLayer;
    [SerializeField] private Sprite burstSprite;
    [SerializeField] private Color sparkColor = new Color(1f, 0.82f, 0.25f);
    [SerializeField] private Color denyColor = new Color(1f, 0.31f, 0.6f);

    private int shownWallet;

    public void Open()
    {
        shownWallet = PlayerData.Sparks;
        if (walletText != null) walletText.text = shownWallet.ToString();
        Refresh();
        panel.Open();
    }

    public void Close()
    {
        panel.Hide();
    }

    public void HideInstant()
    {
        panel.HideInstant();
    }

    // Kartlarin OnClick'ine kart numarasiyla bagli.
    public void Select(int index)
    {
        SkinLibrary library = SkinLibrary.Instance;
        if (library == null || index < 0 || index >= library.Count || index >= cards.Length) return;

        SkinData skin = library.Get(index);
        ShopCard card = cards[index];

        if (PlayerData.IsOwned(index))
        {
            if (PlayerData.SelectedSkin == index) return;
            PlayerData.SelectedSkin = index;
            card.Celebrate(false);
        }
        else if (PlayerData.TrySpend(skin.price))
        {
            PlayerData.Unlock(index);
            PlayerData.SelectedSkin = index;
            AudioManager.Play(Sfx.Buy);
            card.Celebrate(true);
            UIBurst.Spawn(fxLayer, ToFxPosition(card.PreviewRect), burstSprite, skin.color, 16, 200f);
            CountWalletTo(PlayerData.Sparks);
        }
        else
        {
            AudioManager.Play(Sfx.Deny);
            card.Deny(denyColor);
            FlashWalletRed();
            return;
        }

        Refresh();
        if (menuOrb != null) menuOrb.Apply();
    }

    private void Refresh()
    {
        SkinLibrary library = SkinLibrary.Instance;
        if (library == null) return;

        int wallet = PlayerData.Sparks;
        int selected = PlayerData.SelectedSkin;
        for (int i = 0; i < cards.Length && i < library.Count; i++)
        {
            SkinData skin = library.Get(i);
            cards[i].Show(skin, i, PlayerData.IsOwned(i), selected == i, wallet >= skin.price);
        }
        if (menuWalletText != null) menuWalletText.text = wallet.ToString();
    }

    // Juice: kasa sayaci harcanan miktar kadar geriye sayar.
    private void CountWalletTo(int target)
    {
        if (walletText == null) return;
        DOTween.To(() => shownWallet, value =>
            {
                shownWallet = value;
                walletText.text = value.ToString();
            }, target, 0.5f)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetLink(walletText.gameObject);
    }

    // Juice: yetersiz kivilcimda kasa pembe yanip soner ve sallanir.
    private void FlashWalletRed()
    {
        if (walletText == null) return;
        TextMeshProUGUI text = walletText;
        DOTween.Kill(text);
        text.color = denyColor;
        DOTween.To(() => text.color, color => text.color = color, sparkColor, 0.5f)
            .SetTarget(text)
            .SetUpdate(true)
            .SetLink(text.gameObject);

        if (walletPill == null) return;
        walletPill.DOKill(true);
        walletPill.DOPunchPosition(new Vector3(18f, 0f, 0f), 0.35f, 12, 0.6f).SetUpdate(true).SetLink(walletPill.gameObject);
    }

    // UIBurst parcaciklari katmanin alt-ortasina gore konumlanir.
    private Vector2 ToFxPosition(RectTransform target)
    {
        if (fxLayer == null) return Vector2.zero;
        Vector3 local = fxLayer.InverseTransformPoint(target.position);
        Rect rect = fxLayer.rect;
        return new Vector2(local.x + rect.width * (fxLayer.pivot.x - 0.5f), local.y + rect.height * fxLayer.pivot.y);
    }
}
