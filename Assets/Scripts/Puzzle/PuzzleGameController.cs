using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// NORMAL mod eslestirme bolumu: tahtayi kurar, hamleleri isler, kazanma/kaybetme ve sonuc paneli.
public class PuzzleGameController : MonoBehaviour
{
    private enum State { Intro, Playing, Finale, Offer, Over }
    private enum PrimaryAction { Next, Retry, Continue }

    private const float ClickDelay = 0.12f;

    [SerializeField] private PuzzleBoardView view;
    [Tooltip("Tahtanin altindaki karakter guclendirmeleri (DJ, Cadi, Saksafoncu, Korgi).")]
    [SerializeField] private PuzzleBoosterBar boosterBar;
    [SerializeField] private PuzzleHud hud;
    [SerializeField] private TextMeshProUGUI bannerText;
    [SerializeField] private TextMeshProUGUI goalIntroText;
    [SerializeField] private PanelAnimator pausePanel;
    [SerializeField] private PanelAnimator settingsPanel;
    [SerializeField] private PanelAnimator resultPanel;
    [SerializeField] private TextMeshProUGUI resultTitle;
    [SerializeField] private TextMeshProUGUI resultInfo;
    [SerializeField] private TextMeshProUGUI resultScore;
    [SerializeField] private TextMeshProUGUI resultReward;
    [SerializeField] private GameObject rewardRow;
    [SerializeField] private GameObject starRow;
    [SerializeField] private Image[] resultStars;
    [SerializeField] private Sprite starFull;
    [SerializeField] private Sprite starEmpty;
    [SerializeField] private Button primaryButton;
    [SerializeField] private TextMeshProUGUI primaryLabel;
    [SerializeField] private Button secondaryButton;
    [SerializeField] private TextMeshProUGUI secondaryLabel;
    [Tooltip("Kaybedince ALTIN PLAK ile +5 hamle (25, 40, sonra 60).")]
    [SerializeField] private Button plateButton;
    [SerializeField] private TextMeshProUGUI plateLabel;
    [Tooltip("Sonuc kartinin ortasindaki ROKO (kazaninca mutlu, kaybedince uzgun).")]
    [SerializeField] private ResultMascot resultMascot;
    [Header("Mekan")]
    [SerializeField] private Image locationBackground;
    [SerializeField] private Sprite[] locationSprites;
    [SerializeField] private TextMeshProUGUI locationText;

    private PuzzleLevel level;
    private Match3Board board;
    private PuzzleProgress progress;
    private State state = State.Intro;
    private bool moved;
    private bool isLeaving;
    private PrimaryAction primaryAction;
    private int continuesUsed;
    private int plateContinues;

    private void Start()
    {
        Time.timeScale = 1f;
        if (guide == null) guide = GetComponent<MascotGuide>();
        level = GameSession.CurrentPuzzle;
        board = level.CreateBoard(System.Environment.TickCount);
        progress = new PuzzleProgress(level);
        UpdateGoalColors();
        PlaceBoosters();
        view.Build(board);
        view.InputEnabled = false;
        view.SwapRequested += OnSwap;
        view.ActivateRequested += OnActivate;
        if (boosterBar != null)
        {
            boosterBar.Pressed += OnBooster;
            for (int i = 0; i < boosterLeft.Length; i++) boosterBar.SetCount(i, boosterLeft[i]);
        }
        hud.Setup(level, view.Art);
        ApplyLocation();
        hud.SetMoves(progress.MovesLeft, false);
        if (bannerText != null) bannerText.gameObject.SetActive(false);
        StartCoroutine(Intro());
    }

    // Bolumun mekani: arka plan resmi ve mekan adi (1-25 Muzik Dukkani, 26-50 Mini Konser Salonu).
    private void ApplyLocation()
    {
        int i = PuzzleLocations.Index(level.Number);
        if (locationBackground != null && locationSprites != null && i < locationSprites.Length && locationSprites[i] != null)
        {
            locationBackground.sprite = locationSprites[i];
            var fitter = locationBackground.GetComponent<AspectRatioFitter>();
            if (fitter != null) fitter.aspectRatio = locationSprites[i].rect.width / locationSprites[i].rect.height;
        }
        if (locationText != null) locationText.text = Loc.T(PuzzleLocations.NameKey(level.Number));
    }

