using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Sandik acma ekrani: sandik sallanir, patlar, oduller tek tek cikar ve hesaba islenir. Olasiliklar altta yazilidir.
public class ChestPanel : MonoBehaviour
{
    [SerializeField] private PanelAnimator panel;
    [SerializeField] private Image chestImage;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private RectTransform rewardRow;
    [SerializeField] private RectTransform chipTemplate;
    [SerializeField] private TextMeshProUGUI oddsText;
    [SerializeField] private Button collectButton;
    [SerializeField] private RectTransform fxLayer;
    [SerializeField] private Sprite burstSprite;

    private readonly Queue<ChestType> queue = new Queue<ChestType>();
    private readonly List<GameObject> chips = new List<GameObject>();
    private bool busy;

    private void Awake() => RewardGrant.ChestHandler = Enqueue;

    private void OnDestroy()
    {
        if (RewardGrant.ChestHandler == (System.Action<ChestType>)Enqueue) RewardGrant.ChestHandler = null;
    }

    public void Enqueue(ChestType type)
    {
        queue.Enqueue(type);
        if (!busy) Next();
    }

    private void Next()
    {
        if (queue.Count == 0) { busy = false; return; }
        busy = true;
        Show(queue.Dequeue());
    }

    private void Show(ChestType type)
    {
        foreach (var c in chips) Destroy(c);
        chips.Clear();
        var icons = RewardIcons.Instance;
        if (icons != null) chestImage.sprite = icons.Chest(type);
        titleText.text = Loc.T(RewardGrant.ChestName(type));
        oddsText.text = OddsLine(type);
        collectButton.gameObject.SetActive(false);
        panel.Open();

        List<Reward> rewards = RewardGrant.OpenChest(type);
        foreach (var r in rewards) RewardGrant.Give(r);

        // Juice: sallanma -> patlama -> oduller sirayla.
        var t = chestImage.rectTransform;
        t.DOKill(true);
        t.localScale = Vector3.one;
        var seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        seq.AppendInterval(0.25f);
        seq.Append(t.DOShakeRotation(0.9f, new Vector3(0f, 0f, 18f), 14, 90f));
        seq.AppendCallback(() =>
        {
            AudioManager.Play(Sfx.Buy, 1.1f, 1f);
            if (fxLayer != null) UIBurst.Spawn(fxLayer, Vector2.zero, burstSprite, new Color(1f, 0.85f, 0.35f), 24, 320f);
        });
        seq.Append(t.DOPunchScale(Vector3.one * 0.35f, 0.4f, 6, 0.5f));
        for (int i = 0; i < rewards.Count; i++)
        {
            Reward r = rewards[i];
            seq.AppendCallback(() => AddChip(r));
            seq.AppendInterval(0.18f);
        }
        seq.AppendCallback(() => collectButton.gameObject.SetActive(true));
    }

    private void AddChip(Reward r)
    {
        RectTransform chip = Instantiate(chipTemplate, rewardRow);
        chip.gameObject.SetActive(true);
        var icon = chip.GetComponentInChildren<Image>();
        var icons = RewardIcons.Instance;
        foreach (var img in chip.GetComponentsInChildren<Image>())
            if (img.transform != chip && icons != null) img.sprite = icons.For(r);
        chip.GetComponentInChildren<TextMeshProUGUI>().text = RewardGrant.AmountText(r);
        chip.localScale = Vector3.zero;
        chip.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(chip.gameObject);
        AudioManager.Play(Sfx.Spark, 1f + chips.Count * 0.08f, 0.5f);
        chips.Add(chip.gameObject);
    }

    // Google Play kurali: icerik olasiliklari acikca yazilir.
    public static string OddsLine(ChestType type)
    {
        var parts = new List<string>();
        foreach (var o in ChestRules.Odds(type)) parts.Add(Loc.T(RewardGrant.KindName(o.Kind)) + " " + o.Percent + "%");
        return Loc.F("{0} ITEMS", ChestRules.Rolls(type)) + "  •  " + string.Join("  ", parts);
    }

    public void Collect()
    {
        panel.Close(Next);
    }
}
