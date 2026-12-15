using UnityEngine;
using UnityEngine.UI;

// Tahtadaki tek bir tasin gorunumu: renkli nota ya da renksiz guclendirme esyasi (hoparlor, amfi, pena).
public class PieceView : MonoBehaviour
{
    [SerializeField] private Image body;
    [SerializeField] private Image overlay;

    public RectTransform Rect => (RectTransform)transform;
    public Piece Piece { get; private set; }

    public void Set(Piece piece, PuzzleArt art)
    {
        Piece = piece;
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
}
