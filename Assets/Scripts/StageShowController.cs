using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// SAHNE SOVU: hikaye perdesinin piyano bolumu. Notalar yukaridan duser, cizgiye geldiginde
// ayni serideki tusa basilir. Kacirma limiti dolarsa sov durur. Mantik: StageJudge (testli).
public class StageShowController : MonoBehaviour
{
    private const string StarsPrefix = "StageStars_";

    [SerializeField] private RectTransform field;       // notalarin dustugu alan (alt kenari = vurus cizgisi)
    [SerializeField] private RectTransform keyboard;    // piyano tuslari
    [SerializeField] private RectTransform fxLayer;
    [SerializeField] private Sprite[] noteSprites;
    [SerializeField] private Sprite keySprite;
    [SerializeField] private Sprite ringSprite;
    [SerializeField] private Sprite burstSprite;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField] private TextMeshProUGUI missText;
    [SerializeField] private TextMeshProUGUI judgeText;
    [SerializeField] private TextMeshProUGUI centerText;
    [SerializeField] private Image progressFill;
    [SerializeField] private PanelAnimator resultPanel;
    [SerializeField] private TextMeshProUGUI resultTitle;
    [SerializeField] private TextMeshProUGUI resultInfo;
    [SerializeField] private TextMeshProUGUI resultReward;
    [SerializeField] private Image[] resultStars;
    [SerializeField] private Sprite starFull;
    [SerializeField] private Sprite starEmpty;

    private static readonly Color[] LaneColors =
    {
        new Color(1f, 0.42f, 0.42f), new Color(0.42f, 0.7f, 1f), new Color(1f, 0.85f, 0.35f),
        new Color(0.75f, 0.5f, 1f), new Color(1f, 0.6f, 0.3f),
    };
    private static readonly int[] LaneMidi = { 60, 62, 64, 65, 67 };
    private static readonly Key[] LaneKeys = { Key.S, Key.D, Key.F, Key.J, Key.K };

    private int act;
    private StageJudge judge;
    private float fall;
    private float time = -99f;
    private bool playing, done;
    private float endTime;
    private readonly Dictionary<int, Image> live = new Dictionary<int, Image>();
    private Image[] keys;
    private Image[] laneGlow;

    public static int BestStars(int act) => PlayerPrefs.GetInt(StarsPrefix + act, 0);

    private void Start()
    {
        Time.timeScale = 1f;
        act = Mathf.Clamp(GameSession.StageAct, 0, StageSongs.Count - 1);
        var song = StageSongs.Get(act);
        fall = StageSongs.FallTime(act);
        var notes = StageChart.Parse(song.Notes, song.Bpm, fall + 0.4f);
        judge = new StageJudge(notes, StageSongs.MissLimit(act));
        endTime = notes.Count > 0 ? notes[notes.Count - 1].Time + 0.8f : 1f;
        titleText.text = Loc.F("ACT {0}", act + 1) + " - " + song.Title;
        BuildLanes();
        RefreshHud();
        judgeText.text = "";
        comboText.text = "";
        resultPanel.gameObject.SetActive(false);
        Countdown();
    }

    // ------------------------------------------------------------ KURULUM

    private float LaneWidth => field.rect.width / StageChart.Lanes;
    private float LaneX(int lane) => (lane + 0.5f) * LaneWidth - field.rect.width * 0.5f;

    private void BuildLanes()
    {
        keys = new Image[StageChart.Lanes];
        laneGlow = new Image[StageChart.Lanes];
        for (int i = 0; i < StageChart.Lanes; i++)
        {
            var lane = NewImage("Lane" + i, field, null);
            lane.rectTransform.anchorMin = new Vector2(i / (float)StageChart.Lanes, 0f);
            lane.rectTransform.anchorMax = new Vector2((i + 1) / (float)StageChart.Lanes, 1f);
            lane.rectTransform.offsetMin = new Vector2(4f, 0f);
            lane.rectTransform.offsetMax = new Vector2(-4f, 0f);
            lane.color = new Color(0.06f, 0.03f, 0.08f, i % 2 == 0 ? 0.55f : 0.45f);
            laneGlow[i] = lane;

            var key = NewImage("Key" + i, keyboard, keySprite);
            key.type = Image.Type.Sliced;
            key.rectTransform.anchorMin = new Vector2(i / (float)StageChart.Lanes, 0f);
            key.rectTransform.anchorMax = new Vector2((i + 1) / (float)StageChart.Lanes, 1f);
            key.rectTransform.offsetMin = new Vector2(6f, 10f);
            key.rectTransform.offsetMax = new Vector2(-6f, -6f);
            key.color = new Color(0.97f, 0.94f, 0.88f);
            key.raycastTarget = true;
            // Tusun alt kenarinda hafif golge (fildisi piyano tusu gorunumu)
            var shadow = NewImage("Shadow", key.rectTransform, null);
            shadow.rectTransform.anchorMin = new Vector2(0f, 0f);
            shadow.rectTransform.anchorMax = new Vector2(1f, 0f);
            shadow.rectTransform.pivot = new Vector2(0.5f, 0f);
            shadow.rectTransform.sizeDelta = new Vector2(0f, 22f);
            shadow.color = new Color(0.72f, 0.66f, 0.58f);
            var dot = NewImage("Dot", key.rectTransform, noteSprites[i % noteSprites.Length]);
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.5f, 0.25f);
            dot.rectTransform.sizeDelta = Vector2.one * Mathf.Min(LaneWidth * 0.5f, 90f);
            var press = key.gameObject.AddComponent<StageKey>();
            int lane2 = i;
            press.Pressed = () => Press(lane2);
            keys[i] = key;
        }
        // Vurus cizgisi
        var line = NewImage("HitLine", field, null);
        line.rectTransform.anchorMin = new Vector2(0f, 0f);
        line.rectTransform.anchorMax = new Vector2(1f, 0f);
        line.rectTransform.sizeDelta = new Vector2(0f, 10f);
        line.rectTransform.anchoredPosition = new Vector2(0f, 0f);
        line.color = new Color(1f, 0.85f, 0.4f, 0.95f);
    }

    private static Image NewImage(string name, RectTransform parent, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var img = go.GetComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    private void Countdown()
    {
        var seq = DOTween.Sequence().SetLink(gameObject);
        centerText.text = Loc.T("Tap the keys when the notes reach the line!");
        centerText.transform.localScale = Vector3.one;
        seq.AppendInterval(1.8f);
        foreach (string s in new[] { "3", "2", "1" })
        {
            string label = s;
            seq.AppendCallback(() =>
            {
                centerText.text = label;
                centerText.transform.localScale = Vector3.one * 1.6f;
                centerText.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack);
                AudioManager.Play(Sfx.Countdown, 1f, 0.7f);
            });
            seq.AppendInterval(0.6f);
        }
        seq.AppendCallback(() =>
        {
            centerText.text = "";
            AudioManager.Play(Sfx.Go, 1f, 0.8f);
            time = 0f;
            playing = true;
        });
    }

    // ------------------------------------------------------------ OYUN DONGUSU

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb != null)
            for (int i = 0; i < LaneKeys.Length; i++)
                if (kb[LaneKeys[i]].wasPressedThisFrame) Press(i);

        if (!playing) return;
        time += Time.deltaTime;

        foreach (int i in judge.Advance(time)) OnMiss(i);
        SpawnAndMove();
        if (progressFill != null) progressFill.fillAmount = Mathf.Clamp01(time / endTime);

        if (judge.Failed || (judge.Finished && time >= endTime)) Finish();
    }

    private void SpawnAndMove()
    {
        float h = field.rect.height;
        var notes = judge.Notes;
        for (int i = 0; i < notes.Count; i++)
        {
            float ahead = notes[i].Time - time;
            if (ahead > fall + 0.1f) break;
            if (judge.Result(i) != StageJudgement.None) continue;
            if (!live.TryGetValue(i, out Image img))
            {
                img = NewImage("Note", field, noteSprites[notes[i].Lane % noteSprites.Length]);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                img.rectTransform.sizeDelta = Vector2.one * Mathf.Min(LaneWidth * 0.78f, 170f);
                live[i] = img;
            }
            img.rectTransform.anchoredPosition = new Vector2(LaneX(notes[i].Lane), ahead / fall * h);
        }
    }

    private void Press(int lane)
    {
        if (done) return;
        var key = keys[lane];
        key.rectTransform.DOKill(true);
        key.rectTransform.DOPunchScale(new Vector3(0f, -0.06f, 0f), 0.15f, 4).SetLink(key.gameObject);
        key.DOKill();
        key.color = Color.Lerp(Color.white, LaneColors[lane], 0.45f);
        key.DOColor(new Color(0.97f, 0.94f, 0.88f), 0.25f).SetLink(key.gameObject);
        laneGlow[lane].DOKill();
        laneGlow[lane].color = new Color(LaneColors[lane].r, LaneColors[lane].g, LaneColors[lane].b, 0.35f);
        laneGlow[lane].DOColor(new Color(0.06f, 0.03f, 0.08f, lane % 2 == 0 ? 0.55f : 0.45f), 0.3f).SetLink(laneGlow[lane].gameObject);

        if (!playing)
        {
            AudioManager.Play(Sfx.PianoNote, Pitch(LaneMidi[lane]), 0.6f);
            return;
        }
        StageJudgement j = judge.Tap(lane, time, out int index);
        int midi = index >= 0 ? judge.Notes[index].Midi : LaneMidi[lane];
        AudioManager.Play(Sfx.PianoNote, Pitch(midi), j == StageJudgement.None ? 0.35f : 0.9f);
        if (j == StageJudgement.None) return;

        if (live.TryGetValue(index, out Image img))
        {
            live.Remove(index);
            Vector2 at = img.rectTransform.anchoredPosition;
            img.rectTransform.anchoredPosition = new Vector2(at.x, 0f);
            DOTween.Sequence()
                .Append(img.rectTransform.DOScale(1.5f, 0.18f).SetEase(Ease.OutQuad))
                .Join(img.DOFade(0f, 0.18f))
                .SetLink(img.gameObject)
                .OnComplete(() => Destroy(img.gameObject));
            Ring(new Vector2(at.x, 0f), LaneColors[lane]);
        }
        ShowJudge(j == StageJudgement.Perfect ? "PERFECT!" : "GOOD", j == StageJudgement.Perfect ? new Color(1f, 0.86f, 0.35f) : new Color(0.55f, 0.95f, 0.6f));
        RefreshHud();
    }

    private static float Pitch(int midi) => Mathf.Pow(2f, (midi - 69) / 12f);

    private void Ring(Vector2 at, Color color)
    {
        var ring = NewImage("HitRing", field, ringSprite);
        ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        ring.rectTransform.anchoredPosition = at;
        ring.rectTransform.sizeDelta = Vector2.one * LaneWidth;
        ring.color = color;
        DOTween.Sequence()
            .Append(ring.rectTransform.DOScale(1.4f, 0.3f).From(0.5f))
            .Join(ring.DOFade(0f, 0.3f))
            .SetLink(ring.gameObject)
            .OnComplete(() => Destroy(ring.gameObject));
        if (fxLayer != null)
        {
            Vector3 world = field.TransformPoint(new Vector3(at.x, at.y + field.rect.yMin, 0f));
            Vector2 local = fxLayer.InverseTransformPoint(world);
            UIBurst.Spawn(fxLayer, local - new Vector2(0f, fxLayer.rect.yMin), burstSprite, color, 6, 90f);
        }
    }

    private void OnMiss(int index)
    {
        if (live.TryGetValue(index, out Image img))
        {
            live.Remove(index);
            img.color = new Color(0.5f, 0.3f, 0.3f, 1f);
            DOTween.Sequence()
                .Append(img.rectTransform.DOAnchorPosY(img.rectTransform.anchoredPosition.y - 80f, 0.3f))
                .Join(img.DOFade(0f, 0.3f))
                .SetLink(img.gameObject)
                .OnComplete(() => Destroy(img.gameObject));
        }
        AudioManager.Play(Sfx.Deny, 1f, 0.5f);
        ShowJudge("MISS", new Color(1f, 0.4f, 0.4f));
        missText.transform.DOKill(true);
        missText.transform.DOPunchScale(Vector3.one * 0.3f, 0.3f, 6).SetLink(missText.gameObject);
        RefreshHud();
    }

    private void ShowJudge(string key, Color color)
    {
        judgeText.text = Loc.T(key);
        judgeText.color = color;
        judgeText.transform.DOKill(true);
        judgeText.transform.localScale = Vector3.one * 1.3f;
        judgeText.transform.DOScale(1f, 0.2f).SetLink(judgeText.gameObject);
    }

    private void RefreshHud()
    {
        missText.text = Loc.F("MISSES {0}/{1}", judge.Misses, judge.MissLimit);
        comboText.text = judge.Combo >= 3 ? Loc.F("COMBO {0}", judge.Combo) : "";
    }

    // ------------------------------------------------------------ SONUC

    private void Finish()
    {
        if (done) return;
        done = true;
        playing = false;
        bool win = !judge.Failed;
        int stars = judge.Stars;
        int reward = 0;
        if (win)
        {
            if (!StoryPage.IsRead(act))
            {
                reward = StoryBook.Reward(act);
                PlayerData.AddNotes(reward);
                StoryPage.MarkRead(act);
            }
            if (stars > BestStars(act)) PlayerPrefs.SetInt(StarsPrefix + act, stars);
            PlayerPrefs.Save();
            AudioManager.Play(Sfx.PianoChord, 1f, 0.9f);
        }
        else AudioManager.Play(Sfx.GameOver, 1f, 0.8f);

        resultTitle.text = Loc.T(win ? "SHOW COMPLETE!" : "SHOW STOPPED!");
        resultInfo.text = win
            ? Loc.F("ACCURACY {0}%", Mathf.RoundToInt(judge.Accuracy * 100f)) + "\n" + Loc.F("BEST COMBO {0}", judge.BestCombo)
            : Loc.T("Too many missed notes. Try again!");
        resultReward.text = reward > 0 ? "+" + reward : "";
        for (int i = 0; i < resultStars.Length; i++)
        {
            resultStars[i].sprite = i < stars ? starFull : starEmpty;
            resultStars[i].transform.localScale = Vector3.zero;
            resultStars[i].transform.DOScale(1f, 0.35f).SetDelay(0.4f + 0.2f * i).SetEase(Ease.OutBack).SetLink(resultStars[i].gameObject);
        }
        DOVirtual.DelayedCall(0.6f, () => resultPanel.Open()).SetLink(gameObject);
    }

    public void Retry() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    public void GoToMainMenu() => SceneManager.LoadScene("MainMenu");
}

// Piyano tusu: dokunuldugu anda (birakmayi beklemeden) haber verir.
public class StageKey : MonoBehaviour, IPointerDownHandler
{
    public System.Action Pressed;
    public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke();
}
