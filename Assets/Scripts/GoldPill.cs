using DG.Tweening;
using TMPro;
using UnityEngine;

// Altin plak sayaci (ana ekran ve magaza). Bakiye degisince sayarak guncellenir; yetmeyince kirmizi yanip soner.
public class GoldPill : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private Color normal = new Color(1f, 0.85f, 0.35f);
    [SerializeField] private Color deny = new Color(1f, 0.43f, 0.37f);

    private int shown = -1;

    public static event System.Action DenyAll;

    public static void Deny() => DenyAll?.Invoke();

    private void OnEnable()
    {
        GoldWallet.Changed += Refresh;
        DenyAll += Flash;
        Refresh();
    }

    private void OnDisable()
    {
        GoldWallet.Changed -= Refresh;
        DenyAll -= Flash;
    }

    private void Refresh()
    {
        if (text == null) return;
        int target = GoldWallet.Plates;
        if (shown < 0 || !isActiveAndEnabled)
        {
            shown = target;
            text.text = target.ToString();
            return;
        }
        DOTween.Kill(this);
        DOTween.To(() => shown, v => { shown = v; text.text = v.ToString(); }, target, 0.5f)
            .SetEase(Ease.OutQuad).SetUpdate(true).SetTarget(this).SetLink(gameObject);
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * 0.12f, 0.3f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
    }

    private void Flash()
    {
        if (text == null) return;
        text.DOKill();
        text.color = deny;
        text.DOColor(normal, 0.5f).SetUpdate(true).SetLink(text.gameObject);
        var rt = (RectTransform)transform;
        rt.DOKill(true);
        rt.DOPunchAnchorPos(new Vector2(18f, 0f), 0.35f, 12, 0.6f).SetUpdate(true).SetLink(gameObject);
    }
}
