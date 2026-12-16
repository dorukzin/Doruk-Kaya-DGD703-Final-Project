using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// SOHRET YOLU paneli: sezon, kalan sure, SP cubugu, 50 basamaklik liste (bedava | Superstar), Superstar satin alma
// ve 50. basamaktan sonraki bonus sandik.
public class FameRoadPanel : MonoBehaviour
{
    [SerializeField] private PanelAnimator panel;
    [SerializeField] private TextMeshProUGUI seasonText;
    [SerializeField] private TextMeshProUGUI warningText;
    [SerializeField] private TextMeshProUGUI tierText;
    [SerializeField] private TextMeshProUGUI spText;
    [SerializeField] private Image progressFill;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private RectTransform listContent;
    [SerializeField] private FameRow rowTemplate;
    [SerializeField] private Button superstarButton;
    [SerializeField] private TextMeshProUGUI superstarLabel;
    [SerializeField] private Button bonusButton;
    [SerializeField] private TextMeshProUGUI bonusLabel;
    [SerializeField] private Sprite cellReady;
    [SerializeField] private Sprite cellIdle;
    [SerializeField] private Sprite badgeReached;
    [SerializeField] private Sprite badgeLocked;

    private readonly List<FameRow> rows = new List<FameRow>();

    public bool IsOpen => panel != null && panel.IsOpen;

    private void OnEnable() => Fame.Changed += Refresh;
    private void OnDisable() => Fame.Changed -= Refresh;

    public void Open()
    {
        Build();
        Refresh();
        panel.Open();
        AudioManager.Play(Sfx.Click, 1.1f, 0.6f);
        // Liste siradaki basamaga kayar (1. basamak en altta).
        Canvas.ForceUpdateCanvases();
        int tier = FameRoad.TierOf(Fame.State.Sp);
        if (scroll != null) scroll.verticalNormalizedPosition = Mathf.Clamp01((tier - 1.5f) / (FameRoad.Tiers - 1f));
    }

    public void Close() => panel.Hide();

    public void HideInstant() => panel.HideInstant();

    private void Build()
    {
        if (rows.Count > 0 || rowTemplate == null) return;
        var tiers = Fame.Tiers;
        // En ustte 50, en altta 1: yol yukari tirmanir.
        for (int t = tiers.Count; t >= 1; t--)
        {
            FameRow row = Instantiate(rowTemplate, listContent);
            row.gameObject.SetActive(true);
            row.name = "Tier" + t;
            int tier = t;
            row.free.button.onClick.AddListener(() => Claim(tier, false));
            row.star.button.onClick.AddListener(() => Claim(tier, true));
            rows.Add(row);
        }
    }

    private FameRow RowOf(int tier) => rows[rows.Count - tier];

