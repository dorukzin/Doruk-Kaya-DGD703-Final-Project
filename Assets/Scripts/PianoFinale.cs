using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 50. bolum (GRAND FINALE: THE PIANO) icin sinematik ve sahne giydirme.
// Sinematik: karanlikta spot isigi altinda kuyruklu piyano yukselir, kapagi (sol mentesesinden) acilir,
// akor calar ve kamera piyanonun icine dalar. Ekrana dokununca atlanir.
// Giydirme: gitar sapi yerine piyanonun ici (ahsap tabla + altin cerceve), altta klavye, teller altin rengi.
public class PianoFinale : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform piano;
    [SerializeField] private RectTransform lid;
    [SerializeField] private Graphic spotlight;
    [SerializeField] private Graphic flash;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI subtitle;
    [SerializeField] private TextMeshProUGUI skipText;
    [SerializeField] private Button skipButton;

    [Header("Piyanonun ici (oyun sahnesi)")]
    [SerializeField] private Texture2D interiorTexture;
    [SerializeField] private Sprite keyboardSprite;
    [SerializeField] private Color bassString = new Color(0.86f, 0.6f, 0.3f);
    [SerializeField] private Color trebleString = new Color(1f, 0.88f, 0.55f);

    private Action onDone;
    private Sequence sequence;
    private bool finished;

    private void Awake()
    {
        // Sahnede kapali durur; Play ilk acisinda Awake calisir.
        if (skipButton != null) skipButton.onClick.AddListener(Skip);
    }

    // Gitarin sapini ve tellerini piyanonun icine cevirir.
    public void DressStage(GuitarNeck neck, LaneField lanes)
    {
        if (neck != null) neck.ApplyCustom(interiorTexture, keyboardSprite);
        if (lanes != null) lanes.SetStringColors(bassString, trebleString);
    }

    public void Play(Action done)
    {
        onDone = done;
        finished = false;
        gameObject.SetActive(true);
        group.alpha = 1f;
        group.blocksRaycasts = true;
        piano.localScale = Vector3.one * 0.55f;
        piano.anchoredPosition = new Vector2(0f, -260f);
        lid.localScale = Vector3.one;
        SetAlpha(spotlight, 0f);
        SetAlpha(flash, 0f);
        title.alpha = 0f;
        subtitle.alpha = 0f;
        skipText.alpha = 0f;

        sequence = DOTween.Sequence().SetLink(gameObject);
        // 1) Spot yanar, piyano karanliktan yukselir.
        sequence.Append(spotlight.DOFade(0.55f, 0.6f));
        sequence.Join(piano.DOAnchorPos(Vector2.zero, 0.9f).SetEase(Ease.OutCubic));
        sequence.Join(piano.DOScale(0.9f, 0.9f).SetEase(Ease.OutBack));
        sequence.Join(skipText.DOFade(0.6f, 0.6f).SetDelay(0.4f));
        // 2) Baslik.
        sequence.Append(title.DOFade(1f, 0.35f));
        sequence.Join(title.rectTransform.DOPunchScale(Vector3.one * 0.25f, 0.45f, 6));
        sequence.Append(subtitle.DOFade(1f, 0.3f));
        // 3) Kapak acilir, akor calar.
        sequence.AppendCallback(() => AudioManager.Play(Sfx.PianoChord));
        sequence.Append(lid.DOScaleX(0.08f, 0.9f).SetEase(Ease.InOutCubic));
        sequence.Join(spotlight.DOFade(0.85f, 0.9f));
        sequence.AppendInterval(0.25f);
        // 4) Kamera piyanonun icine dalar, isik patlar.
        sequence.Append(piano.DOScale(7f, 1.05f).SetEase(Ease.InCubic));
        sequence.Join(title.DOFade(0f, 0.4f));
        sequence.Join(subtitle.DOFade(0f, 0.4f));
        sequence.Join(skipText.DOFade(0f, 0.3f));
        sequence.Insert(sequence.Duration() - 0.35f, flash.DOFade(1f, 0.35f));
        sequence.OnComplete(Finish);
    }

    private void Skip()
    {
        if (finished) return;
        sequence?.Kill();
        SetAlpha(flash, 1f);
        Finish();
    }

    // Isik patlamasindan sonra ortu yavasca kalkar; oyun arkada baslamis olur.
    private void Finish()
    {
        if (finished) return;
        finished = true;
        group.blocksRaycasts = false;
        group.DOFade(0f, 0.6f).SetLink(gameObject).OnComplete(() => gameObject.SetActive(false));
        onDone?.Invoke();
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        if (graphic == null) return;
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
