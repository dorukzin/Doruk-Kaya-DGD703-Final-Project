using UnityEngine.EventSystems;
using UnityEngine.UI;

// Sayfanin icindeki dikey liste (bolum haritasi, liderlik tablosu, arkadaslar).
// Parmak daha cok yatay giderse surukleme ust objeye (MenuPager) gecer; boylece liste
// uzerinden de sayfa degistirilebilir, dikey kaydirma da bozulmaz.
public class NestedScrollRect : ScrollRect
{
    private bool routeToParent;

    public override void OnInitializePotentialDrag(PointerEventData eventData)
    {
        ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, eventData, ExecuteEvents.initializePotentialDrag);
        base.OnInitializePotentialDrag(eventData);
    }

    public override void OnBeginDrag(PointerEventData eventData)
    {
        float dx = System.Math.Abs(eventData.delta.x);
        float dy = System.Math.Abs(eventData.delta.y);
        routeToParent = vertical && !horizontal ? dx > dy : !vertical && horizontal && dy > dx;

        if (routeToParent) ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, eventData, ExecuteEvents.beginDragHandler);
        else base.OnBeginDrag(eventData);
    }

    public override void OnDrag(PointerEventData eventData)
    {
        if (routeToParent) ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, eventData, ExecuteEvents.dragHandler);
        else base.OnDrag(eventData);
    }

    public override void OnEndDrag(PointerEventData eventData)
    {
        if (routeToParent) ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, eventData, ExecuteEvents.endDragHandler);
        else base.OnEndDrag(eventData);
        routeToParent = false;
    }
}
