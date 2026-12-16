using UnityEngine;
using UnityEngine.UI;

// Canvas'in olcegini ekran sekline gore secer (ScreenFit): telefonda genislige, iPad'de yukseklige oturur.
[RequireComponent(typeof(CanvasScaler))]
public class AdaptiveCanvas : MonoBehaviour
{
    private CanvasScaler scaler;

    private void Awake()
    {
        scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ScreenFit.Width, ScreenFit.Height);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        Apply();
    }

    private void Update() => Apply();

    private void Apply()
    {
        float match = ScreenFit.Match(Screen.width, Screen.height);
        if (!Mathf.Approximately(scaler.matchWidthOrHeight, match)) scaler.matchWidthOrHeight = match;
    }
}