    public void Refresh()
    {
        if (rows.Count == 0) return;
        var s = Fame.State;
        var tiers = Fame.Tiers;
        int tier = FameRoad.TierOf(s.Sp);
        bool pass = FameRoad.HasSuperstar(s);
        TimeSpan left = FameRoad.TimeLeft(Fame.Now);

        seasonText.text = Loc.F("SEASON {0}", s.Season) + "  •  " +
            (left.TotalDays >= 1 ? Loc.F("{0} DAYS LEFT", (int)left.TotalDays) : Loc.F("{0} HOURS LEFT", Mathf.Max(1, (int)left.TotalHours)));
        if (warningText != null)
        {
            bool warn = FameRoad.EndWarning(Fame.Now) && Fame.Claimable > 0;
            warningText.gameObject.SetActive(warn);
            warningText.text = Loc.T("SEASON ENDS SOON! CLAIM YOUR REWARDS.");
        }
        tierText.text = tier >= FameRoad.Tiers ? Loc.T("MAX TIER") : Loc.F("TIER {0}", tier);
        int into = tier >= FameRoad.Tiers ? (s.Sp - FameRoad.Tiers * FameRoad.SpPerTier) % FameRoad.BonusEvery : s.Sp % FameRoad.SpPerTier;
        int need = tier >= FameRoad.Tiers ? FameRoad.BonusEvery : FameRoad.SpPerTier;
        spText.text = into + " / " + need + " SP";
        if (progressFill != null) progressFill.fillAmount = FameRoad.Progress(s.Sp);

        for (int t = 1; t <= tiers.Count; t++)
        {
            FameRow row = RowOf(t);
            row.tierText.text = t.ToString();
            if (row.tierBadge != null) row.tierBadge.sprite = t <= tier ? badgeReached : badgeLocked;
            if (row.tierText != null) row.tierText.color = t <= tier ? new Color(0.36f, 0.16f, 0.05f) : new Color(1f, 0.965f, 0.886f);
            ShowCell(row.free, tiers[t - 1].Free, s, t, false, true);
            ShowCell(row.star, tiers[t - 1].Star, s, t, true, pass);
        }

        if (superstarButton != null)
        {
            superstarButton.gameObject.SetActive(!pass);
            if (superstarLabel != null) superstarLabel.text = Loc.T("GET SUPERSTAR") + "  " + Store.PriceText(GoldRules.SuperstarProductId, GoldRules.SuperstarPriceLabel);
        }
        int bonus = FameRoad.BonusChests(s.Sp) - s.BonusClaimed;
        if (bonusButton != null)
        {
            bonusButton.gameObject.SetActive(tier >= FameRoad.Tiers);
            bonusButton.interactable = bonus > 0;
            if (bonusLabel != null)
                bonusLabel.text = bonus > 0 ? Loc.F("BONUS CHEST x{0}", bonus) : Loc.F("NEXT BONUS CHEST {0}", into + " / " + FameRoad.BonusEvery);
        }
    }

    private void ShowCell(FameRow.Cell cell, Reward reward, FameState s, int tier, bool star, bool unlocked)
    {
        var icons = RewardIcons.Instance;
        if (icons != null) cell.icon.sprite = icons.For(reward);
        cell.amount.text = RewardGrant.AmountText(reward);
        bool claimed = FameRoad.IsClaimed(s, tier, star);
        bool ready = FameRoad.CanClaim(s, tier, star);
        cell.check.SetActive(claimed);
        cell.lockIcon.SetActive(!unlocked && !claimed);
        cell.button.interactable = ready;
        if (cell.background != null) cell.background.sprite = ready ? cellReady : cellIdle;
        cell.icon.color = claimed ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
        // Sari (alinabilir) hucrede beyaz yazi kaybolur: koyu kahve yazilir.
        cell.amount.color = ready ? new Color(0.36f, 0.16f, 0.05f) : new Color(1f, 0.965f, 0.886f);

        // Juice: alinabilir odul hafifce sallanir.
        RectTransform icon = cell.icon.rectTransform;
        icon.DOKill(true);
        icon.localRotation = Quaternion.identity;
        if (ready)
            icon.DOLocalRotate(new Vector3(0f, 0f, 8f), 0.4f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(icon.gameObject);
    }

    private void Claim(int tier, bool star)
    {
        FameRow row = RowOf(tier);
        FameRow.Cell cell = star ? row.star : row.free;
        if (!Fame.Claim(tier, star))
        {
            AudioManager.Play(Sfx.Deny);
            return;
        }
        AudioManager.Play(Sfx.Buy);
        var rt = (RectTransform)cell.button.transform;
        rt.DOKill(true);
        rt.DOPunchScale(Vector3.one * 0.2f, 0.35f, 6, 0.6f).SetUpdate(true).SetLink(rt.gameObject);
    }

    public void ClaimBonus()
    {
        if (!Fame.ClaimBonus()) AudioManager.Play(Sfx.Deny);
    }

    public void BuySuperstar()
    {
        Store.BuySuperstar(ok =>
        {
            if (this == null) return;
            if (!ok) { AudioManager.Play(Sfx.Deny); return; }
            AudioManager.Play(Sfx.Buy);
            Refresh();
        });
    }
}
