using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Kopuk tel engeli: seridin teli burada kopmus, iki ucu kivrilmis, uclari kizgin pembe parliyor.
// Teldeki bosluk GameManager -> LaneField -> GuitarString ile acilir; bu script sadece
// kopuk uclari canlandirir: yavasca sallanirlar, uclar ve arkadaki hale sakin bir nabizla parlar.
// Hizli titreme yok (goz yormasin).
public class BrokenString : MonoBehaviour
{
    [SerializeField] private RectTransform topEnd;
    [SerializeField] private RectTransform bottomEnd;
    [SerializeField] private Graphic[] wires;
    [SerializeField] private Graphic[] tips;
    [SerializeField] private Graphic halo;
    [SerializeField] private float swayAngle = 7f;
    [SerializeField] private float swaySpeed = 2.2f;

    private float seed;
    private float tipAlpha = 1f;
    private float haloAlpha = 0.3f;

    private void Awake()
    {
        seed = Random.value * 10f;
        if (tips.Length > 0) tipAlpha = tips[0].color.a;
        if (halo != null) haloAlpha = halo.color.a;
    }

    public void SetWireColor(Color color)
    {
        foreach (Graphic wire in wires) wire.color = new Color(color.r, color.g, color.b, wire.color.a);
    }

    // Juice: oyuncu carpinca kopuk uclar sicrar.
    public void Flare()
    {
        foreach (RectTransform end in new[] { topEnd, bottomEnd })
        {
            end.DOKill(true);
            end.DOPunchScale(Vector3.one * 0.5f, 0.35f, 6, 0.6f).SetLink(gameObject);
        }
    }

    private void Update()
    {
        float t = Time.time * swaySpeed + seed;
        topEnd.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t) * swayAngle);
        bottomEnd.localEulerAngles = new Vector3(0f, 0f, 180f + Mathf.Sin(t * 1.13f + 1.7f) * swayAngle);

        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 1.4f);
        foreach (Graphic tip in tips) SetAlpha(tip, tipAlpha * (0.65f + 0.35f * pulse));
        if (halo != null) SetAlpha(halo, haloAlpha * (0.75f + 0.25f * pulse));
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