    private IEnumerator Intro()
    {
        if (goalIntroText != null)
        {
            goalIntroText.text = level.GoalText;
            var group = goalIntroText.GetComponent<CanvasGroup>();
            goalIntroText.gameObject.SetActive(true);
            goalIntroText.transform.localScale = Vector3.one * 0.6f;
            goalIntroText.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(goalIntroText.gameObject);
            if (group != null)
            {
                group.alpha = 0f;
                group.DOFade(1f, 0.25f).SetLink(goalIntroText.gameObject);
            }
            yield return new WaitForSeconds(1.6f);
            if (group != null) group.DOFade(0f, 0.3f).SetLink(goalIntroText.gameObject);
            yield return new WaitForSeconds(0.3f);
            goalIntroText.gameObject.SetActive(false);
        }
        string introKey = level.Number == 1 && string.IsNullOrEmpty(level.Intro) ? MascotGuide.BasicsKey : level.Intro;
        bool practice = MascotGuide.IsNew(introKey) && guide != null;
        MechanicIntro.Show(introKey, () =>
        {
            state = State.Playing;
            if (practice && StartPractice(introKey)) return;
            view.InputEnabled = true;
        });
    }

    // ------------------------------------------------------------ UYGULAMALI OGRETICI

    [SerializeField] private MascotGuide guide;
    private bool practicing;

    // Yeni ogeyi tahtaya koyar ve oyuncuya bir kez yaptirir (hamle sayilmaz). Kurulamazsa false.
    private bool StartPractice(string key)
    {
        Special special = key == "speaker" ? Special.SpeakerRow : key == "amp" ? Special.Amp : key == "pick" ? Special.Pick
            : key == "superpick" ? Special.SuperPick : key == "firework" ? Special.Firework : key == "smoke" ? Special.Smoke : Special.None;
        if (special != Special.None)
        {
            GridPos? spot = PracticeSpot();
            if (!spot.HasValue) return false;
            board.SetPiece(spot.Value, new Piece(-1, special));
            view.ShowConverted(spot.Value);
            view.GuideTap(spot.Value);
        }
        else
        {
            (GridPos a, GridPos b)? move = null;
            System.Func<GridPos, bool> target = PracticeTarget(key, out bool neighbors);
            if (target != null)
            {
                for (int i = 0; i < 40 && !(move = board.FindMoveTouching(target, neighbors)).HasValue; i++) board.Reroll();
                view.SyncAll();
            }
            if (!move.HasValue) move = board.FindHint();
            if (!move.HasValue) return false;
            view.GuideSwap(move.Value.a, move.Value.b);
        }
        practicing = true;
        guide.ShowTip(MascotGuide.PracticeTip(key));
        view.InputEnabled = true;
        return true;
    }

    // Engel ogreticisinde parlatilacak hamlenin degmesi gereken hucreler (yoksa herhangi bir hamle).
    private System.Func<GridPos, bool> PracticeTarget(string key, out bool neighbors)
    {
        neighbors = true;
        switch (key)
        {
            case "curtain": return p => board.CurtainAt(p) > 0;
            case "box":
            case "crate":
            case "drum": return p => board.BlockAt(p) != null;
            case "ice": neighbors = false; return p => board.IceAt(p) > 0;
            case "chain": neighbors = false; return p => board.ChainAt(p);
            default: return null;
        }
    }

    // Bolum oncesi secilen guclendiriciler (envanterden duser) rastgele duz taslarin yerine konur.
    private void PlaceBoosters()
    {
        foreach (Special special in Boosters.TakeSelected())
        {
            var spots = new List<GridPos>();
            for (int x = 0; x < board.Width; x++)
                for (int y = 0; y < board.Height; y++)
                {
                    var p = new GridPos(x, y);
                    Piece piece = board.Get(p);
                    if (board.IsPlayable(p) && board.CurtainAt(p) == 0 && !board.ChainAt(p) && board.BlockAt(p) == null &&
                        !piece.IsEmpty && !piece.IsSpecial) spots.Add(p);
                }
            if (spots.Count == 0) return;
            board.SetPiece(spots[Random.Range(0, spots.Count)], new Piece(-1, special));
        }
    }

