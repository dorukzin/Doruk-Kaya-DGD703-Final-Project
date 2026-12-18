using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Oyuncu: gitar telleri arasinda ziplayan parlayan top. Tel sayisi oyun sirasinda artabilir,
// bu yuzden x konumu her karede LaneField'dan okunur (teller kayinca top da kayar).
// Top bir tele konunca o tel tinlar ve kendi notasi calar (E A D G B e).
// Mobil: SwipeInput (parmak kaydirma). PC: A/D veya sol/sag ok tuslari.
// Kalkan ve miknatis guclendirmelerinin gorselleri de burada.
[RequireComponent(typeof(RectTransform))]
public class PlayerOrb : MonoBehaviour
{
    [SerializeField] private LaneField lanes;
    [SerializeField] private float hopDuration = 0.12f;
    [SerializeField] private float invulnerableTime = 1f;
    [SerializeField] private Graphic core;
    [SerializeField] private Graphic shieldRing;
    [SerializeField] private Graphic magnetAura;

    private RectTransform rect;
    private int lane;
    private float visualLane;
    private Tween hopTween;
    private float invulnerableUntil;
    private Tween magnetPulse;

    public int Lane => lane;
    public bool IsInvulnerable => Time.time < invulnerableUntil;
    public bool HasShield { get; private set; }
    public bool InputEnabled { get; set; } = true;
    // ROKO demosu: oyuncunun kaydirmasi/tuslari yok sayilir, top otopilotla oynar.
    public bool UserBlocked { get; set; }
    // REGULAR'daki "ters kontrol" bolumleri: sola kaydirinca saga gider.
    public bool Reversed { get; set; }
    public float Y => rect.anchoredPosition.y;
    public Vector2 Position => rect.anchoredPosition;

    private void Awake()
    {
        rect = (RectTransform)transform;
        if (shieldRing != null) shieldRing.gameObject.SetActive(false);
        if (magnetAura != null) magnetAura.gameObject.SetActive(false);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || UserBlocked) return;

        if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame) Move(-1);
        if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) Move(1);
    }

    private void LateUpdate()
    {
        if (lanes == null || lanes.Count == 0) return;
        rect.anchoredPosition = new Vector2(lanes.XAt(visualLane), rect.anchoredPosition.y);
    }

    public void SetLane(int value)
    {
        hopTween?.Kill();
        lane = value;
        visualLane = value;
    }

    // Sola serit eklenince butun serit numaralari bir kayar; top yerinde kalir.
    public void ShiftLane(int delta)
    {
        hopTween?.Kill();
        lane += delta;
        visualLane += delta;
        if (!Mathf.Approximately(visualLane, lane)) HopTo(lane, hopDuration * 0.5f);
    }

    // Her serit degisiminden once sorulur (false = hareket yok). PUZZLE bolumleri hamle sayar.
    public Func<bool> BeforeMove;

    public void Move(int direction)
    {
        if (!InputEnabled || Time.timeScale == 0f || lanes == null || lanes.Count == 0) return;
        if (Reversed) direction = -direction;

        int target = Mathf.Clamp(lane + direction, 0, lanes.Count - 1);
        rect.DOKill(true);
        rect.localScale = Vector3.one;

        if (target == lane)
        {
            // Kenara carpti: kucuk bir "hayir" titremesi, tel hafifce sallanir.
            rect.DOPunchScale(new Vector3(-0.15f, 0.1f, 0f), 0.15f, 6, 0.6f).SetLink(gameObject);
            lanes.Pluck(lane, 3f);
            return;
        }

        // PUZZLE bolumu: hamle hakki bittiyse top yerinde titrer.
        if (BeforeMove != null && !BeforeMove())
        {
            rect.DOShakeAnchorPos(0.25f, new Vector2(14f, 0f), 18, 0f).SetLink(gameObject);
            return;
        }

        lane = target;
        AudioManager.Play(Sfx.Hop, lanes.Pitch(lane), 0.55f);
        lanes.Pluck(lane, 9f);
        HopTo(lane, hopDuration);
        // Juice: ziplarken yatay uzayip dikey ezilir (squash & stretch).
        rect.DOPunchScale(new Vector3(0.3f, -0.2f, 0f), hopDuration * 1.6f, 6, 0.8f).SetLink(gameObject);
    }

    private void HopTo(int target, float duration)
    {
        hopTween?.Kill();
        hopTween = DOTween.To(() => visualLane, value => visualLane = value, target, duration)
            .SetEase(Ease.OutQuad)
            .SetLink(gameObject);
    }

    // Juice: top yukaridan cizginin ustune duser, ezilir ve geri toplanir (Restart'ta oyunun acilisi).
    public void Drop(float height, float duration, Action onLanded)
    {
        rect.DOKill(true);
        float groundY = rect.anchoredPosition.y;
        SetY(groundY + height);
        DOTween.To(() => rect.anchoredPosition.y, SetY, groundY, duration)
            .SetEase(Ease.InQuad)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                rect.DOPunchScale(new Vector3(0.45f, -0.35f, 0f), 0.35f, 6, 0.7f).SetLink(gameObject);
                onLanded?.Invoke();
            });
    }

    private void SetY(float y)
    {
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }

    // Engele carpinca: kisa sureli dokunulmazlik, top yanip soner ve buyuk punch yapar.
    public void Hit()
    {
        invulnerableUntil = Time.time + invulnerableTime;

        rect.DOKill(true);
        rect.localScale = Vector3.one;
        rect.DOPunchScale(Vector3.one * 0.5f, 0.3f, 8, 0.8f).SetLink(gameObject);

        if (core == null) return;
        DOTween.Kill(core);
        // Yavas yanip sonme (hizli flas goz yorar).
        int blinks = Mathf.Max(2, Mathf.RoundToInt(invulnerableTime / 0.16f));
        if (blinks % 2 == 1) blinks++;
        DOTween.To(() => core.color.a, alpha => SetAlpha(core, alpha), 0.3f, invulnerableTime / blinks)
            .SetLoops(blinks, LoopType.Yoyo)
            .SetTarget(core)
            .SetLink(gameObject)
            .OnComplete(() => SetAlpha(core, 1f));
    }

    public void SetShield(bool on)
    {
        HasShield = on;
        if (shieldRing == null) return;

        Transform ring = shieldRing.transform;
        ring.DOKill();
        if (on)
        {
            shieldRing.gameObject.SetActive(true);
            ring.localScale = Vector3.zero;
            ring.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(gameObject);
        }
        else
        {
            // Kalkan kirilinca buyuyup kaybolur ve kisa bir dokunulmazlik verir.
            invulnerableUntil = Time.time + 0.6f;
            ring.DOScale(1.8f, 0.25f).SetEase(Ease.OutQuad).SetLink(gameObject)
                .OnComplete(() => shieldRing.gameObject.SetActive(false));
        }
    }

    public void SetMagnet(bool on)
    {
        if (magnetAura == null) return;
        magnetPulse?.Kill();
        magnetAura.gameObject.SetActive(on);
        if (!on) return;

        Transform aura = magnetAura.transform;
        aura.localScale = Vector3.one * 0.9f;
        magnetPulse = aura.DOScale(1.1f, 0.4f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject);
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
