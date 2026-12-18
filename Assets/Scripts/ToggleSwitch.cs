using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ac/kapa dugmesi (telefon ayarlarindaki gibi): dokununca topuz kayar, yol rengi degisir (acik yesil, kapali kahve).
// Ayarlar ekraninda tik kutusu / acilir liste yerine kullanilir.
[RequireComponent(typeof(Button))]
public class ToggleSwitch : MonoBehaviour
{
    [SerializeField] private Image track;
    [SerializeField] private RectTransform knob;
    [SerializeField] private TextMeshProUGUI stateText;
    [SerializeField] private Color onColor = new Color(0.46f, 0.82f, 0.36f);
    [SerializeField] private Color offColor = new Color(0.55f, 0.36f, 0.3f);
    [SerializeField] private float knobTravel = 62f;

    private bool isOn = true;
    private bool wired;

    public event Action<bool> Changed;
    public bool IsOn => isOn;

    private void Awake() => Wire();

    private void Wire()
    {
        if (wired) return;
        wired = true;
        GetComponent<Button>().onClick.AddListener(() => Set(!isOn, true));
    }

    // notify = oyuncu dokundu: olay tetiklenir, topuz animasyonla kayar.
    public void Set(bool value, bool notify)
    {
        Wire();
        isOn = value;
        float x = value ? knobTravel : -knobTravel;
        Color color = value ? onColor : offColor;
        if (stateText != null) stateText.text = Loc.T(value ? "ON" : "OFF");
        if (knob != null)
        {
            knob.DOKill();
            if (notify)
            {
                knob.DOAnchorPosX(x, 0.22f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(knob.gameObject);
                knob.DOPunchScale(new Vector3(0.18f, -0.12f, 0f), 0.25f, 6).SetUpdate(true).SetLink(knob.gameObject);
            }
            else knob.anchoredPosition = new Vector2(x, knob.anchoredPosition.y);
        }
        if (track != null)
        {
            track.DOKill();
            if (notify) track.DOColor(color, 0.2f).SetUpdate(true).SetLink(track.gameObject);
            else track.color = color;
        }
        if (notify)
        {
            AudioManager.Play(Sfx.Click, value ? 1.15f : 0.9f, 0.6f);
            Changed?.Invoke(value);
            Haptics.Tap();
        }
    }
}
