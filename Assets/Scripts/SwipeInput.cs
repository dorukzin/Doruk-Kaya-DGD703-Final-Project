using UnityEngine;
using UnityEngine.EventSystems;

// Parmak kaydirma: ekranda saga ya da sola kaydirinca top o yone bir serit gecer.
// Parmak kaldirilmadan devam edilirse her esik mesafesinde bir serit daha gecer (iki serit tek hamlede).
// Gorunmez, tam ekran bir Image uzerinde calisir; Pause butonu ustte oldugu icin onu engellemez.
// Fareyle surukleme de ayni sekilde calisir, PC'de ayrica A/D ve ok tuslari var (PlayerOrb).
public class SwipeInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private PlayerOrb player;
    [Tooltip("Ekran genisliginin bu orani kadar kaydirma = bir serit.")]
    [SerializeField] private float thresholdRatio = 0.07f;

    private Vector2 anchor;
    private bool tracking;

    public void OnPointerDown(PointerEventData eventData)
    {
        anchor = eventData.position;
        tracking = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!tracking || player == null || player.UserBlocked) return;

        Vector2 delta = eventData.position - anchor;
        float threshold = Screen.width * thresholdRatio;
        if (Mathf.Abs(delta.x) < threshold || Mathf.Abs(delta.x) < Mathf.Abs(delta.y)) return;

        player.Move(delta.x > 0f ? 1 : -1);
        anchor = eventData.position;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        tracking = false;
    }
}
