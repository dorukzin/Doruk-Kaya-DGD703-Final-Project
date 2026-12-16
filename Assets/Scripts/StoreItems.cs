using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// MAGAZA sekmesi (plak ile): can doldurma, sinirsiz can 1/3/24 saat, reklamla +2 can, guclendiriciler (tek / 5'li),
// sandiklar; TL ile: plak paketleri ve Superstar Yolu. Nota sadece top ve gitar alir.
public class StoreItems : MonoBehaviour
{
    public const int Refill = 0, Unlimited1 = 1, Unlimited3 = 2, Unlimited24 = 3, AdLives = 4;
    public const int BoosterFirst = 5;      // 5..10: Super Pena x1/x5, Havai Fisek x1/x5, Duman x1/x5
    public const int ChestFirst = 11;       // 11..13: kucuk, buyuk, super
    public const int PackFirst = 14;        // 14..17: plak paketleri (TL)
    public const int Superstar = 18;
    public const int Count = 19;

    [SerializeField] private Button[] buttons;
    [SerializeField] private TextMeshProUGUI[] labels;
    [SerializeField] private TextMeshProUGUI[] infos;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private RectTransform fxLayer;
    [SerializeField] private Sprite burstSprite;

    public static event Action Purchased;

    private void OnEnable()
    {
        GoldWallet.Changed += Refresh;
        Lives.Changed += Refresh;
        Boosters.Changed += Refresh;
        Fame.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        GoldWallet.Changed -= Refresh;
        Lives.Changed -= Refresh;
        Boosters.Changed -= Refresh;
        Fame.Changed -= Refresh;
    }

    public static RewardKind BoosterOf(int id) => GoldRules.Boosters[(id - BoosterFirst) / 2];
    private static bool IsPack(int id) => (id - BoosterFirst) % 2 == 1;

    public static int PlatePrice(int id)
    {
        if (id == Refill) return GoldRules.RefillPrice;
        if (id >= Unlimited1 && id <= Unlimited24) return GoldRules.UnlimitedPrice(GoldRules.UnlimitedHours[id - Unlimited1]);
        if (id >= BoosterFirst && id < ChestFirst)
            return IsPack(id) ? GoldRules.BoosterPackPrice(BoosterOf(id)) : GoldRules.BoosterPrice(BoosterOf(id));
        if (id >= ChestFirst && id < PackFirst) return GoldRules.ChestPrice((ChestType)(id - ChestFirst + 1));
        return 0;
    }

    public void Refresh()
    {
        if (buttons == null) return;
        bool full = Lives.IsFull || Lives.IsUnlimited;
        int unlocked = PlayerData.UnlockedLevel;
        for (int id = 0; id < Count && id < buttons.Length; id++)
        {
            Button b = buttons[id];
            if (b == null) continue;
            TextMeshProUGUI label = id < labels.Length ? labels[id] : null;
            TextMeshProUGUI info = infos != null && id < infos.Length ? infos[id] : null;
            bool on = true;
            string text = PlatePrice(id).ToString();
            if (id == Refill && full) { on = false; text = Loc.T("FULL"); }
            else if (id == AdLives)
            {
                int left = Ads.LifeAdsLeft;
                on = !full && left > 0;
                text = full ? Loc.T("FULL") : left > 0 ? Loc.T("AD") + " " + left + "/" + AdRules.LifeAdsPerDay : Loc.T("TOMORROW");
            }
            else if (id >= BoosterFirst && id < ChestFirst)
            {
                RewardKind kind = BoosterOf(id);
                bool open = Boosters.IsUnlocked(kind, unlocked);
                if (info != null)
                    info.text = open ? Loc.F("YOU HAVE {0}", Boosters.Count(kind)) : Loc.F("UNLOCKS AT LEVEL {0}", Boosters.UnlockLevel(kind));
                if (!open) { on = false; text = Loc.F("LV {0}", Boosters.UnlockLevel(kind)); }
            }
            else if (id >= ChestFirst && id < PackFirst)
            {
                // Google Play kurali: sandik icerik olasiliklari satin almadan once gorunur.
                if (info != null) info.text = ChestPanel.OddsLine((ChestType)(id - ChestFirst + 1));
            }
            else if (id >= PackFirst && id < Superstar)
            {
                var pack = GoldRules.PlatePacks[id - PackFirst];
                text = Store.PriceText(pack.ProductId, pack.PriceLabel);
                on = Store.Ready;
                if (!on) text = Loc.T("SOON");
            }
            else if (id == Superstar)
            {
                bool owned = Fame.HasSuperstar;
                on = !owned && Store.Ready;
                text = owned ? Loc.T("OWNED") : Store.Ready ? Store.PriceText(GoldRules.SuperstarProductId, GoldRules.SuperstarPriceLabel) : Loc.T("SOON");
            }
            b.interactable = on;
            if (label != null) label.text = text;
        }
    }

