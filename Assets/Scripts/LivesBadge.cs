using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

// Ana menudeki can rozeti: kalp + sayi, altinda sonraki canin sayaci (mm:ss), dolu ise FULL, sinirsizsa ∞ ve kalan sure.
// "Can yok" panelindeki sayac da ayni bileseni kullanir (countText bos birakilabilir).
public class LivesBadge : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI countText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private RectTransform heart;
    [SerializeField] private string timerFormat = "{0}";

    private float nextTick;
    private int shownCount = -1;

    private void OnEnable()
    {
        Lives.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        Lives.Changed -= Refresh;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextTick) return;
        Refresh();
    }

    public void Refresh()
    {
        nextTick = Time.unscaledTime + 1f;
        bool unlimited = Lives.IsUnlimited;
        int count = Lives.Count;
        if (countText != null)
        {
            countText.text = unlimited ? "∞" : count.ToString();
            if (shownCount >= 0 && shownCount != count && heart != null)
            {
                heart.DOKill(true);
                heart.DOPunchScale(Vector3.one * 0.3f, 0.3f, 6, 0.5f).SetUpdate(true).SetLink(heart.gameObject);
            }
        }
        shownCount = count;
        if (timerText == null) return;
        if (unlimited) timerText.text = Format(Lives.UnlimitedLeft);
        else if (count >= LivesClock.Max) timerText.text = Loc.T("FULL");
        else timerText.text = string.Format(Loc.T(timerFormat), Format(Lives.NextLifeIn));
    }

    public static string Format(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes:00}:{t.Seconds:00}";
    }
}
