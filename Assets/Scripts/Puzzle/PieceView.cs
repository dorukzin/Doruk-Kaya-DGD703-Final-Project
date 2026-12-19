using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Tahtadaki tek bir tasin gorunumu: renkli nota ya da renksiz guclendirme esyasi (hoparlor, amfi, pena).
public class PieceView : MonoBehaviour
{
    [SerializeField] private Image body;
    [SerializeField] private Image overlay;

    public RectTransform Rect => (RectTransform)transform;
    public Piece Piece { get; private set; }

    private Tween idle;

    public void Set(Piece piece, PuzzleArt art)
    {
        Piece = piece;
        Idle(piece.Special == Special.Smoke);
        if (piece.IsSpecial)
        {
            body.sprite = art.SpecialSprite(piece.Special);
            body.color = Color.white;
            overlay.enabled = false;
            return;
        }
        body.sprite = art.ColorSprite(piece.Color);
        body.color = Color.white;
        Sprite mark = art.SpecialSprite(piece.Special);
        overlay.enabled = mark != null;
        overlay.sprite = mark;
    }

    // Juice: sis bombasi tahtada hafifce sisip sallanir (fitili yanan bir bomba gibi).
    private void Idle(bool on)
    {
        idle?.Kill();
        RectTransform t = body.rectTransform;
        t.localScale = Vector3.one;
        t.localRotation = Quaternion.identity;
        if (!on) return;
        idle = DOTween.Sequence()
            .Append(t.DOScale(1.09f, 0.45f).SetEase(Ease.InOutSine))
            .Join(t.DOLocalRotate(new Vector3(0f, 0f, 6f), 0.45f).SetEase(Ease.InOutSine))
            .Append(t.DOScale(1f, 0.45f).SetEase(Ease.InOutSine))
            .Join(t.DOLocalRotate(new Vector3(0f, 0f, -6f), 0.45f).SetEase(Ease.InOutSine))
            .SetLoops(-1)
            .SetLink(gameObject);
    }
}
