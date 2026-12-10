using DG.Tweening;
using UnityEngine;

// Menude parlayan topu 3 serit arasinda ziplatir: oyunun ana hareketini (serit degistirme) tanitir.
[RequireComponent(typeof(RectTransform))]
public class OrbHop : MonoBehaviour
{
    [SerializeField] private float laneSpacing = 270f;
    [SerializeField] private float hopInterval = 1.1f;
    [SerializeField] private float hopDuration = 0.3f;

    private RectTransform rect;
    private int lane;
    private int direction = 1;

    private void Start()
    {
        rect = (RectTransform)transform;
        DOTween.Sequence()
            .AppendInterval(hopInterval)
            .AppendCallback(Hop)
            .SetLoops(-1)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void Hop()
    {
        if (lane + direction > 1 || lane + direction < -1) direction = -direction;
        lane += direction;

        rect.DOKill();
        rect.localScale = Vector3.one;
        float targetX = lane * laneSpacing;
        DOTween.To(() => rect.anchoredPosition.x,
                x => rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y),
                targetX, hopDuration)
            .SetEase(Ease.OutBack)
            .SetTarget(rect)
            .SetUpdate(true)
            .SetLink(gameObject);
        rect.DOPunchScale(new Vector3(0.3f, -0.2f, 0f), hopDuration, 6, 0.8f)
            .SetUpdate(true)
            .SetLink(gameObject);
    }
}
