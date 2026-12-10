using DG.Tweening;
using UnityEngine;

// Juice: basligin yavasca "nefes almasi" (sonsuz, ileri-geri olcekleme).
public class TitleBreathe : MonoBehaviour
{
    [SerializeField] private float scaleAmount = 1.06f;
    [SerializeField] private float duration = 1.4f;

    private void Start()
    {
        transform.DOScale(transform.localScale * scaleAmount, duration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetLink(gameObject); // obje yok olunca tween de oldurulur
    }
}
