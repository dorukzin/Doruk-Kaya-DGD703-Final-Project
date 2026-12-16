using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bolum kartindaki guclendirici secimi: Super Pena, Havai Fisek, Duman. Envanterde varsa secilir;
// yoksa plakla satin alinip secilir. Kilitliyse acildigi bolum yazar.
public class BoosterPicker : MonoBehaviour
{
    [SerializeField] private Button[] slots;
    [SerializeField] private Image[] icons;
    [SerializeField] private TextMeshProUGUI[] labels;
    [SerializeField] private GameObject[] marks;
    [SerializeField] private GameObject[] plateIcons;

    public void Refresh()
    {
        int unlocked = PlayerData.UnlockedLevel;
        for (int i = 0; i < slots.Length && i < GoldRules.Boosters.Length; i++)
        {
            RewardKind kind = GoldRules.Boosters[i];
            bool open = Boosters.IsUnlocked(kind, unlocked);
            int count = Boosters.Count(kind);
            bool selected = open && Boosters.IsSelected(kind);
            icons[i].color = open ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.8f);
            marks[i].SetActive(selected);
            plateIcons[i].SetActive(open && count == 0);
            labels[i].text = !open ? Loc.F("LV {0}", Boosters.UnlockLevel(kind)) : count > 0 ? "x" + count : GoldRules.BoosterPrice(kind).ToString();
        }
    }

    // Slot butonlarinin OnClick'ine slot numarasiyla bagli.
    public void Tap(int i)
    {
        RewardKind kind = GoldRules.Boosters[i];
        if (!Boosters.IsUnlocked(kind, PlayerData.UnlockedLevel)) { Deny(i); return; }
        if (Boosters.IsSelected(kind))
        {
            Boosters.SetSelected(kind, false);
            AudioManager.Play(Sfx.Click, 0.9f, 0.6f);
        }
        else if (Boosters.Count(kind) > 0)
        {
            Boosters.SetSelected(kind, true);
            AudioManager.Play(Sfx.Go, 1.2f, 0.6f);
        }
        else if (GoldWallet.TrySpend(GoldRules.BoosterPrice(kind)))
        {
            Boosters.Add(kind, 1);
            Boosters.SetSelected(kind, true);
            AudioManager.Play(Sfx.Buy);
        }
        else
        {
            GoldPill.Deny();
            Deny(i);
            return;
        }
        var rt = (RectTransform)slots[i].transform;
        rt.DOKill(true);
        rt.DOPunchScale(Vector3.one * 0.15f, 0.25f, 6, 0.6f).SetUpdate(true).SetLink(rt.gameObject);
        Refresh();
    }

    private void Deny(int i)
    {
        AudioManager.Play(Sfx.Deny);
        var rt = (RectTransform)slots[i].transform;
        rt.DOKill(true);
        rt.DOShakeAnchorPos(0.3f, new Vector2(12f, 0f), 18).SetUpdate(true).SetLink(rt.gameObject);
    }
}
