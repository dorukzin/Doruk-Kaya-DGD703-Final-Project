using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Magaza: oyunlarda toplanan kivilcimlarla yeni toplar (renk + sekil) ve yeni gitarlar (arka plan) acilir.
// Ustteki iki sekme ORBS / GUITARS sayfalarini degistirir.
// Acik bir karta dokununca o secilir; kilitliye dokununca kivilcim yetiyorsa satin alinir.
// Secilen top menude ve oyunda gorunur (SkinView); secilen gitar menunun ve oyunun arka planidir (GuitarNeck).
// Ana menude alt cubuktaki SHOP sayfasidir (panel yok); menu sayfaya gelince Show() cagirir.
public class ShopMenu : MonoBehaviour
{
    [SerializeField] private PanelAnimator panel;
    [SerializeField] private ShopCard[] cards;
    [SerializeField] private ShopCard[] guitarCards;
    [SerializeField] private RectTransform orbPage;
    [SerializeField] private RectTransform guitarPage;
    [SerializeField] private RectTransform livesPage;
    [SerializeField] private RectTransform refillCard;
    [SerializeField] private RectTransform unlimitedCard;
    [SerializeField] private UnityEngine.UI.Button refillButton;
    [SerializeField] private TextMeshProUGUI refillLabel;
    [SerializeField] private Image[] tabBackgrounds;
    [SerializeField] private TextMeshProUGUI[] tabLabels;
    [SerializeField] private TextMeshProUGUI walletText;
    [SerializeField] private RectTransform walletPill;
    [SerializeField] private TextMeshProUGUI menuWalletText;
    [SerializeField] private SkinView menuOrb;
    [SerializeField] private GuitarNeck menuNeck;
    [SerializeField] private LaneField menuLanes;
    [SerializeField] private RectTransform fxLayer;
    [SerializeField] private Sprite burstSprite;
    [SerializeField] private Color sparkColor = new Color(1f, 0.82f, 0.25f);
    [SerializeField] private Color denyColor = new Color(1f, 0.31f, 0.6f);
    [SerializeField] private Color tabActiveColor = new Color(0.18f, 0.95f, 0.82f);
    [SerializeField] private Color tabIdleColor = new Color(0.11f, 0.13f, 0.28f);
    [SerializeField] private Color tabActiveText = new Color(0.04f, 0.05f, 0.12f);
    [SerializeField] private Color tabIdleText = new Color(0.96f, 0.97f, 1f);
    [Tooltip("Doluysa sekmeler renk yerine gorsel degistirir (aktif: altin buton, pasif: koyu buton).")]
    [SerializeField] private Sprite tabActiveSprite;
    [SerializeField] private Sprite tabIdleSprite;

    private int shownWallet;
    private int tab;

    public const int TabLives = 2;
    public const int RefillPrice = 150;
    public const int UnlimitedPrice = 300;

    private void Start()
    {
        shownWallet = PlayerData.Notes;
        Refresh();
        SetTab(tab, false);
    }

    // Sayfa ekrana geldi: kartlar guncellenir ve sirayla "pop" eder.
    public void Show()
    {
        shownWallet = PlayerData.Notes;
        if (walletText != null) walletText.text = shownWallet.ToString();
        Refresh();
        SetTab(tab, true);
    }

    public void Open()
    {
        Show();
        if (panel != null) panel.Open();
    }

    public void Close()
    {
        if (panel != null) panel.Hide();
    }

    public void HideInstant()
    {
        if (panel != null) panel.HideInstant();
    }

    // Sekme butonlarinin OnClick'ine bagli: 0 = ORBS, 1 = GUITARS.
    public void ShowTab(int index)
    {
        SetTab(index, true);
    }

    private void SetTab(int index, bool animate)
    {
        tab = Mathf.Clamp(index, 0, livesPage != null ? 2 : 1);
        if (orbPage != null) orbPage.gameObject.SetActive(tab == 0);
        if (guitarPage != null) guitarPage.gameObject.SetActive(tab == 1);
        if (livesPage != null) livesPage.gameObject.SetActive(tab == TabLives);
        if (tab == TabLives) RefreshLives();

        for (int i = 0; i < tabBackgrounds.Length; i++)
        {
            bool active = i == tab;
            if (tabActiveSprite != null && tabIdleSprite != null) tabBackgrounds[i].sprite = active ? tabActiveSprite : tabIdleSprite;
            else tabBackgrounds[i].color = active ? tabActiveColor : tabIdleColor;
            if (i < tabLabels.Length) tabLabels[i].color = active ? tabActiveText : tabIdleText;
        }
        if (!animate) return;

        // Juice: sayfadaki kartlar sirayla kucukten buyuyerek gelir.
        RectTransform page = tab == 0 ? orbPage : tab == 1 ? guitarPage : livesPage;
        if (page == null) return;
        for (int i = 0; i < page.childCount; i++)
        {
            Transform card = page.GetChild(i);
            card.DOKill(true);
            card.localScale = Vector3.one * 0.85f;
            card.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetDelay(i * 0.03f).SetUpdate(true).SetLink(card.gameObject);
        }
    }