    // Ortaya yakin, perdesiz, duz bir tas.
    private GridPos? PracticeSpot()
    {
        GridPos? best = null;
        float bestD = float.MaxValue;
        var center = new Vector2((board.Width - 1) * 0.5f, (board.Height - 1) * 0.5f);
        for (int x = 0; x < board.Width; x++)
            for (int y = 0; y < board.Height; y++)
            {
                var p = new GridPos(x, y);
                Piece piece = board.Get(p);
                if (!board.IsPlayable(p) || board.CurtainAt(p) > 0 || board.ChainAt(p) || piece.IsEmpty || piece.IsSpecial) continue;
                float d = (new Vector2(x, y) - center).sqrMagnitude;
                if (d < bestD) { bestD = d; best = p; }
            }
        return best;
    }

    private void FinishPractice()
    {
        practicing = false;
        guide.ShowTip("Great! Now it's your turn.");
        AudioManager.Play(Sfx.Go, 1.1f, 0.7f);
        DOVirtual.DelayedCall(1.4f, () => guide.HideTip(null)).SetLink(gameObject);
    }

    // ------------------------------------------------------------ HAMLE

    private void OnSwap(GridPos a, GridPos b)
    {
        if (state != State.Playing || view.IsBusy) return;
        SwapResult result = board.TrySwap(a, b);
        if (!result.Valid)
        {
            view.PlayInvalid(a, b, null);
            return;
        }
        Haptics.Tap();
        BeginMove();
        view.Play(a, b, result, OnStep, AfterMove);
    }

    // Guclendirmeye dokunma: kaydirmadan patlar, bir hamle sayilir.
    private void OnActivate(GridPos p)
    {
        if (state != State.Playing || view.IsBusy) return;
        SwapResult result = board.TryActivate(p);
        if (!result.Valid) return;
        BeginMove();
        view.PlaySteps(result.Steps, OnStep, AfterMove);
    }

    // ------------------------------------------------------------ KARAKTER GUCLENDIRMELERI
    // Her bolumde her birinden 1 hak; hamle harcamaz.

    private readonly int[] boosterLeft = { 1, 1, 1, 1 };

    private static readonly string[] BoosterTips =
    {
        "DJ REMIX! Every note on the board turns into a new one.",
        "Tap any note and the WITCH zaps it away.",
        "Tap a row: the SAX blasts two rows away.",
        "Tap a column: the CORGI barks two columns away."
    };

    private void OnBooster(int i)
    {
        if (state != State.Playing || view.IsBusy || practicing || view.GuideActive) return;
        if (boosterLeft[i] <= 0) { boosterBar.Deny(i); AudioManager.Play(Sfx.Deny, 1f, 0.6f); return; }
        if (boosterBar.Armed == i) { CancelBooster(); return; }
        AudioManager.Play(Sfx.Click, 1.2f, 0.6f);
        if (i == PuzzleBoosterBar.Remix)
        {
            CancelBooster();
            SpendBooster(i);
            view.InputEnabled = false;
            ShowBanner("REMIX!");
            List<GridPos> spots = board.Remix();
            view.PlayRemix(spots, AfterMove);
            return;
        }
        boosterBar.SetArmed(i);
        view.TargetPicker = p => UseBooster(i, p);
        if (guide != null)
        {
            guide.ShowTip(BoosterTips[i]);
            DOVirtual.DelayedCall(2.4f, () => { if (!practicing) guide.HideTip(null); }).SetLink(gameObject);
        }
    }

    private void CancelBooster()
    {
        view.TargetPicker = null;
        if (boosterBar != null) boosterBar.SetArmed(-1);
    }

    private void SpendBooster(int i)
    {
        boosterLeft[i]--;
        boosterBar.SetCount(i, boosterLeft[i]);
        boosterBar.Pop(i);
        Haptics.Tap();
    }

    private void UseBooster(int i, GridPos p)
    {
        boosterBar.SetArmed(-1);
        if (state != State.Playing) return;
        SwapResult result = i == PuzzleBoosterBar.Cell ? board.BoosterCell(p)
            : i == PuzzleBoosterBar.Rows ? board.BoosterRows(p.Y)
            : board.BoosterColumns(p.X);
        if (!result.Valid) { boosterBar.Deny(i); return; }
        SpendBooster(i);
        if (guide != null) guide.HideTip(null);
        view.EndGuide();
        view.InputEnabled = false;
        view.PlayBoosterCameo(i, p, boosterBar.IconOf(i));
        AudioManager.Play(i == PuzzleBoosterBar.Cell ? Sfx.PowerUp : Sfx.Go, 1.1f, 0.8f);
        DOVirtual.DelayedCall(0.3f, () => view.PlaySteps(result.Steps, OnStep, AfterMove)).SetLink(gameObject);
    }