    // Satir butonlarinin OnClick'ine satir numarasiyla bagli.
    public void Buy(int id)
    {
        if (id < 0 || id >= Count) return;
        if (id >= PackFirst && id < Superstar)
        {
            Store.BuyPlates(id - PackFirst, ok => Done(id, ok));
            return;
        }
        if (id == Superstar)
        {
            Store.BuySuperstar(ok => Done(id, ok));
            return;
        }
        if (id == AdLives)
        {
            if (Ads.Showing) return;
            if (Lives.IsFull || Lives.IsUnlimited || Ads.LifeAdsLeft <= 0) { Deny(id, false); return; }
            Ads.ShowRewarded(watched =>
            {
                if (this == null) return;
                if (!watched) { Deny(id, false); return; }
                Ads.UseLifeAd();
                Lives.Add(AdRules.RewardLives);
                Done(id, true);
            });
            return;
        }
        if (id == Refill && (Lives.IsFull || Lives.IsUnlimited)) { Deny(id, false); return; }
        if (id >= BoosterFirst && id < ChestFirst && !Boosters.IsUnlocked(BoosterOf(id), PlayerData.UnlockedLevel)) { Deny(id, false); return; }

        if (!GoldWallet.TrySpend(PlatePrice(id))) { Deny(id, true); return; }
        if (id == Refill) Lives.RefillAll();
        else if (id >= Unlimited1 && id <= Unlimited24) Lives.AddUnlimited(TimeSpan.FromHours(GoldRules.UnlimitedHours[id - Unlimited1]));
        else if (id < ChestFirst) Boosters.Add(BoosterOf(id), IsPack(id) ? GoldRules.BoosterPackSize : 1);
        else RewardGrant.Give(new Reward(RewardKind.Chest, id - ChestFirst + 1));
        Done(id, true);
    }

    private void Done(int id, bool ok)
    {
        if (this == null) return;
        if (!ok) { Deny(id, false); return; }
        AudioManager.Play(Sfx.Buy);
        Purchased?.Invoke();
        RectTransform rt = (RectTransform)buttons[id].transform;
        rt.DOKill(true);
        rt.DOPunchScale(Vector3.one * 0.15f, 0.3f, 6, 0.6f).SetUpdate(true).SetLink(rt.gameObject);
        if (fxLayer != null) UIBurst.Spawn(fxLayer, ToFx(rt), burstSprite, new Color(1f, 0.85f, 0.35f), 16, 200f);
        Refresh();
    }

    // Plak yetmediyse sayac yanip soner ve liste en ustteki plak paketlerine kayar.
    private void Deny(int id, bool notEnoughPlates)
    {
        AudioManager.Play(Sfx.Deny);
        RectTransform rt = (RectTransform)buttons[id].transform;
        rt.DOKill(true);
        rt.DOShakeAnchorPos(0.3f, new Vector2(16f, 0f), 18).SetUpdate(true).SetLink(rt.gameObject);
        if (!notEnoughPlates) return;
        GoldPill.Deny();
        if (scroll != null)
            DOTween.To(() => scroll.verticalNormalizedPosition, v => scroll.verticalNormalizedPosition = v, 1f, 0.5f)
                .SetEase(Ease.InOutCubic).SetUpdate(true).SetLink(gameObject);
    }

    public void ScrollToTop()
    {
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    private Vector2 ToFx(RectTransform target)
    {
        Vector3 local = fxLayer.InverseTransformPoint(target.position);
        Rect rect = fxLayer.rect;
        return new Vector2(local.x + rect.width * (fxLayer.pivot.x - 0.5f), local.y + rect.height * fxLayer.pivot.y);
    }
}
