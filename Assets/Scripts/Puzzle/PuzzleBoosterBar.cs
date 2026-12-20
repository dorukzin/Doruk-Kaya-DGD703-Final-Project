using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tahtanin altindaki karakter guclendirmeleri: DJ (remiks), Cadi (tek kare), Saksafoncu (2 satir), Korgi (2 sutun).
// Her bolumde her birinden 1 hak gelir; kullanilinca kart sonuk kalir. Secilen kart parlar ve ziplar.
public class PuzzleBoosterBar : MonoBehaviour
{
    public const int Remix = 0, Cell = 1, Rows = 2, Columns = 3;

    [SerializeField] private Button[] buttons;
    [SerializeField] private RectTransform[] icons;
    [SerializeField] private TextMeshProUGUI[] counts;
    [SerializeField] private Image[] glows;
    [SerializeField] private CanvasGroup group;

    public event Action<int> Pressed;

    private readonly Tween[] bob = new Tween[4];
    private int armed = -1;

    private void Awake()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int k = i;
            if (buttons[i] != null) buttons[i].onClick.AddListener(() => Pressed?.Invoke(k));
            if (glows != null && i < glows.Length && glows[i] != null) glows[i].color = new Color(1f, 0.85f, 0.35f, 0f);
        }
    }

    public Sprite IconOf(int i) => icons[i] != null ? icons[i].GetComponent<Image>().sprite : null;
    public RectTransform IconRect(int i) => icons[i];

    public void SetCount(int i, int left)
    {
        if (counts[i] != null) counts[i].text = left.ToString();
        if (counts[i] != null) counts[i].transform.parent.gameObject.SetActive(left > 0);
        var img = icons[i] != null ? icons[i].GetComponent<Image>() : null;
        if (img != null) img.color = left > 0 ? Color.white : new Color(0.45f, 0.42f, 0.42f, 0.6f);
        if (buttons[i] != null) buttons[i].interactable = left > 0;
    }

    // Hedef secilirken kart parlar ve hafifce ziplar; -1 hepsini sondurur.
    public void SetArmed(int index)
    {
        armed = index;
        for (int i = 0; i < icons.Length; i++)
        {
            bool on = i == index;
            bob[i]?.Kill();
            if (icons[i] == null) continue;
            icons[i].localScale = Vector3.one;
            icons[i].anchoredPosition = new Vector2(icons[i].anchoredPosition.x, 0f);
            if (on)
                bob[i] = icons[i].DOAnchorPosY(14f, 0.32f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(icons[i].gameObject);
            if (glows != null && i < glows.Length && glows[i] != null)
            {
                glows[i].DOKill();
                glows[i].DOFade(on ? 0.85f : 0f, 0.2f).SetLink(glows[i].gameObject);
            }
        }
    }

    public int Armed => armed;

    // Kart kullanilinca "pop".
    public void Pop(int i)
    {
        if (icons[i] == null) return;
        icons[i].DOKill(true);
        icons[i].DOPunchScale(Vector3.one * 0.3f, 0.35f, 7, 0.6f).SetLink(icons[i].gameObject);
    }

    // Hak bitmisken dokunulursa kart sallanir.
    public void Deny(int i)
    {
        if (icons[i] == null) return;
        icons[i].DOKill(true);
        icons[i].DOShakeAnchorPos(0.3f, new Vector2(12f, 0f), 18).SetLink(icons[i].gameObject);
    }

    public void SetInteractable(bool on)
    {
        if (group != null) group.interactable = on;
    }
}