    // Kombo yazisi: zincir uzadikca ve bir hamlede cok tas gidince GOOD! -> GREAT! -> ... -> INCREDIBLE!
    private void ShowCombo(ResolveStep step)
    {
        int level = step.Combo - 1;
        if (step.Cleared.Count >= 10) level++;
        if (step.Cleared.Count >= 20) level++;
        foreach (var c in step.Created)
            if (c.piece.Special == Special.Pick || c.piece.Special == Special.SuperPick) level = Mathf.Max(level, 4);
        if (level < 1 || bannerText == null) return;
        ComboCallout.Show(bannerText, level, new Vector2(Random.Range(-60f, 60f), Random.Range(-20f, 40f)));
        AudioManager.Play(Sfx.Go, 0.9f + 0.08f * Mathf.Min(level, 6), 0.5f);
        if (level >= 4)
        {
            var board = (RectTransform)view.transform;
            board.DOKill(true);
            board.DOShakeAnchorPos(0.35f, 10f + 4f * level, 18).SetLink(board.gameObject);
        }
    }

    // Oyuncu bir guclendirmeyi ilk kez kendisi yapinca ROKO kisa bir ipucu verir (bir kez).
    private void FirstMadeTip(Special s)
    {
        if (guide == null || s == Special.None) return;
        string key = "MadeSeen_" + (s == Special.SpeakerColumn ? Special.SpeakerRow : s);
        if (PlayerPrefs.GetInt(key, 0) == 1) return;
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
        string tip = s == Special.SuperPick ? "You made a SUPER PICK! Tap it to clear two colors."
            : s == Special.Firework ? "You made a FIREWORK! Tap it and it flies to a target."
            : s == Special.Smoke ? "You made a SMOKE BOMB! Tap it to fog a 5x5 area and change every note in it."
            : s == Special.Pick ? "You made a GOLDEN PICK! Tap it to clear a goal color."
            : s == Special.Amp ? "You made an AMP! Tap it to blast the notes around it."
            : "You made a SPEAKER! Tap it to clear a whole line.";
        guide.ShowTip(tip);
        DOVirtual.DelayedCall(2.8f, () => { if (!practicing) guide.HideTip(null); }).SetLink(gameObject);
    }

    // Dokunulan altin pena henuz bitmemis toplama hedeflerinin rengini secsin.
    private void UpdateGoalColors()
    {
        var colors = new List<int>();
        for (int i = 0; i < level.Goals.Count; i++)
            if (level.Goals[i].Type == GoalType.Collect && progress.Remaining(i) > 0) colors.Add(level.Goals[i].Color);
        board.GoalColors = colors.ToArray();
    }

    private void BeginMove()
    {
        view.EndGuide();
        if (!practicing)
        {
            moved = true;
            progress.UseMove();
            hud.SetMoves(progress.MovesLeft, true);
        }
        view.InputEnabled = false;
    }

    private void OnStep(ResolveStep step)
    {
        progress.Apply(step);
        if (state == State.Finale) ShowFinaleNotes(step);
        for (int i = 0; i < progress.GoalCount; i++) hud.SetGoal(i, progress.Remaining(i));
        UpdateGoalColors();
        hud.SetScore(progress.Score);
        if (state == State.Playing && !practicing) foreach (var c in step.Created) FirstMadeTip(c.piece.Special);
        if (state == State.Playing) ShowCombo(step);
    }

    private void AfterMove()
    {
        if (state != State.Playing) return;
        if (practicing) FinishPractice();
        if (progress.IsWon)
        {
            StartCoroutine(Finale());
            return;
        }
        if (progress.IsLost)
        {
            OfferContinue();
            return;
        }
        if (!board.HasPossibleMove())
        {
            ShowBanner("SHUFFLE!");
            var moves = board.Shuffle();
            view.PlayShuffle(moves, () => view.InputEnabled = state == State.Playing);
            return;
        }
        view.InputEnabled = true;
    }

    // ------------------------------------------------------------ BITIS

