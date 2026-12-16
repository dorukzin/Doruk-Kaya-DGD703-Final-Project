using UnityEngine;
using UnityEngine.UI;

// Centik / kamera deligi olan telefonlarda arayuzu guvenli alana iter (Screen.safeArea).
// Top: ust kenara yapisik eleman centik kadar asagi iner. Bottom: alt kenardaki eleman
// ev cubugu kadar yukari cikar. Stretch: tam ekran kutu ustten ve alttan daralir (icindekiler de birlikte).
// Arka plan resimlerine eklenmez: onlar centigin altina kadar uzanmaya devam eder.
[RequireComponent(typeof(RectTransform))]
public class SafeAreaShift : MonoBehaviour
{
    public enum Mode { Top, Bottom, Stretch }

    [SerializeField] private Mode mode = Mode.Top;

    private RectTransform rect;
    private Canvas canvas;
    private Vector2 basePosition;
    private Vector2 baseOffsetMin;
    private Vector2 baseOffsetMax;
    private Rect lastSafe;
    private Vector2Int lastScreen;
    private float lastScale;

    public void SetMode(Mode value) => mode = value;

    private void Awake()
    {
        rect = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        basePosition = rect.anchoredPosition;
        baseOffsetMin = rect.offsetMin;
        baseOffsetMax = rect.offsetMax;
    }

    private void OnEnable() => Apply(true);

    private void Update() => Apply(false);

    // Canvas olcegi CanvasScaler'in formulunden hesaplanir: sahne acilirken scaleFactor henuz
    // guncellenmemis olabilir, ama menu giris animasyonu ilk karede dogru konumu okumali.
    private float CanvasScale()
    {
        Canvas root = canvas != null ? canvas.rootCanvas : null;
        if (root == null) return 1f;
        if (root.GetComponent<AdaptiveCanvas>() != null) return ScreenFit.Scale(Screen.width, Screen.height);
        var scaler = root.GetComponent<CanvasScaler>();
        if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
            scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight &&
            scaler.referenceResolution.x > 0f && scaler.referenceResolution.y > 0f && Screen.width > 0 && Screen.height > 0)
        {
            float logWidth = Mathf.Log(Screen.width / scaler.referenceResolution.x, 2f);
            float logHeight = Mathf.Log(Screen.height / scaler.referenceResolution.y, 2f);
            return Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, scaler.matchWidthOrHeight));
        }
        return root.scaleFactor > 0f ? root.scaleFactor : 1f;
    }

    private void Apply(bool force)
    {
        if (rect == null) return;
        float scale = CanvasScale();
        Rect safe = Screen.safeArea;
        var screen = new Vector2Int(Screen.width, Screen.height);
        if (!force && safe == lastSafe && screen == lastScreen && Mathf.Approximately(scale, lastScale)) return;
        lastSafe = safe;
        lastScreen = screen;
        lastScale = scale;

        float top = Mathf.Max(0f, screen.y - safe.yMax) / scale;
        float bottom = Mathf.Max(0f, safe.yMin) / scale;

        switch (mode)
        {
            case Mode.Top:
                rect.anchoredPosition = basePosition + new Vector2(0f, -top);
                break;
            case Mode.Bottom:
                rect.anchoredPosition = basePosition + new Vector2(0f, bottom);
                break;
            case Mode.Stretch:
                rect.offsetMin = baseOffsetMin + new Vector2(0f, bottom);
                rect.offsetMax = baseOffsetMax + new Vector2(0f, -top);
                break;
        }
    }
}