    // Top kartlarinin OnClick'ine kart numarasiyla bagli.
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
            Bought(card, skin.color);
        }
        else
        {
            Denied(card);
            return;
        }

        Refresh();
        if (menuOrb != null) menuOrb.Apply();
    }

    // Gitar kartlarinin OnClick'ine kart numarasiyla bagli.
    public void SelectGuitar(int index)
    {
        GuitarLibrary library = GuitarLibrary.Instance;
        if (library == null || index < 0 || index >= library.Count || index >= guitarCards.Length) return;

        GuitarDesign design = library.Get(index);
        ShopCard card = guitarCards[index];

        if (PlayerData.IsGuitarOwned(index))
        {
            if (PlayerData.SelectedGuitar == index) return;
            PlayerData.SelectedGuitar = index;
            card.Celebrate(false);
            AudioManager.Play(Sfx.Go, 1f, 0.45f);
        }
        else if (PlayerData.TrySpend(design.price))
        {
            PlayerData.UnlockGuitar(index);
            PlayerData.SelectedGuitar = index;
            Bought(card, design.plainString);
        }
        else
        {
            Denied(card);
            return;
        }

        Refresh();
        // Juice: menunun arka plani yeni gitara doner ve teller tinlar.
        if (menuNeck != null) menuNeck.Apply();
        if (menuLanes != null)
        {
            menuLanes.ApplyDesign();
            menuLanes.Strum(12f, 0.05f);
        }
    }

    // CANLAR sekmesi: tum canlari doldur (can doluyken pasif).
    public void BuyRefill()
    {
        if (Lives.IsFull || Lives.IsUnlimited) { AudioManager.Play(Sfx.Deny); return; }
        if (!PlayerData.TrySpend(RefillPrice)) { DeniedLives(refillCard); return; }
        Lives.RefillAll();
        BoughtLives(refillCard);
    }

    // CANLAR sekmesi: 1 saat sinirsiz can (ust uste eklenir).
    public void BuyUnlimited()
    {
        if (!PlayerData.TrySpend(UnlimitedPrice)) { DeniedLives(unlimitedCard); return; }
        Lives.AddUnlimitedHour();
        BoughtLives(unlimitedCard);
    }

    // Bir sey satin alininca (ana menu turu bunu bekler).
    public static event System.Action Purchased;

    private void BoughtLives(RectTransform card)
    {
        AudioManager.Play(Sfx.Buy);
        Purchased?.Invoke();
        if (card != null)
        {
            card.transform.DOKill(true);
            card.transform.DOPunchScale(Vector3.one * 0.12f, 0.3f, 6, 0.6f).SetUpdate(true).SetLink(card.gameObject);
            UIBurst.Spawn(fxLayer, ToFxPosition(card), burstSprite, new Color(1f, 0.36f, 0.45f), 16, 200f);
        }
        CountWalletTo(PlayerData.Notes);
        RefreshLives();
    }

    private void DeniedLives(RectTransform card)
    {
        AudioManager.Play(Sfx.Deny);
        if (card != null)
        {
            card.DOKill(true);
            card.DOShakeAnchorPos(0.3f, new Vector2(16f, 0f), 18).SetUpdate(true).SetLink(card.gameObject);
        }
        FlashWalletRed();
    }

    private void RefreshLives()
    {
        if (refillButton == null) return;
        bool full = Lives.IsFull || Lives.IsUnlimited;
        refillButton.interactable = !full;
        if (refillLabel != null) refillLabel.text = full ? Loc.T("FULL") : RefillPrice.ToString();
    }

    private void Bought(ShopCard card, Color burstColor)
    {
        AudioManager.Play(Sfx.Buy);
        Purchased?.Invoke();
        card.Celebrate(true);
        UIBurst.Spawn(fxLayer, ToFxPosition(card.PreviewRect), burstSprite, burstColor, 16, 200f);
        CountWalletTo(PlayerData.Notes);
    }

    private void Denied(ShopCard card)
    {
        AudioManager.Play(Sfx.Deny);
        card.Deny(denyColor);
        FlashWalletRed();
    }

    private void Refresh()
    {
        int wallet = PlayerData.Notes;

        SkinLibrary skins = SkinLibrary.Instance;
        if (skins != null)
        {
            int selected = PlayerData.SelectedSkin;
            for (int i = 0; i < cards.Length && i < skins.Count; i++)
            {
                SkinData skin = skins.Get(i);
                cards[i].ShowOrb(i, skin, PlayerData.IsOwned(i), selected == i, wallet >= skin.price);
            }
        }

        GuitarLibrary guitars = GuitarLibrary.Instance;
        if (guitars != null)
        {
            int selected = PlayerData.SelectedGuitar;
            for (int i = 0; i < guitarCards.Length && i < guitars.Count; i++)
            {
                GuitarDesign design = guitars.Get(i);
                guitarCards[i].ShowGuitar(design, PlayerData.IsGuitarOwned(i), selected == i, wallet >= design.price);
            }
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