    // Kalan her hamle rastgele bir tasi hoparlore cevirir; sonra tahtadaki butun guclendirmeler patlar.
    private IEnumerator Finale()
    {
        state = State.Finale;
        skipFinale = false;
        view.InputEnabled = false;
        CreateFinaleCounter();
        ShowBanner("FINAL CHORD!");
        AudioManager.Play(Sfx.Go, 1f, 0.9f);
        yield return new WaitForSeconds(0.9f);

        var candidates = new List<GridPos>();
        for (int x = 0; x < board.Width; x++)
            for (int y = 0; y < board.Height; y++)
            {
                var p = new GridPos(x, y);
                Piece piece = board.Get(p);
                if (!piece.IsEmpty && !piece.IsSpecial && board.CurtainAt(p) == 0) candidates.Add(p);
            }
        int bonus = Mathf.Min(progress.FinaleBonusMoves, candidates.Count);
        for (int i = 0; i < bonus; i++)
        {
            int k = Random.Range(0, candidates.Count);
            GridPos p = candidates[k];
            candidates.RemoveAt(k);
            Piece piece = board.Get(p);
            board.SetPiece(p, new Piece(-1, i % 2 == 0 ? Special.SpeakerRow : Special.SpeakerColumn));
            view.ShowConverted(p);
            progress.UseMove();
            hud.SetMoves(progress.MovesLeft, true);
            if (skipFinale) continue;
            // Yumusak, muzikal: pentatonik perdeler, sakin aralik.
            AudioManager.Play(Sfx.Spark, FinalePitch[i % FinalePitch.Length], 0.4f);
            yield return new WaitForSeconds(0.22f);
        }

        for (int guard = 0; guard < 80; guard++)
        {
            GridPos? next = FindSpecial();
            if (!next.HasValue) break;
            SwapResult r = board.Detonate(next.Value);
            if (!r.Valid) break;
            if (skipFinale)
            {
                // Atlandi: patlamalar animasyonsuz hesaplanir, notalar yine sayilir.
                foreach (ResolveStep step in r.Steps) OnStep(step);
                continue;
            }
            bool done = false;
            view.PlaySteps(r.Steps, OnStep, () => done = true);
            while (!done) yield return null;
        }
        if (skipFinale)
        {
            Time.timeScale = 1f;
            view.SyncAll();
        }
        Win();
    }

    // ------------------------------------------------------------ BITIS NOTALARI + HIZLI GECIS

    private TextMeshProUGUI finaleCounter;
    private const float FinaleFastSpeed = 2f;
    private static readonly float[] FinalePitch = { 1f, 1.122f, 1.26f, 1.498f, 1.682f, 2f, 1.682f, 1.498f, 1.26f, 1.122f };

    private void CreateFinaleCounter()
    {
        if (bannerText == null) return;
        finaleCounter = Instantiate(bannerText, bannerText.transform.parent);
        finaleCounter.name = "FinaleNotesText";
        finaleCounter.DOKill();
        finaleCounter.alpha = 1f;
        finaleCounter.fontSize = bannerText.fontSize * 0.55f;
        finaleCounter.rectTransform.anchoredPosition = bannerText.rectTransform.anchoredPosition + new Vector2(0f, -150f);
        finaleCounter.transform.localScale = Vector3.one;
        finaleCounter.gameObject.SetActive(true);
        UpdateFinaleCounter();
    }

    private void UpdateFinaleCounter()
    {
        if (finaleCounter == null) return;
        string hint = skipFinale ? "" : "\n<size=60%>" + Loc.T("TAP TO SKIP") + "</size>";
        finaleCounter.text = Loc.F("NOTES {0}", "+" + progress.FinaleNotes) + hint;
    }

    private void ShowFinaleNotes(ResolveStep step)
    {
        progress.AddFinaleClears(step);
        UpdateFinaleCounter();
        if (finaleCounter == null) return;
        var t = finaleCounter.transform;
        t.DOKill(true);
        t.DOPunchScale(Vector3.one * 0.15f, 0.2f, 6, 0.6f).SetLink(finaleCounter.gameObject);
    }

    // Bitis gosterisinde ekrana dokununca: perde iner, kalan patlamalar aninda hesaplanir, sonuc ekrani gelir.
    private bool skipFinale;
    private Image skipCurtain;

    private void Update()
    {
        if (state != State.Finale || skipFinale || Time.timeScale <= 0f) return;
        var pointer = UnityEngine.InputSystem.Pointer.current;
        if (pointer != null && pointer.press.wasPressedThisFrame) SkipFinale();
    }

