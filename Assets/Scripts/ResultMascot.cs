using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Sonuc kartinin ortasindaki ROKO: kazaninca (ya da rekor kirinca) mutlu ziplar, kaybedince uzgun sallanir.
[RequireComponent(typeof(Image))]
public class ResultMascot : MonoBehaviour
{
    [SerializeField] private Sprite happy;
    [SerializeField] private Sprite sad;
    [Tooltip("Arkadaki yumusak isik (mutluyken altin, uzgunken soluk).")]
    [SerializeField] private Image glow;

    private Tween idle;
    private float baseY;
    private bool hasBase;

    public void Show(bool isHappy)
    {
        var image = GetComponent<Image>();
        Sprite face = isHappy ? happy : sad;
        gameObject.SetActive(face != null);
        if (face == null) return;
        image.sprite = face;
        if (glow != null)
            glow.color = isHappy ? new Color(1f, 0.82f, 0.35f, 0.55f) : new Color(0.75f, 0.8f, 0.95f, 0.3f);

        Transform t = transform;
        if (!hasBase) { baseY = t.localPosition.y; hasBase = true; }
        idle?.Kill();
        t.DOKill();
        t.localPosition = new Vector3(t.localPosition.x, baseY, t.localPosition.z);
        t.localScale = Vector3.zero;
        t.localRotation = Quaternion.identity;
        // Panel acilirken biraz gecikip "pop" ile gelir; sonra durumuna gore surekli kucuk bir hareket.
        t.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetDelay(0.3f).SetUpdate(true).SetLink(gameObject)
            .OnComplete(() =>
            {
                idle = isHappy
                    ? t.DOLocalMoveY(baseY + 14f, 0.45f).SetEase(Ease.OutQuad).SetLoops(-1, LoopType.Yoyo)
                    : t.DOLocalRotate(new Vector3(0f, 0f, -4f), 1.3f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
                idle.SetUpdate(true).SetLink(gameObject);
            });
    }
}