    private void SkipFinale()
    {
        skipFinale = true;
        // Su an oynayan zincir hizla biter; sonrakiler hic oynatilmaz.
        Time.timeScale = FinaleFastSpeed * 6f;
        UpdateFinaleCounter();
        AudioManager.Play(Sfx.Go, 1.2f, 0.6f);
        if (bannerText == null) return;
        if (skipCurtain == null)
        {
            var go = new GameObject("FinaleSkipCurtain", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(bannerText.transform.parent, false);
            rect.SetSiblingIndex(bannerText.transform.GetSiblingIndex());
            rect.anchorMin = new Vector2(-1f, -1f);
            rect.anchorMax = new Vector2(2f, 2f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            skipCurtain = go.GetComponent<Image>();
            skipCurtain.raycastTarget = false;
        }
        skipCurtain.color = new Color(0.16f, 0.08f, 0.05f, 0f);
        skipCurtain.gameObject.SetActive(true);
        skipCurtain.DOKill();
        skipCurtain.DOFade(0.55f, 0.25f).SetUpdate(true).SetLink(skipCurtain.gameObject);
    }

    // Sonuc paneli acilirken perde yavasca kalkar (panel kendi karartmasini getirir).
    private void LiftSkipCurtain()
    {
        if (skipCurtain == null || !skipCurtain.gameObject.activeSelf) return;
        skipCurtain.DOKill();
        skipCurtain.DOFade(0f, 0.4f).SetUpdate(true).SetLink(skipCurtain.gameObject)
            .OnComplete(() => skipCurtain.gameObject.SetActive(false));
    }

    private GridPos? FindSpecial()
    {
        for (int y = board.Height - 1; y >= 0; y--)
            for (int x = 0; x < board.Width; x++)
            {
                var p = new GridPos(x, y);
                if (board.Get(p).IsSpecial && board.CurtainAt(p) == 0) return p;
            }
        return null;
    }

    private void Win()
    {
        state = State.Over;
        Time.timeScale = 1f;
        if (finaleCounter != null) finaleCounter.gameObject.SetActive(false);
        LiftSkipCurtain();
        int stars = progress.Stars;
        bool firstClear = PlayerData.CompleteLevel(level.Number, stars);
        int reward = firstClear ? level.Reward : PuzzleLevel.ReplayReward;
        int finaleNotes = progress.FinaleNotes;
        PlayerData.AddNotes(reward + finaleNotes);
        int sp = Fame.AddResult(true, stars);
        Ads.LevelCompleted();

        resultTitle.text = Loc.F("LEVEL {0} CLEAR!", level.Number);
        resultInfo.text = Loc.F("LEVEL {0}", level.Number) + "  \u2022  " + Loc.T(level.Title) + "  \u2022  " + Loc.F("+{0} SP", sp);
        resultScore.text = progress.Score.ToString();
        if (plateButton != null) plateButton.gameObject.SetActive(false);
        resultReward.text = "+" + (reward + finaleNotes) + "     " + Loc.F("TOTAL {0}", PlayerData.Notes);
        rewardRow.SetActive(true);
        starRow.SetActive(true);
        for (int i = 0; i < resultStars.Length; i++)
        {
            Image star = resultStars[i];
            star.sprite = i < stars ? starFull : starEmpty;
            star.transform.localScale = i < stars ? Vector3.zero : Vector3.one;
            if (i < stars)
                star.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetDelay(0.35f + i * 0.18f).SetUpdate(true).SetLink(star.gameObject);
        }

        bool hasNext = level.Number < PuzzleCatalog.Count;
        primaryAction = PrimaryAction.Next;
        primaryLabel.text = Loc.T("NEXT");
        primaryButton.gameObject.SetActive(hasNext && Lives.CanPlay);
        secondaryLabel.text = Loc.T("REPLAY");
        secondaryButton.gameObject.SetActive(Lives.CanPlay);
        AudioManager.Play(Sfx.Buy, 1f, 1f);
        DOVirtual.DelayedCall(0.8f, () => OpenResult(true)).SetLink(gameObject);
    }

    private void OpenResult(bool happy)
    {
        resultPanel.Open();
        if (resultMascot != null) resultMascot.Show(happy);
    }

    private void Lose()
    {
        state = State.Over;
        view.InputEnabled = false;
        Lives.Lose();
        int sp = Fame.AddResult(false, 0);
        AudioManager.Play(Sfx.GameOver, 1f, 1f);
        if (plateButton != null) plateButton.gameObject.SetActive(false);

        resultTitle.text = Loc.T("OUT OF MOVES");
        resultInfo.text = Loc.F("LEVEL {0}", level.Number) + "  \u2022  " +
            (Lives.IsUnlimited ? Loc.T("UNLIMITED LIVES") : Loc.F("LIVES LEFT {0}", Lives.Count)) + "  \u2022  " + Loc.F("+{0} SP", sp);
        resultScore.text = progress.Score.ToString();
        rewardRow.SetActive(false);
        starRow.SetActive(false);
        primaryAction = PrimaryAction.Retry;
        primaryLabel.text = Loc.T("RETRY");
        primaryButton.gameObject.SetActive(Lives.CanPlay);
        secondaryButton.gameObject.SetActive(false);
        ShowBanner("OUT OF MOVES");
        DOVirtual.DelayedCall(0.9f, () => OpenResult(false)).SetLink(gameObject);
    }

    // Hamle bitti: reklam izleyip +5 hamle (denemede en fazla 2 kez), ALTIN PLAK ile +5 hamle (25, 40, 60...)
    // ya da pes et (can gider).
    private void OfferContinue()
    {
        state = State.Offer;
        view.InputEnabled = false;
        AudioManager.Play(Sfx.Deny, 1f, 1f);

        bool adLeft = AdRules.CanContinue(continuesUsed);
        resultTitle.text = Loc.T("OUT OF MOVES");
        resultInfo.text = Loc.F("KEEP PLAYING WITH +{0} MOVES", AdRules.ContinueMoves);
        resultScore.text = progress.Score.ToString();
        rewardRow.SetActive(false);
        starRow.SetActive(false);
        primaryAction = PrimaryAction.Continue;
        primaryLabel.text = Loc.T("AD") + "  " + Loc.F("+{0} MOVES", AdRules.ContinueMoves);
        primaryButton.gameObject.SetActive(adLeft);
        if (plateButton != null)
        {
            plateButton.gameObject.SetActive(true);
            if (plateLabel != null)
                plateLabel.text = Loc.F("+{0} MOVES", AdRules.ContinueMoves) + "   " + GoldRules.ContinuePrice(plateContinues);
        }
        secondaryLabel.text = Loc.T("GIVE UP");
        secondaryButton.gameObject.SetActive(true);
        ShowBanner("OUT OF MOVES");
        DOVirtual.DelayedCall(0.9f, () => OpenResult(false)).SetLink(gameObject);
    }

    private void ContinueWithAd()
    {
        if (state != State.Offer || Ads.Showing) return;
        Ads.ShowRewarded(watched =>
        {
            if (this == null || state != State.Offer) return;
            if (!watched) { ShowBanner("AD NOT READY"); return; }
            continuesUsed++;
            progress.AddMoves(AdRules.ContinueMoves);
            hud.SetMoves(progress.MovesLeft, true);
            resultPanel.Close(() =>
            {
                state = State.Playing;
                view.InputEnabled = true;
                ShowBanner(Loc.F("+{0} MOVES", AdRules.ContinueMoves));
            });
        });
    }

    // Plak butonu: fiyat oyun basina artar; yetmezse buton sallanir.
    public void ContinueWithPlates()
    {
        if (state != State.Offer) return;
        int price = GoldRules.ContinuePrice(plateContinues);
        if (!GoldWallet.TrySpend(price))
        {
            AudioManager.Play(Sfx.Deny);
            // Uyari sonuc panelinin ustunde, bilgi satirinda: kac plak oldugu da yazar.
            resultInfo.text = Loc.F("NOT ENOUGH GOLD RECORDS ({0})", GoldWallet.Plates);
            resultInfo.DOKill(true);
            Color baseColor = resultInfo.color;
            resultInfo.color = new Color(1f, 0.43f, 0.37f);
            resultInfo.DOColor(baseColor, 1.2f).SetUpdate(true).SetLink(resultInfo.gameObject);
            if (plateButton != null)
            {
                var rt = (RectTransform)plateButton.transform;
                rt.DOKill(true);
                rt.DOShakeAnchorPos(0.3f, new Vector2(16f, 0f), 18).SetUpdate(true).SetLink(rt.gameObject);
            }
            return;
        }
        plateContinues++;
        AudioManager.Play(Sfx.Buy);
        progress.AddMoves(AdRules.ContinueMoves);
        hud.SetMoves(progress.MovesLeft, true);
        resultPanel.Close(() =>
        {
            state = State.Playing;
            view.InputEnabled = true;
            ShowBanner(Loc.F("+{0} MOVES", AdRules.ContinueMoves));
        });
    }

    private void ShowBanner(string key)
    {
        if (bannerText == null) return;
        bannerText.text = Loc.T(key);
        bannerText.gameObject.SetActive(true);
        var t = bannerText.transform;
        t.DOKill();
        bannerText.DOKill();
        bannerText.alpha = 1f;
        t.localScale = Vector3.one * 0.5f;
        DOTween.Sequence()
            .Append(t.DOScale(1f, 0.3f).SetEase(Ease.OutBack))
            .AppendInterval(0.7f)
            .Append(bannerText.DOFade(0f, 0.3f))
            .SetLink(bannerText.gameObject)
            .OnComplete(() => bannerText.gameObject.SetActive(false));
    }

#if UNITY_EDITOR
    // Test araclari (Tools/LEAPLINE/Puzzle): sonuc panellerini hizlica gormek icin.
    public void DebugWin()
    {
        if (state != State.Playing || view.IsBusy) return;
        StartCoroutine(Finale());
    }

    // Video turu (VideoTour): tahta bosken ipucu hamlesini oyuncu yapmis gibi oynar.
    public bool TourIdle => state == State.Playing && !view.IsBusy;

    public void TourMove()
    {
        if (!TourIdle) return;
        (GridPos a, GridPos b)? move = board.FindHint();
        if (move.HasValue) OnSwap(move.Value.a, move.Value.b);
    }

    public void DebugLastMove()
    {
        if (state != State.Playing) return;
        while (progress.MovesLeft > 1) progress.UseMove();
        hud.SetMoves(progress.MovesLeft, true);
    }
#endif

    // ------------------------------------------------------------ BUTONLAR

    public void Pause()
    {
        if (state != State.Playing && state != State.Intro) return;
        if (pausePanel.IsOpen) return;
        Time.timeScale = 0f;
        pausePanel.Open();
    }

    public void Resume()
    {
        if (!pausePanel.IsOpen) return;
        if (settingsPanel != null && settingsPanel.IsOpen) settingsPanel.HideInstant();
        pausePanel.Close(() => Time.timeScale = 1f);
    }

    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.Open();
    }

    public void PrimaryButton()
    {
        if (primaryAction == PrimaryAction.Continue) ContinueWithAd();
        else if (primaryAction == PrimaryAction.Next) Next();
        else Retry();
    }

    // Ikinci buton: devam teklifinde "PES ET" (bolum kaybedilir), sonucta "TEKRAR OYNA".
    public void SecondaryButton()
    {
        if (state == State.Offer) { resultPanel.Close(Lose); return; }
        Retry();
    }

    public void Retry()
    {
        if (!Lives.CanPlay) { GoToMainMenu(); return; }
        LeaveTo(SceneManager.GetActiveScene().name);
    }

    public void Next()
    {
        // Ilk acilis turu: 2. bolumden sonra ana menuye don, ROKO oyunun tamamini orada anlatir.
        if (level.Number >= 2 && MainMenuController.TourPending)
        {
            LeaveTo("MainMenu");
            return;
        }
        GameSession.StartLevel(level.Number + 1);
        LeaveTo(SceneManager.GetActiveScene().name);
    }

    // Bolum ortasinda (en az bir hamle yapildiysa) cikmak bir can goturur.
    public void GoToMainMenu()
    {
        if (state != State.Over && !isLeaving && progress.LeavingCostsLife(moved)) Lives.Lose();
        // Devam teklifindeyken cikmak da bir kayiptir: Sohret Yolu kayip SP'si verilir.
        if (state == State.Offer && !isLeaving) Fame.AddResult(false, 0);
        LeaveTo("MainMenu");
    }

    private void LeaveTo(string sceneName)
    {
        if (isLeaving) return;
        isLeaving = true;
        // Her 10 bitirilen bolumde bir zorunlu reklam, sahne degismeden once.
        DOVirtual.DelayedCall(ClickDelay, () => Ads.ShowInterstitialIfDue(() =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }), true);
    }
}
