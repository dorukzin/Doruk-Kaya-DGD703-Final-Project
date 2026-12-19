using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// LEAPLINE oyun dongusu. Seritler bir gitarin telleri, arka plan gitarin sapi.
// Giris: top tek bir telin ustunde durur, sap akmaya baslar, 3-2-1 sayilir ve GO'da tel uce ayrilir.
// Pist yukaridan asagi akar ve hiz hic durmadan artar. Belli saniyelerde bir tel daha eklenir (en fazla 6).
// Kivilcim = puan (kombo carpaniyla) + magazada harcanan para. Kopuk tel = 1 can; canlar biterse oyun biter.
// Ara sira guclendirme gelir: Kalkan (bir carpmayi affeder) ve Miknatis (yan seritlerdeki kivilcimlari ceker).
// ADVENTURE: sonsuz kosu, rekor online liderlik tablosuna gider.
// REGULAR: bolumun hedefi (LevelCatalog) tamamlaninca bolum biter; kurallar bolume gore degisir.
public class GameManager : MonoBehaviour
{
    private enum State { Intro, Playing, Paused, Over }
    // Spark = nota (ADVENTURE'da da nota gorunur), Gold = altin nota, Sour = bozuk nota, Finish = sarkinin son akoru.
    private enum Kind { Spark, Gold, Sour, Barrier, Shield, Magnet, Finish }

    private class TrackItem
    {
        public RectTransform Rect;
        public RectTransform Warning;
        public int Lane;
        public Kind Kind;
        // Nota: kacirildi. Kopuk tel: carpildi (bir daha vurmaz).
        public bool Missed;
    }

    // REGULAR: pistteki bir nota kagidi satiri (otopilot ve sarki ilerlemesi icin).
    private class RowMark
    {
        public int Index;
        public float Y;
    }

    [Header("Sahne baglantilari")]
    [SerializeField] private PlayerOrb player;
    [SerializeField] private LaneField lanes;
    [SerializeField] private GuitarNeck neck;
    [Tooltip("Sap, teller ve pist bunun icinde: carpinca hepsi birlikte sarsilir.")]
    [SerializeField] private RectTransform world;
    [SerializeField] private RectTransform track;
    [SerializeField] private RectTransform fxLayer;
    [SerializeField] private RectTransform sparkTemplate;
    [SerializeField] private RectTransform barrierTemplate;
    [SerializeField] private RectTransform warningTemplate;
    [SerializeField] private RectTransform shieldTemplate;
    [SerializeField] private RectTransform magnetTemplate;
    [SerializeField] private RectTransform goldTemplate;
    [SerializeField] private RectTransform sourTemplate;
    [Tooltip("Sarkinin sonu: pistin enine altin cizgi (FINAL CHORD).")]
    [SerializeField] private RectTransform finishTemplate;
    [Tooltip("CHASE: alttan yukselen golge.")]
    [SerializeField] private RectTransform chaserShadow;
    [Tooltip("BOSS: pistin tepesindeki dev pena.")]
    [SerializeField] private RectTransform bossRoot;
    [Tooltip("50. bolum: sinematik + piyano ici. Kopuk tel yerine tokmak gelir.")]
    [SerializeField] private PianoFinale pianoFinale;
    [SerializeField] private RectTransform hammerTemplate;
    [SerializeField] private GameHud hud;
    [SerializeField] private Sprite burstSprite;

    [Tooltip("Karanlik sahne bolumlerinde pistin ust kismini kapatan golge.")]
    [SerializeField] private GameObject darkShade;

    [Header("Sayim ve bildirimler")]
    [SerializeField] private TextMeshProUGUI countdownText;
    [SerializeField] private CanvasGroup hintGroup;
    [SerializeField] private TextMeshProUGUI hintGoalText;
    [SerializeField] private TextMeshProUGUI bannerText;

    [Header("Paneller")]
    [SerializeField] private PanelAnimator pausePanel;
    [SerializeField] private PanelAnimator settingsPanel;
    [SerializeField] private PanelAnimator resultPanel;
    [SerializeField] private TextMeshProUGUI resultTitle;
    [SerializeField] private TextMeshProUGUI resultScore;
    [SerializeField] private TextMeshProUGUI resultNewBest;
    [SerializeField] private TextMeshProUGUI resultStats;
    [SerializeField] private TextMeshProUGUI resultSparks;
    [Tooltip("ADVENTURE: dunya sirasi. REGULAR: bolumun hedefi.")]
    [SerializeField] private TextMeshProUGUI resultInfo;
    [SerializeField] private GameObject resultStarRow;
    [SerializeField] private Image[] resultStars;
    [SerializeField] private Sprite starFull;
    [SerializeField] private Sprite starEmpty;
    [SerializeField] private GameObject nextButton;
    [SerializeField] private TextMeshProUGUI restartLabel;
    [Tooltip("Sonuc kartinin ortasindaki ROKO (mutlu / uzgun).")]
    [SerializeField] private ResultMascot resultMascot;

    [Header("Kurallar")]
    [SerializeField] private int startLives = 3;
    [SerializeField] private float startSpeed = 760f;
    [Tooltip("Saniyede eklenen hiz (px/s). Ust sinir yok: oyun hep hizlanir.")]
    [SerializeField] private float acceleration = 11f;
    [SerializeField] private float rowGap = 560f;
    [Tooltip("Engeller ekranin bu kadar ustunde dogar; bu surede seridin tepesinde '!' uyarisi yanip soner.")]
    [SerializeField] private float spawnAbove = 480f;
    [SerializeField] private float sparkChance = 0.8f;
    [SerializeField] private float powerUpChance = 0.08f;
    [SerializeField] private float powerUpAfter = 6f;
    [SerializeField] private float magnetDuration = 7f;
    [SerializeField] private float magnetRange = 420f;
    [SerializeField] private float speedUpEvery = 15f;
    [SerializeField] private int sparksPerMultiplier = 5;
    [SerializeField] private int maxMultiplier = 5;
    [SerializeField] private float barrierHitRange = 55f;
    [SerializeField] private float pickupHitRange = 75f;
    [Tooltip("Kopuk telin (kivrik uclarin) genisligi, iki serit arasi mesafeye oranla.")]
    [SerializeField] private float barrierWidth = 0.84f;
    [Tooltip("Bu saniyelerde bir serit eklenir: 3 -> 4 -> 5 -> 6.")]
    [SerializeField] private float[] laneTimes = { 45f, 120f, 210f };
    [Tooltip("Serit eklenmeden once bu kadar saniye kopuk tel gelmez (nefes payi).")]
    [SerializeField] private float laneBreather = 2.5f;

    [Header("REGULAR bolum turleri")]
    [SerializeField] private float chaseStart = 0.2f;
    [Tooltip("Golge saniyede bu kadar yaklasir (1 = yakaladi).")]
    [SerializeField] private float chaseCreep = 0.055f;
    [SerializeField] private float chasePerNote = 0.04f;
    [SerializeField] private float chasePerMiss = 0.05f;
    [SerializeField] private float chasePerHit = 0.2f;

    [Header("Renkler")]
    [Tooltip("Notalar telin sirasina gore boyanir.")]
    [SerializeField] private Color[] noteColors =
    {
        // Sade, sicak tonlar: krem, adacayi, bal, kiremit, gul kurusu, karamel.
        new Color(0.95f, 0.88f, 0.72f), new Color(0.70f, 0.80f, 0.58f), new Color(0.96f, 0.78f, 0.38f),
        new Color(0.88f, 0.52f, 0.36f), new Color(0.86f, 0.56f, 0.56f), new Color(0.80f, 0.62f, 0.44f)
    };
    [SerializeField] private Color sparkColor = new Color(0.95f, 0.77f, 0.35f);
    [SerializeField] private Color hitColor = new Color(0.85f, 0.40f, 0.30f);
    [SerializeField] private Color mintColor = new Color(0.91f, 0.79f, 0.56f);
    [SerializeField] private Color magnetColor = new Color(0.86f, 0.40f, 0.32f);

    private const float ClickDelay = 0.2f;
    // ADVENTURE orta hizda baslar; ustune kombo hiz ekler (arka arkaya nota aldikca hizlanir).
    private const float AdventureSpeed = 0.82f;
    private const float ComboSpeedPerNote = 16f;
    private const float ComboSpeedMax = 760f;
    // Duz zemin (rengi secili gitara gore, AdventureTheme), koyu teller ve siyah notalar: goz yormaz.
    private static readonly Color AdventureInk = new Color(0.18f, 0.14f, 0.12f);
    private const int StreakStep = 10;
    private const float AdventureAccel = 0.25f;
    private float comboBoost;
    private Image leftGlow;
    private Image rightGlow;
    // Ilk saniyelerde notalar oyuncunun teline (sonra bir yanina) gelir: alismak icin.
    private const float AdventureWarmup = 6f;
    private float adventureAccel;
    private int lastNoteLane = -1;
    private const float WarningInset = 34f;
    // Kivilcim sesi kombo arttikca La minor pentatonikte yukselir (A C D E G A), sonra tepede doner.
    private static readonly int[] SparkScale = { 0, 3, 5, 7, 10, 12 };

    private readonly List<TrackItem> items = new List<TrackItem>();
    private readonly List<int> lastFree = new List<int>();
    private State state;
    private int score;
    private int sparks;
    // ADVENTURE: gidilen yol (puan buradan gelir) ve bugun daha kazanilabilecek nota.
    private float distance;
    private int noteBudget;
    private bool budgetWarned;
    private int combo;
    private int lives;
    private float elapsed;
    private float speed;
    private float timeFactor = 1f;
    private float distanceToNextRow;
    private float magnetLeft;
    private float lastLaneChangeAt = -99f;
    private int nextLaneStep;
    private bool isLeaving;

    // REGULAR bolumu (ADVENTURE'da null) ve bolume gore ayarlanan kurallar.
    private LevelData level;
    private float baseSpeed;
    private float density = 1f;
    private float powerUpScale = 1f;
    private float nextFlipAt;    // FLIPPING bolumleri: kontrollerin bir sonraki donus ani
    private bool flipWarned;
    private int maxLives;
    private int powerUpsTaken;
    private bool celebrating;

    // REGULAR sarki durumu
    private readonly List<RowMark> marks = new List<RowMark>();
    private int chartRow;
    private int rowsPassed;
    private bool finishSpawned;
    private int movesLeft;
    private float chase;
    private bool chaseWarned;
    private int bossHp;
    private Tween bossBob;

    public static int BestScore => PlayerData.BestScore;

    private void Start()
    {
        Time.timeScale = 1f;
        ApplyMode();
        speed = 0f;
        distanceToNextRow = 300f;

        foreach (RectTransform template in new[] { sparkTemplate, barrierTemplate, warningTemplate, shieldTemplate, magnetTemplate, goldTemplate, sourTemplate, finishTemplate, hammerTemplate })
            if (template != null) template.gameObject.SetActive(false);
        if (pausePanel != null) pausePanel.HideInstant();
        if (settingsPanel != null) settingsPanel.HideInstant();
        if (resultPanel != null) resultPanel.HideInstant();
        if (bannerText != null) bannerText.alpha = 0f;
        if (countdownText != null) countdownText.alpha = 0f;
        if (hintGroup != null) hintGroup.alpha = 0f;

        if (level == null)
        {
            noteBudget = AdventureRules.Grant(int.MaxValue, PlayerData.AdventureNotesToday);
            hud.HideTimer();
        }
        hud.SetScore(0, false);
        hud.SetSparks(0, false);
        hud.SetHeartCount(maxLives);
        hud.ShowGoal(level != null);
        UpdateClock();
        UpdateGoalHud();
        hud.FadeIn(0.4f);

        lanes.Build(1);
        // ADVENTURE: hizli, aksiyonlu rock muzigi.
        AudioManager.SetAdventureMusic(level == null && !Piano);
        if (Piano) pianoFinale.DressStage(neck, lanes);
        if (level == null) DressAdventure();
        player.SetLane(0);
        StartIntro();
    }

    // REGULAR bolumunun kurallarini uygular (ADVENTURE'da varsayilanlar kalir).
    private void ApplyMode()
    {
        level = GameSession.CurrentLevel;
        // ADVENTURE biraz daha hizli baslar ve daha cabuk hizlanir.
        baseSpeed = startSpeed * AdventureSpeed;
        adventureAccel = acceleration * AdventureAccel;
        maxLives = startLives;
        if (level != null)
        {
            baseSpeed = startSpeed * level.Speed;
            maxLives = level.Lives;
            // Sarkida tel eklenmez, rastgele guclendirme gelmez: her sey nota kagidindan.
            nextLaneStep = laneTimes.Length;
            powerUpScale = 0f;
            player.Reversed = level.Reverse;
            nextFlipAt = level.FlipEvery;
            chase = chaseStart;
            bossHp = level.BossHp;
            if (level.Type == LevelType.Puzzle)
            {
                movesLeft = level.MoveBudget;
                player.BeforeMove = SpendMove;
            }
        }
        lives = maxLives;
        if (darkShade != null) darkShade.SetActive(level != null && level.Dark);
        if (chaserShadow != null)
        {
            chaserShadow.gameObject.SetActive(level != null && level.Type == LevelType.Chase);
            chaserShadow.sizeDelta = new Vector2(chaserShadow.sizeDelta.x, 0f);
        }
        if (bossRoot != null)
        {
            bossRoot.gameObject.SetActive(level != null && level.IsBoss);
            bossRoot.localScale = Vector3.zero;
        }
    }

    private void Update()
    {
        Tick();
        hud.SetShield(player.HasShield);
        // Pause ve Game Over'da da: kopuk tellerin boslugu teller uzerinde gorunmeye devam etsin.
        PushGaps();
    }

    private void Tick()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) OnEscape();
#if UNITY_EDITOR
        // Sadece editorde test araci: F8 otopilotu acar/kapatir (bolumleri hizlica uctan uca denemek icin).
        if (keyboard != null && keyboard.f8Key.wasPressedThisFrame)
        {
            AutoPilot = !autoPilot;
        }
        if (autoPilot && state == State.Playing) DriveAutoPilot();
#endif
        TickDemo();

        if (state == State.Paused || (state == State.Over && !celebrating)) return;

        float dt = Time.deltaTime * timeFactor;
        // Juice: gitar sapi pist hiziyla akar; perdeler gecip gittikce hiz hissedilir.
        if (neck != null) neck.Scroll(speed * dt);
        if (state != State.Playing) return;

        elapsed += dt;
        UpdateClock();

        if (level != null)
        {
            // REGULAR: hiz sabit, pist nota kagidindan gelir.
            speed = baseSpeed;
            TickSong(dt);
            return;
        }

        // Kombo hizi yumusak artar, seri bozulunca daha cabuk ama yine yumusak duser.
        float comboTarget = Mathf.Min(combo * ComboSpeedPerNote, ComboSpeedMax);
        // ADVENTURE hic yavaslamaz: seri bozulsa da kazanilan hiz kalir, oyun hep hizlanarak gider.
        if (comboTarget > comboBoost) comboBoost = Mathf.MoveTowards(comboBoost, comboTarget, 160f * dt);
        speed = Mathf.Max(speed, baseSpeed + adventureAccel * elapsed + comboBoost);
        // Puan = gidilen yol: hizlandikca (seri yaptikca) daha cabuk artar.
        distance += speed * dt;
        int points = AdventureRules.DistancePoints(distance);
        if (points != score)
        {
            score = points;
            hud.SetScore(score, false);
        }
        if (nextLaneStep < laneTimes.Length && elapsed >= laneTimes[nextLaneStep])
        {
            nextLaneStep++;
            AddLane();
        }

        TickMagnet(dt);

        // Hiz artinca satirlar biraz aralanir, yine de tepki suresi hep kisalir.
        distanceToNextRow -= speed * dt;
        if (distanceToNextRow <= 0f)
        {
            SpawnRow();
            distanceToNextRow += rowGap * Mathf.Sqrt(speed / startSpeed);
        }

        MoveItems(dt);
    }

    private void TickMagnet(float dt)
    {
        if (magnetLeft <= 0f) return;
        magnetLeft -= dt;
        hud.SetMagnet(Mathf.Max(0f, magnetLeft / magnetDuration), Mathf.Max(0f, magnetLeft));
        if (magnetLeft <= 0f) player.SetMagnet(false);
    }

    // ------------------------------------------------------------ SARKI (REGULAR)

    private void TickSong(float dt)
    {
        if (level.FlipEvery > 0f) UpdateFlip();
        TickMagnet(dt);

        if (level.Type == LevelType.Chase)
        {
            AddChase(chaseCreep * dt);
            if (state != State.Playing) return;
        }

        distanceToNextRow -= speed * dt;
        if (distanceToNextRow <= 0f)
        {
            SpawnChartRow();
            distanceToNextRow += level.Gap;
        }

        MoveItems(dt);
        if (state == State.Playing) UpdateGoalHud();
    }

    // Nota kagidinin siradaki satiri pistin tepesinde dogar. Sarki bitince son akor (bitis cizgisi) gelir;
    // BOSS sarkisi ise basa doner.
    private void SpawnChartRow()
    {
        string[] rows = level.Rows;
        if (chartRow >= rows.Length)
        {
            if (!level.IsBoss)
            {
                if (!finishSpawned) SpawnFinish();
                return;
            }
            chartRow = LevelData.LoopStart;
        }

        int index = chartRow++;
        string row = rows[index];
        for (int lane = 0; lane < row.Length && lane < lanes.Count; lane++)
        {
            Kind? kind = row[lane] switch
            {
                'o' => Kind.Spark,
                '*' => Kind.Gold,
                'x' => Kind.Sour,
                '#' => Kind.Barrier,
                'S' => Kind.Shield,
                'M' => Kind.Magnet,
                _ => null
            };
            if (kind.HasValue) Spawn(kind.Value, lane);
        }
        marks.Add(new RowMark { Index = index, Y = track.rect.height + spawnAbove });
    }

    private void SpawnFinish()
    {
        finishSpawned = true;
        if (finishTemplate == null) return;
        RectTransform rect = Instantiate(finishTemplate, track);
        rect.gameObject.SetActive(true);
        rect.anchoredPosition = new Vector2(0f, track.rect.height + spawnAbove);
        items.Add(new TrackItem { Rect = rect, Lane = -1, Kind = Kind.Finish });
    }

    // Satirlar topun altindan gectikce sarki ilerler.
    private void MoveMarks(float dt)
    {
        foreach (RowMark mark in marks) mark.Y -= speed * dt;
        while (marks.Count > 0 && marks[0].Y < player.Y - pickupHitRange)
        {
            rowsPassed = Mathf.Max(rowsPassed, marks[0].Index + 1);
            marks.RemoveAt(0);
        }
    }

    private float SongProgress => level == null || level.Rows.Length == 0
        ? 0f
        : Mathf.Clamp01((float)rowsPassed / level.Rows.Length);

    // PUZZLE: her serit degisimi bir hamle harcar.
    private bool SpendMove()
    {
        if (state != State.Playing) return true;
        if (movesLeft <= 0)
        {
            AudioManager.Play(Sfx.Deny);
            ShowBanner("NO MOVES LEFT!", hitColor);
            return false;
        }
        movesLeft--;
        UpdateGoalHud();
        if (movesLeft == 0) ShowBanner("LAST MOVE USED!", sparkColor);
        return true;
    }

    // CHASE: golge yaklasir (+) ya da geri itilir (-). 1'e ulasirsa yakalar.
    private void AddChase(float amount)
    {
        if (level == null || level.Type != LevelType.Chase || state != State.Playing) return;
        chase = Mathf.Clamp01(chase + amount);
        if (chaserShadow != null)
            chaserShadow.sizeDelta = new Vector2(chaserShadow.sizeDelta.x, Mathf.Lerp(0f, player.Y + 60f, chase));

        if (chase >= 0.75f && !chaseWarned)
        {
            chaseWarned = true;
            ShowBanner("IT'S CATCHING UP!", hitColor);
        }
        else if (chase < 0.6f) chaseWarned = false;

        if (chase >= 1f)
        {
            ShowBanner("CAUGHT!", hitColor);
            AudioManager.Play(Sfx.Hit);
            FailLevel(true);
        }
    }

    // BOSS: gelen her nota boss'a vurur. Cani bitince bolum kazanilir.
    private void ShowBoss()
    {
        if (bossRoot == null || level == null || !level.IsBoss) return;
        bossRoot.DOKill();
        bossRoot.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetLink(bossRoot.gameObject);
        Vector2 home = bossRoot.anchoredPosition;
        bossBob = bossRoot.DOAnchorPosY(home.y - 22f, 0.8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
            .SetLink(bossRoot.gameObject);
    }

    private void DamageBoss(int amount)
    {
        if (level == null || !level.IsBoss || state != State.Playing) return;
        bossHp -= amount;
        if (bossRoot != null)
        {
            bossRoot.DOPunchScale(Vector3.one * 0.12f, 0.2f, 8, 0.6f).SetLink(bossRoot.gameObject);
            var image = bossRoot.GetComponentInChildren<Image>();
            if (image != null)
            {
                image.DOKill();
                image.color = Color.white;
                image.DOColor(new Color(1f, 0.55f, 0.6f), 0.06f).SetLoops(2, LoopType.Yoyo).SetLink(image.gameObject);
            }
        }
        UpdateGoalHud();
        if (bossHp > 0) return;

        bossBob?.Kill();
        if (bossRoot != null)
        {
            // Boss ustten sabitli: patlama icin alttan olculen konuma cevrilir.
            UIBurst.Spawn(fxLayer, new Vector2(0f, track.rect.height + bossRoot.anchoredPosition.y), burstSprite, hitColor, 30, 380f);
            bossRoot.DOKill();
            bossRoot.DOScale(1.6f, 0.35f).SetEase(Ease.OutQuad).SetLink(bossRoot.gameObject)
                .OnComplete(() => bossRoot.gameObject.SetActive(false));
        }
        CompleteLevel();
    }

    private Color NoteColor(int lane) =>
        noteColors != null && noteColors.Length > 0 ? noteColors[Mathf.Abs(lane) % noteColors.Length] : sparkColor;

    // ------------------------------------------------------------ GIRIS + SAYIM

    // Menuden gelindiyse top zaten cizginin ustune dusmustur (MainMenuController).
    // Restart'ta ise top yukaridan cizgiye duser. Sonra pist akmaya baslar ve sayim gelir.
    private bool Piano => level != null && level.Piano && pianoFinale != null;

    private void StartIntro()
    {
        state = State.Intro;
        player.InputEnabled = false;
        // Final: once piyano sinematigi, sonra her zamanki giris.
        if (Piano)
        {
            MainMenuController.ConsumeHandoff();
            pianoFinale.Play(BeginIntro);
            return;
        }
        BeginIntro();
    }

    private void BeginIntro()
    {

        float delay = 0.3f;
        if (!MainMenuController.ConsumeHandoff())
        {
            delay = 0.7f;
            player.Drop(900f, 0.45f, OnPlayerLanded);
        }

        DOTween.To(() => speed, value => speed = value, baseSpeed, 1.2f)
            .SetDelay(delay * 0.5f)
            .SetEase(Ease.InQuad)
            .SetLink(gameObject);
        DOVirtual.DelayedCall(delay, StartCountdown).SetLink(gameObject);
    }

    private void OnPlayerLanded()
    {
        AudioManager.Play(Sfx.Land);
        lanes.Pluck(player.Lane, 16f);
        UIBurst.Spawn(fxLayer, player.Position, burstSprite, mintColor, 10, 140f);
    }

    // Juice: "Kaydir" ipucu belirir, 3-2-1-GO! buyukten kuculerek gelir.
    // GO aninda tek cizgi uce ayrilir ve oyun baslar.
    private void StartCountdown()
    {
        player.InputEnabled = true; // tek seritte denemek serbest: top kenara carpip titrer
        if (hintGoalText != null && level != null)
        {
            string goal = Loc.F("LEVEL {0}", level.Number) + ":  " + level.GoalText;
            string rule = level.Type switch
            {
                LevelType.Melody => "<color=#FF7E98>" + Loc.T("SOUR NOTES COST A HEART") + "</color>",
                LevelType.Chase => "<color=#FF7E98>" + Loc.T("NOTES PUSH THE SHADOW BACK") + "</color>",
                LevelType.Puzzle => "<color=#FFD45C>" + Loc.T("EVERY STEP COUNTS - PLAN AHEAD") + "</color>",
                LevelType.Boss => "<color=#FF7E98>" + Loc.T("EVERY NOTE HITS THE BOSS") + "</color>",
                _ => null
            };
            if (level.Reverse) rule = "<color=#FF7E98>" + Loc.T("CONTROLS ARE REVERSED!") + "</color>";
            else if (level.FlipEvery > 0f) rule = "<color=#FF7E98>" + Loc.F("CONTROLS FLIP EVERY {0}s!", Mathf.RoundToInt(level.FlipEvery)) + "</color>";
            else if (level.Strict) rule = "<color=#FFD45C>" + Loc.T("MISS A NOTE = LOSE A HEART") + "</color>";
            else if (level.Dark && rule == null) rule = "<color=#E5BAAF>" + Loc.T("DARK STAGE: WATCH THE WARNINGS") + "</color>";
            if (rule != null) goal += "\n" + rule;
            hintGoalText.text = goal;
        }
        if (hintGroup != null)
            DOTween.To(() => hintGroup.alpha, value => hintGroup.alpha = value, 1f, 0.3f).SetLink(hintGroup.gameObject);

        Sequence sequence = DOTween.Sequence().SetLink(gameObject);
        string[] steps = { "3", "2", "1", Loc.T("GO!") };
        for (int i = 0; i < steps.Length; i++)
        {
            string label = steps[i];
            bool isGo = i == steps.Length - 1;
            sequence.AppendCallback(() => ShowCountdownStep(label, isGo));
            if (isGo) sequence.AppendCallback(SplitLanes);
            sequence.AppendInterval(isGo ? 0.45f : 0.55f);
        }
        sequence.AppendCallback(() =>
        {
            if (countdownText != null) FadeText(countdownText, 0f, 0.2f);
            if (hintGroup != null)
                DOTween.To(() => hintGroup.alpha, value => hintGroup.alpha = value, 0f, 0.4f).SetLink(hintGroup.gameObject);
        });
    }

    private void ShowCountdownStep(string label, bool isGo)
    {
        AudioManager.Play(isGo ? Sfx.Go : Sfx.Countdown);
        if (countdownText == null) return;

        countdownText.text = label;
        countdownText.color = isGo ? mintColor : Color.white;
        countdownText.alpha = 1f;
        Transform t = countdownText.transform;
        t.DOKill();
        t.localScale = Vector3.one * 2.2f;
        t.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(countdownText.gameObject);
    }

    private void SplitLanes()
    {
        int count = level != null ? level.StartLanes : 3;
        lanes.SplitFromCenter(count, 0.45f);
        player.SetLane((count - 1) / 2);
        ResetLastFree();
        state = State.Playing;
        ShowBoss();
        StartDemo();
    }

    // ------------------------------------------------------------ ROKO DEMOSU (ilk MACERA kosusu)
    // Ilk kosunun ilk ~8 saniyesinde top kendi kendine oynar (otopilot), ROKO ne yapildigini soyler:
    // notalari topla, kopuk tellerden kac. Bu surede can gitmez. Ekrana dokununca hemen oyuncuya gecer.
    private const string DemoKey = "AdventureDemoSeen";
    private const float DemoDuration = 8f;
    private bool demo;
    private float demoLeft;
    private float demoStartedAt;
    private Tween demoPulse;

    private void StartDemo()
    {
        if (level != null || PlayerPrefs.GetInt(DemoKey, 0) == 1 || bannerText == null) return;
        demo = true;
        demoLeft = DemoDuration;
        demoStartedAt = Time.unscaledTime;
        player.UserBlocked = true;
        DOTween.Kill(bannerText);
        bannerText.transform.DOKill();
        bannerText.text = Loc.T("WATCH ROKO PLAY!") + "\n<size=60%>" + Loc.T("GRAB NOTES - DODGE BROKEN STRINGS") + "\n" + Loc.T("TAP TO PLAY YOURSELF") + "</size>";
        bannerText.color = Color.white;
        bannerText.alpha = 1f;
        bannerText.transform.localScale = Vector3.one;
        demoPulse = bannerText.transform.DOScale(1.06f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(bannerText.gameObject);
    }

    private void TickDemo()
    {
        if (!demo) return;
        if (state != State.Playing) return;
        DriveAutoPilot();
        demoLeft -= Time.deltaTime;
        Pointer pointer = Pointer.current;
        bool tapped = pointer != null && pointer.press.wasPressedThisFrame && Time.unscaledTime > demoStartedAt + 0.6f;
        if (demoLeft <= 0f || tapped) EndDemo();
    }

    private void EndDemo()
    {
        demo = false;
        player.UserBlocked = false;
        PlayerPrefs.SetInt(DemoKey, 1);
        PlayerPrefs.Save();
        demoPulse?.Kill();
        bannerText.transform.localScale = Vector3.one;
        ShowBanner("YOUR TURN!", mintColor);
    }

    // ------------------------------------------------------------ SERITLER

    // Juice: "NEW STRING!" yazisi, kisa agir cekim, yeni tel yukaridan asagi gerilir ve tinlar,
    // diger teller (ve uzerlerindeki her sey) kayip yer acar, ozel bir ses calar.
    private void AddLane()
    {
        if (lanes.Count >= lanes.MaxLanes) return;

        // 3->4 saga, 4->5 sola, 5->6 saga eklenir: oyuncu hep pistin ortasina yakin kalir.
        bool onLeft = lanes.Count % 2 == 0;
        if (onLeft)
        {
            foreach (TrackItem item in items) item.Lane++;
            player.ShiftLane(1);
        }
        lanes.AddLane(onLeft, 0.55f);
        lastLaneChangeAt = elapsed;
        ResetLastFree();

        AudioManager.Play(Sfx.NewLane);
        ShowBanner("NEW STRING!", sparkColor);
        // Agir cekim yok: ADVENTURE hicbir anda yavaslamaz.
        Haptics.Tap();
    }

    // Serit eklenmeden hemen once ve hemen sonra kopuk tel gelmez.
    private bool InBreather
    {
        get
        {
            if (elapsed - lastLaneChangeAt < 1f) return true;
            return nextLaneStep < laneTimes.Length
                   && lanes.Count < lanes.MaxLanes
                   && laneTimes[nextLaneStep] - elapsed < laneBreather;
        }
    }

    private void ResetLastFree()
    {
        lastFree.Clear();
        for (int lane = 0; lane < lanes.Count; lane++) lastFree.Add(lane);
    }

    // ------------------------------------------------------------ PIST

    private void SpawnRow()
    {
        int count = lanes.Count;
        List<int> blocked = InBreather ? new List<int>() : PickBarrierLanes(count);
        foreach (int lane in blocked) Spawn(Kind.Barrier, lane);

        var free = new List<int>(count);
        for (int lane = 0; lane < count; lane++)
            if (!blocked.Contains(lane)) free.Add(lane);
        lastFree.Clear();
        lastFree.AddRange(free);

        Shuffle(free);
        int slot = 0;
        if (powerUpScale > 0f && elapsed > powerUpAfter / Mathf.Max(1f, powerUpScale) && Random.value < powerUpChance * powerUpScale)
        {
            bool canShield = !player.HasShield && !HasItemOfKind(Kind.Shield);
            bool canMagnet = magnetLeft <= 0f && !HasItemOfKind(Kind.Magnet);
            if (canShield && (!canMagnet || Random.value < 0.5f)) Spawn(Kind.Shield, free[slot++]);
            else if (canMagnet) Spawn(Kind.Magnet, free[slot++]);
        }

        // ADVENTURE: her notayi toplamak zorunlu, bu yuzden satirda tek nota olur ve
        // bir oncekine en fazla iki tel uzakta durur (her zaman yetisilebilir).
        if (slot < free.Count && Random.value < sparkChance)
        {
            int pick = slot;
            // Isinmada nota hep topun teline gelir (tel sayisi degisse bile kaymaz); sonra bir oncekine yakin.
            bool warm = elapsed < AdventureWarmup;
            int from = warm || lastNoteLane < 0 || lastNoteLane >= count ? player.Lane : lastNoteLane;
            int reach = elapsed < AdventureWarmup ? 0 : elapsed < AdventureWarmup * 2f ? 1 : 2;
            int best = int.MaxValue;
            for (int k = slot; k < free.Count; k++)
            {
                int dist = Mathf.Abs(free[k] - from);
                if (dist <= reach) { pick = k; break; }
                if (dist < best) { best = dist; pick = k; }
            }
            int lane = free[pick];
            free.RemoveAt(pick);
            Spawn(Kind.Spark, lane);
            lastNoteLane = lane;
        }
    }

    // Kural: 3 seritte en az 1, 4+ seritte en az 2 cikis kalir. Zamanla daha cok kopuk tel gelir.
    private List<int> PickBarrierLanes(int count)
    {
        int minFree = count >= 4 ? 2 : 1;
        int maxBarriers = count - minFree;
        int wanted = 1;
        float extraChance = Mathf.Min(0.55f * Mathf.Max(1f, density), (0.1f + elapsed / 150f) * density);
        if (elapsed > 8f / density)
            while (wanted < maxBarriers && Random.value < extraChance) wanted++;

        var order = new List<int>(count);
        for (int attempt = 0; attempt < 16; attempt++)
        {
            order.Clear();
            for (int lane = 0; lane < count; lane++) order.Add(lane);
            Shuffle(order);
            List<int> blocked = order.GetRange(0, wanted);
            if (IsReachable(blocked, count)) return blocked;
            if (attempt % 4 == 3 && wanted > 1) wanted--;
        }
        return new List<int>();
    }

    // Onceki satirin her cikisindan en fazla 2 serit otede bir cikis olmali (yetismek mumkun kalsin).
    private bool IsReachable(List<int> blocked, int count)
    {
        foreach (int from in lastFree)
        {
            bool reachable = false;
            for (int lane = Mathf.Max(0, from - 2); lane <= Mathf.Min(count - 1, from + 2); lane++)
            {
                if (blocked.Contains(lane)) continue;
                reachable = true;
                break;
            }
            if (!reachable) return false;
        }
        return true;
    }

    private static void Shuffle(List<int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private bool HasItemOfKind(Kind kind)
    {
        foreach (TrackItem item in items)
            if (item.Kind == kind) return true;
        return false;
    }

    private void Spawn(Kind kind, int lane)
    {
        RectTransform template = kind switch
        {
            Kind.Spark => sparkTemplate,
            Kind.Gold => goldTemplate,
            Kind.Sour => sourTemplate,
            Kind.Barrier => Piano && hammerTemplate != null ? hammerTemplate : barrierTemplate,
            Kind.Shield => shieldTemplate,
            _ => magnetTemplate
        };
        if (template == null) return;

        float top = track.rect.height;
        RectTransform rect = Instantiate(template, track);
        rect.gameObject.SetActive(true);
        // Pistin en altina: karanlik sahnede golgenin altinda kalir, uyari isaretleri ise ustunde.
        rect.SetAsFirstSibling();
        rect.anchoredPosition = new Vector2(lanes.X(lane), top + spawnAbove);
        var item = new TrackItem { Rect = rect, Lane = lane, Kind = kind };

        if (kind == Kind.Barrier)
        {
            rect.sizeDelta = new Vector2(lanes.Spacing * barrierWidth, rect.sizeDelta.y);
            var broken = rect.GetComponent<BrokenString>();
            if (broken != null) broken.SetWireColor(lanes.StringColor(lane));
            item.Warning = SpawnWarning(lanes.X(lane), top);
        }
        else if (kind == Kind.Spark)
        {
            if (level == null) TintNote(rect, AdventureInk, new Color(1f, 0.97f, 0.9f, 0.55f));
            else TintNote(rect, NoteColor(lane));
        }
        items.Add(item);
    }

    // Beyaz nota telin rengine boyanir; arkasindaki hale de ayni renkte.
    private static void TintNote(RectTransform rect, Color color) =>
        TintNote(rect, Color.Lerp(color, Color.white, 0.25f), new Color(color.r, color.g, color.b, 0.4f));

    private static void TintNote(RectTransform rect, Color core, Color glow)
    {
        Transform glowRect = rect.Find("NoteGlow");
        if (glowRect != null) glowRect.GetComponent<Image>().color = glow;
        Transform coreRect = rect.Find("NoteCore");
        if (coreRect != null) coreRect.GetComponent<Image>().color = core;
    }

    // ADVENTURE gorunumu: gitar gizlenir, zemin duz bej, teller koyu; yanlarda kombo isiklari kurulur.
    private void DressAdventure()
    {
        if (neck != null) neck.gameObject.SetActive(false);
        // Duzen hep ayni (duz zemin, koyu teller); renkler secili gitara uyar.
        GuitarDesign guitar = GuitarLibrary.Selected;
        AdventureTheme theme = AdventureTheme.For(guitar != null ? guitar.name : null);
        GameObject background = GameObject.Find("BackgroundImage");
        if (background != null && background.TryGetComponent(out Image backgroundImage))
        {
            backgroundImage.sprite = null;
            backgroundImage.color = theme.Background;
        }
        Transform shade = world != null ? world.Find("TopShade") : null;
        if (shade != null && shade.TryGetComponent(out Image shadeImage)) shadeImage.color = theme.Shade;
        lanes.SetStringColors(theme.Wound, theme.Plain);
        BuildSideGlows();
    }

    // Kombo isiklari: ekranin iki kenarinda yumusak, sicak bir parlama. Nota hangi tarafta alindiysa o taraf yanar.
    private void BuildSideGlows()
    {
        if (fxLayer == null) return;
        const int width = 64;
        var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < width; x++)
        {
            float t = 1f - x / (width - 1f);
            texture.SetPixel(x, 0, new Color(1f, 1f, 1f, t * t));
        }
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, 1f), new Vector2(0.5f, 0.5f));
        leftGlow = MakeSideGlow("ComboGlowLeft", sprite, 0f);
        rightGlow = MakeSideGlow("ComboGlowRight", sprite, 1f);
    }

    private Image MakeSideGlow(string name, Sprite sprite, float side)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(fxLayer, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = new Vector2(side, 0f);
        rect.anchorMax = new Vector2(side, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(260f, 0f);
        rect.anchoredPosition = new Vector2(side < 0.5f ? 130f : -130f, 0f);
        if (side > 0.5f) rect.localScale = new Vector3(-1f, 1f, 1f);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.color = Color.clear;
        return image;
    }

    // Seri buyudukce isik guclenir ve rengi degisir (bal -> mercan -> gul -> adacayi). Hepsi sicak ve mat, neon degil.
    private void FlashSide(float x, bool both)
    {
        if (leftGlow == null) return;
        Color color = combo < 10 ? new Color(0.96f, 0.76f, 0.4f)
            : combo < 20 ? new Color(0.93f, 0.55f, 0.42f)
            : combo < 30 ? new Color(0.85f, 0.5f, 0.58f)
            : new Color(0.5f, 0.72f, 0.64f);
        color.a = Mathf.Lerp(0.14f, 0.4f, Mathf.Clamp01(combo / 30f)) * (both ? 1.25f : 1f);
        bool center = Mathf.Abs(x) < 40f;
        if (both || center || x < 0f) PulseGlow(leftGlow, center && !both ? color * new Color(1f, 1f, 1f, 0.6f) : color);
        if (both || center || x > 0f) PulseGlow(rightGlow, center && !both ? color * new Color(1f, 1f, 1f, 0.6f) : color);
    }

    private static void PulseGlow(Image image, Color color)
    {
        image.DOKill();
        image.color = color;
        image.DOFade(0f, 0.65f).SetEase(Ease.OutQuad).SetLink(image.gameObject);
    }

    // Juice: kopuk tel ekrana girmeden once seridin tepesinde pembe "!" belirir ve sakin bir nabizla atar.
    private RectTransform SpawnWarning(float x, float top)
    {
        if (warningTemplate == null) return null;

        RectTransform warning = Instantiate(warningTemplate, track);
        warning.gameObject.SetActive(true);
        warning.anchoredPosition = new Vector2(x, top - WarningInset);
        warning.localScale = Vector3.zero;
        warning.DOScale(1f, 0.18f)
            .SetEase(Ease.OutBack)
            .SetLink(warning.gameObject)
            .OnComplete(() => warning.DOScale(1.12f, 0.3f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(warning.gameObject));
        return warning;
    }

    private void RemoveWarning(TrackItem item)
    {
        if (item.Warning == null) return;
        RectTransform warning = item.Warning;
        item.Warning = null;
        warning.DOKill();
        warning.DOScale(0f, 0.12f)
            .SetEase(Ease.InBack)
            .SetLink(warning.gameObject)
            .OnComplete(() => Destroy(warning.gameObject));
    }

    private void MoveItems(float dt)
    {
        float playerY = player.Y;
        float top = track.rect.height;
        bool magnetOn = magnetLeft > 0f;
        if (level != null) MoveMarks(dt);

        for (int i = items.Count - 1; i >= 0; i--)
        {
            TrackItem item = items[i];
            Vector2 position = item.Rect.anchoredPosition;
            position.x = item.Lane >= 0 ? lanes.X(item.Lane) : 0f;
            position.y -= speed * dt;
            item.Rect.anchoredPosition = position;
            float dy = position.y - playerY;

            // Son akor topa ulasti: sarki bitti.
            if (item.Kind == Kind.Finish)
            {
                if (dy <= 0f)
                {
                    CompleteLevel();
                    return;
                }
                continue;
            }
            bool isNote = item.Kind == Kind.Spark || item.Kind == Kind.Gold;

            if (item.Kind == Kind.Barrier)
            {
                item.Rect.sizeDelta = new Vector2(lanes.Spacing * barrierWidth, item.Rect.sizeDelta.y);
                if (item.Warning != null)
                {
                    if (position.y > top - 20f) item.Warning.anchoredPosition = new Vector2(position.x, top - WarningInset);
                    else RemoveWarning(item);
                }
            }

            if (isNote && magnetOn && !item.Missed && dy > -40f && dy < magnetRange && item.Lane != player.Lane)
            {
                items.RemoveAt(i);
                CollectSpark(item, true);
                if (state != State.Playing) return;
                continue;
            }

            if (item.Lane == player.Lane && !item.Missed)
            {
                float range = item.Kind == Kind.Barrier ? barrierHitRange : pickupHitRange;
                if (Mathf.Abs(dy) < range)
                {
                    if (item.Kind == Kind.Barrier)
                    {
                        // Kopuk tel carpinca kaybolmaz, asagi akmaya devam eder (bosluk teller uzerinde kalir).
                        if (!player.IsInvulnerable)
                        {
                            HitBarrier(item);
                            if (state != State.Playing) return;
                        }
                    }
                    else if (item.Kind == Kind.Sour)
                    {
                        if (!player.IsInvulnerable)
                        {
                            items.RemoveAt(i);
                            HitSour(item);
                            if (state != State.Playing) return;
                        }
                    }
                    else
                    {
                        items.RemoveAt(i);
                        if (isNote) CollectSpark(item, false);
                        else CollectPowerUp(item);
                        if (state != State.Playing) return;
                    }
                    continue;
                }
            }

            // Nota kacirildi: kombo sifirlanir, kovalayan golge yaklasir.
            if (isNote && !item.Missed && dy < -pickupHitRange)
            {
                item.Missed = true;
                combo = 0;
                hud.SetCombo(1);
                AddChase(chasePerMiss);
                if (state != State.Playing) return;
                // ADVENTURE ve NO MISSES bolumu: kacan nota can goturur.
                if (level == null || level.Strict)
                {
                    MissedSpark(item);
                    if (state != State.Playing) return;
                }
            }

            if (position.y < -150f)
            {
                items.RemoveAt(i);
                RemoveWarning(item);
                Destroy(item.Rect.gameObject);
            }
        }
    }

    // Kopuk tellerin yerinde teller kesik gorunur (bosluk her kare yeniden bildirilir).
    private void PushGaps()
    {
        foreach (TrackItem item in items)
            if (item.Kind == Kind.Barrier)
                lanes.AddGap(item.Lane, item.Rect.anchoredPosition.y, item.Rect.sizeDelta.y * 0.5f);
    }

    private int Multiplier => Mathf.Min(maxMultiplier, 1 + combo / sparksPerMultiplier);

    // Juice: kivilcim patlar (parcaciklar), kivilcim sayaci punch + altin flas yapar, tel tinlar,
    // kombo artarken calan nota pentatonik dizide yukselir (toplamak kucuk bir melodi calar).
    private void CollectSpark(TrackItem item, bool pulledByMagnet)
    {
        bool gold = item.Kind == Kind.Gold;
        int value = gold ? 5 : 1;
        combo++;
        sparks += value;
        int multiplier = Multiplier;
        if (level != null)
        {
            score += multiplier * value;
            hud.SetScore(score, true);
            hud.SetCombo(multiplier);
        }
        // ADVENTURE: sayac bu oyunda kasaya girecek notayi gosterir (gunluk hak dolunca durur).
        hud.SetSparks(level == null ? Mathf.Min(sparks, noteBudget) : sparks, true);
        // REGULAR: nota telin perdesinde calar (yol bir melodi olur); ADVENTURE: kombo pentatonikte yukselir.
        float pitch = level != null ? lanes.Pitch(item.Lane) * (gold ? 2f : 1f) : SparkPitch();
        AudioManager.Play(Piano ? Sfx.PianoNote : Sfx.Spark, pitch, gold ? 0.9f : 0.7f);
        lanes.Pluck(item.Lane, gold ? 14f : 7f);
        Color burstColor = gold ? sparkColor : NoteColor(item.Lane);
        if (level == null) FlashSide(item.Rect.anchoredPosition.x, combo > 0 && combo % StreakStep == 0);
        // Seri hizi artirir: oyuncu bunu "SPEED UP!" ile ogrenir (kombo yazilariyla cakismasin diye 5 ve 25'te).
        if (level == null && (combo == 5 || combo == 25)) PlaySpeedUp();
        if (level == null && !budgetWarned && sparks >= noteBudget && !demo)
        {
            budgetWarned = true;
            ShowBanner("DAILY NOTES FULL! GO FOR THE RECORD", sparkColor);
        }
        else if (gold) ShowBanner("GOLD NOTE +5", sparkColor);
        // Seri: her 10 notada bir kombo yazisi (GOOD! -> GREAT! -> ... -> INCREDIBLE!), ekranin ust kisminda:
        // gelen notalari ve yolu kapatmaz (banner'in da ustunde, ust bilginin hemen altinda).
        if (combo > 0 && combo % StreakStep == 0 && bannerText != null && !demo)
        {
            int streakLevel = combo / StreakStep;
            ComboCallout.Show(bannerText, streakLevel, new Vector2(Random.Range(-40f, 40f), 160f));
            UIBurst.Spawn(fxLayer, player.Position, burstSprite, sparkColor, 16, 240f);
            AudioManager.Play(Sfx.Go, 0.9f + 0.08f * Mathf.Min(streakLevel, 6), 0.5f);
        }

        RectTransform rect = item.Rect;
        if (level != null)
        {
            AddChase(-chasePerNote * (gold ? 3f : 1f));
            UpdateGoalHud();
            DamageBoss(value);
        }
        if (pulledByMagnet)
        {
            // Miknatis: kivilcim topa dogru ucar, varinca patlar.
            DOTween.To(() => rect.anchoredPosition, value => rect.anchoredPosition = value, player.Position, 0.18f)
                .SetEase(Ease.InQuad)
                .SetLink(rect.gameObject)
                .OnComplete(() =>
                {
                    UIBurst.Spawn(fxLayer, rect.anchoredPosition, burstSprite, burstColor, 8, 120f);
                    Destroy(rect.gameObject);
                });
            return;
        }

        UIBurst.Spawn(fxLayer, rect.anchoredPosition, burstSprite, burstColor, gold ? 18 : 10, gold ? 220f : 150f);
        rect.DOScale(1.8f, 0.15f)
            .SetEase(Ease.OutQuad)
            .SetLink(rect.gameObject)
            .OnComplete(() => Destroy(rect.gameObject));
    }

    private float SparkPitch()
    {
        int index = Mathf.Max(0, combo - 1);
        int semitones = index < SparkScale.Length
            ? SparkScale[index]
            : SparkScale[3 + (index - SparkScale.Length) % 3];
        return Mathf.Pow(2f, semitones / 12f);
    }

    private void CollectPowerUp(TrackItem item)
    {
        AudioManager.Play(Sfx.PowerUp);
        Color color = item.Kind == Kind.Shield ? mintColor : magnetColor;
        UIBurst.Spawn(fxLayer, item.Rect.anchoredPosition, burstSprite, color, 14, 190f);
        ShowBanner(item.Kind == Kind.Shield ? "SHIELD!" : "MAGNET!", color);

        if (item.Kind == Kind.Shield) player.SetShield(true);
        else
        {
            magnetLeft = magnetDuration;
            player.SetMagnet(true);
            hud.SetMagnet(1f, magnetDuration);
        }
        Destroy(item.Rect.gameObject);

        powerUpsTaken++;
    }

    // Juice: kopuk uclar sicrar, tel sertce titrer, pembe kivilcimlar dagilir, sap sarsilir,
    // top yanip soner, kalp sallanip soner. Kalkan varsa can gitmez, kalkan kirilir.
    private void HitBarrier(TrackItem item)
    {
        item.Missed = true;
        RemoveWarning(item);
        var broken = item.Rect.GetComponent<BrokenString>();
        if (broken != null) broken.Flare();
        lanes.Pluck(item.Lane, 26f);
        if (Piano)
        {
            // Tokmak tele iner: dong!
            AudioManager.Play(Sfx.PianoHammer);
            item.Rect.DOKill(true);
            item.Rect.DOPunchScale(new Vector3(0.25f, -0.35f, 0f), 0.3f, 8).SetLink(item.Rect.gameObject);
        }

        if (player.HasShield)
        {
            player.SetShield(false);
            AudioManager.Play(Sfx.ShieldBreak);
            UIBurst.Spawn(fxLayer, player.Position, burstSprite, mintColor, 14, 200f);
            return;
        }

        LoseLife();
    }

    // MELODY: bozuk notaya dokununca nota catlar; kalkan varsa kalkan gider, yoksa can.
    private void HitSour(TrackItem item)
    {
        RectTransform rect = item.Rect;
        UIBurst.Spawn(fxLayer, rect.anchoredPosition, burstSprite, hitColor, 12, 170f);
        rect.DOKill();
        rect.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetLink(rect.gameObject).OnComplete(() => Destroy(rect.gameObject));
        lanes.Pluck(item.Lane, 20f);
        AudioManager.Play(Sfx.Deny, 0.7f, 0.9f);
        if (player.HasShield)
        {
            player.SetShield(false);
            AudioManager.Play(Sfx.ShieldBreak);
            return;
        }
        ShowBanner("SOUR NOTE!", hitColor);
        LoseLife();
    }

    // NO MISSES: kacan kivilcim sonmus gibi kuculur, kalkan varsa kalkan gider, yoksa can.
    private void MissedSpark(TrackItem item)
    {
        item.Rect.DOKill();
        item.Rect.DOScale(0.4f, 0.2f).SetLink(item.Rect.gameObject);
        if (player.IsInvulnerable) return; // az once carpildiysa ayni anda ikinci can gitmesin
        if (player.HasShield)
        {
            player.SetShield(false);
            AudioManager.Play(Sfx.ShieldBreak);
            return;
        }
        ShowBanner("MISSED!", hitColor);
        LoseLife();
    }

    private void LoseLife()
    {
        AddChase(chasePerHit);
        if (state != State.Playing || demo) return;
#if UNITY_EDITOR
        // Video turunda otopilot acikken can gitmez (tur, Game Over'i pilotu kapatarak kendisi getirir).
        if (VideoTour.Active && autoPilot) return;
#endif
        lives--;
        combo = 0;
        Haptics.Heavy();
        hud.SetCombo(1);
        hud.LoseHeart(lives);
        player.Hit();
        AudioManager.Play(Sfx.Hit);
        UIBurst.Spawn(fxLayer, player.Position, burstSprite, hitColor, 12, 180f);

        RectTransform shakeTarget = world != null ? world : track;
        shakeTarget.DOKill(true);
        shakeTarget.DOShakePosition(0.28f, new Vector3(16f, 10f, 0f), 14).SetLink(shakeTarget.gameObject);

        if (lives > 0) return;
        if (level != null) FailLevel(false);
        else EndGame();
    }

    // FLIPPING: donusten 1.5 sn once uyari gelir, sonra kontroller ters doner (teller tinlar, banner cikar).
    private void UpdateFlip()
    {
        if (!flipWarned && elapsed >= nextFlipAt - 1.5f)
        {
            flipWarned = true;
            ShowBanner("FLIP INCOMING!", magnetColor);
        }
        if (elapsed < nextFlipAt) return;
        nextFlipAt += level.FlipEvery;
        flipWarned = false;
        player.Reversed = !player.Reversed;
        AudioManager.Play(Sfx.SpeedUp, player.Reversed ? 0.8f : 1.2f, 0.6f);
        ShowBanner(player.Reversed ? "REVERSED!" : "BACK TO NORMAL!", player.Reversed ? hitColor : mintColor);
        lanes.Strum(12f, 0.03f);
    }

    // Juice: her hizlanmada butun teller sirayla tinlar, "SPEED UP!" yazisi gelir, yukselen bir arpej calar.
    private void PlaySpeedUp()
    {
        AudioManager.Play(Sfx.SpeedUp, 1f, 0.6f);
        ShowBanner("SPEED UP!", mintColor);
        lanes.Strum(9f, 0.04f);
    }

    private void ShowBanner(string text, Color color)
    {
        if (bannerText == null || demo) return; // demoda ROKO'nun yazisi ekranda kalir
        bannerText.text = Loc.T(text);
        bannerText.color = color;
        bannerText.alpha = 1f;

        Transform t = bannerText.transform;
        t.DOKill();
        DOTween.Kill(bannerText);
        t.localScale = Vector3.one * 0.5f;
        t.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetLink(bannerText.gameObject);
        FadeText(bannerText, 0f, 0.4f).SetDelay(0.8f);
    }

    private static Tween FadeText(TextMeshProUGUI text, float target, float duration)
    {
        return DOTween.To(() => text.alpha, value => text.alpha = value, target, duration)
            .SetTarget(text)
            .SetLink(text.gameObject);
    }

    // ------------------------------------------------------------ PAUSE

    public void Pause()
    {
        if (state != State.Playing) return;
        state = State.Paused;
        Time.timeScale = 0f;
        player.InputEnabled = false;
        pausePanel.Open();
    }

    public void Resume()
    {
        if (state != State.Paused || !pausePanel.IsOpen) return;
        if (settingsPanel != null && settingsPanel.IsOpen) settingsPanel.HideInstant();

        pausePanel.Close(() =>
        {
            Time.timeScale = 1f;
            player.InputEnabled = true;
            state = State.Playing;
        });
    }

    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.Open();
    }

#if UNITY_EDITOR
    // Editor test araci. Statik: sahne yeniden yuklenince (Restart/Next) acik kalir.
    // F8 ya da Tools > LEAPLINE > Toggle Autopilot ile acilir.
    private static bool autoPilot;
    public static bool AutoPilot
    {
        get => autoPilot;
        set { autoPilot = value; Debug.Log("LEAPLINE: autopilot " + (value ? "ON" : "OFF")); }
    }
#endif
    private float autoPilotNextMove;
    private int[] autoPath;

    // Her serit icin bir maliyet hesaplar (yakin kopuk tel = cok pahali, kivilcim = ucuz) ve
    // en ucuz serite birer adim ilerler. Ters kontrolde yonu kendisi cevirir.
    private void DriveAutoPilot()
    {
        if (Time.time < autoPilotNextMove || lanes == null || lanes.Count == 0) return;
        // Sarkida (boss haric) cozucunun buldugu en iyi yol izlenir.
        if (level != null && !level.IsBoss)
        {
            autoPath ??= LevelCatalog.Solve(level.Rows, level.StartLanes, LevelCatalog.StartLane(level.StartLanes),
                level.Type == LevelType.Puzzle ? level.MoveBudget : int.MaxValue, out _, out _);
            if (autoPath != null)
            {
                if (marks.Count == 0) return;
                int target = autoPath[Mathf.Clamp(marks[0].Index, 0, autoPath.Length - 1)];
                if (target == player.Lane) return;
                int dir = target > player.Lane ? 1 : -1;
                player.Move(player.Reversed ? -dir : dir);
                autoPilotNextMove = Time.time + 0.11f;
                return;
            }
        }
        int count = lanes.Count;
        int current = player.Lane;
        var cost = new float[count];
        for (int lane = 0; lane < count; lane++) cost[lane] = Mathf.Abs(lane - current) * 8f;

        foreach (TrackItem item in items)
        {
            if (item.Lane < 0 || item.Lane >= count) continue;
            float dy = item.Rect.anchoredPosition.y - player.Y;
            bool hazard = item.Kind == Kind.Barrier || item.Kind == Kind.Sour;
            if (hazard && dy > -barrierHitRange && dy < 900f)
                cost[item.Lane] += 2000f - dy;
            else if (!hazard && !item.Missed && dy > 0f && dy < 700f)
                cost[item.Lane] -= item.Kind == Kind.Spark ? 60f : 90f;
        }

        int best = current;
        for (int lane = 0; lane < count; lane++)
            if (cost[lane] < cost[best]) best = lane;
        if (best == current) return;

        int direction = best > current ? 1 : -1;
        // Gecis yolunda cok yakin bir kopuk tel varsa bekle.
        int step = current + direction;
        foreach (TrackItem item in items)
        {
            if ((item.Kind != Kind.Barrier && item.Kind != Kind.Sour) || item.Lane != step) continue;
            float dy = item.Rect.anchoredPosition.y - player.Y;
            if (dy > -barrierHitRange && dy < barrierHitRange + 40f) return;
        }
        player.Move(player.Reversed ? -direction : direction);
        autoPilotNextMove = Time.time + 0.11f;
    }

    private void OnEscape()
    {
        if (state == State.Playing) Pause();
        else if (state == State.Paused)
        {
            if (settingsPanel != null && settingsPanel.IsOpen) settingsPanel.Hide();
            else Resume();
        }
    }

    // ------------------------------------------------------------ BOLUM HEDEFI (REGULAR)

    private void UpdateGoalHud()
    {
        if (level == null) return;
        switch (level.Type)
        {
            case LevelType.Boss:
                hud.SetGoal(Loc.T("BOSS"), "HP " + Mathf.Max(0, bossHp) + " / " + level.BossHp,
                    level.BossHp > 0 ? Mathf.Clamp01((float)bossHp / level.BossHp) : 0f);
                break;
            case LevelType.Puzzle:
                hud.SetGoal(Loc.T("MOVES"), Loc.F("{0} LEFT", movesLeft), SongProgress);
                break;
            case LevelType.Chase:
                hud.SetGoal(Loc.T("ESCAPE"), Loc.F("NOTES {0}", sparks), SongProgress);
                break;
            default:
                hud.SetGoal(level.TypeWord, Loc.F("NOTES {0}", sparks + " / " + level.BestNotes), SongProgress);
                break;
        }
    }

    private void UpdateClock()
    {
        if (level == null) return; // ADVENTURE'da sure yok
        hud.SetTime(elapsed);
    }

    // Yildizlar: sarkida ne kadar temiz caldigina gore.
    // SONG/MELODY/CHASE: notalarin %90'i + hic hasar = 3, %60 = 2. PUZZLE: en kisa yol = 3. BOSS: kaybedilen cana gore.
    private int ComputeStars(int lost)
    {
        switch (level.Type)
        {
            case LevelType.Boss:
                return lost == 0 ? 3 : lost == 1 ? 2 : 1;
            case LevelType.Puzzle:
                int used = level.MoveBudget - movesLeft;
                if (used <= level.MinMoves && lost == 0) return 3;
                return used <= level.MinMoves + 1 ? 2 : 1;
            default:
                float ratio = level.BestNotes > 0 ? (float)sparks / level.BestNotes : 1f;
                if (ratio >= 0.9f && lost == 0) return 3;
                return ratio >= 0.6f ? 2 : 1;
        }
    }

    private string SongStats()
    {
        switch (level.Type)
        {
            case LevelType.Boss:
                return Loc.F("BOSS HP {0}", Mathf.Max(0, bossHp) + " / " + level.BossHp) + "    " + Loc.F("TIME {0}", GameHud.FormatTime(elapsed));
            case LevelType.Puzzle:
                return Loc.F("MOVES {0}", (level.MoveBudget - movesLeft) + " / " + level.MoveBudget) + "    " + Loc.F("BEST {0}", level.MinMoves);
            default:
                return Loc.F("NOTES {0}", sparks + " / " + level.BestNotes) + "    " + Loc.F("SONG {0}%", Mathf.RoundToInt(SongProgress * 100f));
        }
    }

    // Juice: teller akor calar, "LEVEL COMPLETE!", altin patlama, pistteki her sey
    // kuculup kaybolur, gitar agir cekimde akmaya devam eder; sonra yildizlar tek tek gelir.
    private void CompleteLevel()
    {
        if (state != State.Playing) return;
        state = State.Over;
        celebrating = true;
        player.InputEnabled = false;
        player.SetMagnet(false);
        hud.SetMagnet(0f);
        rowsPassed = level.Rows.Length;
        UpdateGoalHud();

        int lost = maxLives - lives;
        int stars = ComputeStars(lost);
        bool firstClear = PlayerData.CompleteLevel(level.Number, stars);
        int bonus = firstClear ? level.Reward : LevelData.ReplayReward;
        int walletBefore = PlayerData.Notes;
        int earned = sparks + bonus;
        PlayerData.AddNotes(earned);

        AudioManager.Play(Sfx.NewLane);
        lanes.Strum(16f, 0.05f);
        ShowBanner(level.IsBoss ? "BOSS DEFEATED!" : "FINAL CHORD!", sparkColor);
        UIBurst.Spawn(fxLayer, player.Position, burstSprite, sparkColor, 24, 320f);
        ClearTrack();
        DOTween.Kill(this);
        DOTween.To(() => timeFactor, value => timeFactor = value, 0.3f, 0.4f).SetTarget(this).SetLink(gameObject);

        resultTitle.text = Loc.F("LEVEL {0} CLEAR!", level.Number);
        resultTitle.color = Color.white;
        resultScore.text = "0";
        resultStats.text = SongStats();
        if (resultInfo != null) resultInfo.text = level.Title;
        resultNewBest.text = Loc.T(firstClear ? "FIRST CLEAR" : "REPLAY") + "  +" + bonus;
        resultNewBest.gameObject.SetActive(true);
        SetSparkLine(0, walletBefore);
        SetupButtons(level.Number < LevelCatalog.Count, "REPLAY");
        SetStars(stars, true);
        mascotHappy = true;

        DOVirtual.DelayedCall(1.1f, () => ShowResult(earned, walletBefore, false, false), true).SetLink(gameObject);
    }

    // REGULAR: canlar bitti ya da golge yakaladi.
    private void FailLevel(bool caught)
    {
        if (state != State.Playing) return;
        state = State.Over;
        player.InputEnabled = false;
        player.SetMagnet(false);
        hud.SetMagnet(0f);

        int walletBefore = PlayerData.Notes;
        PlayerData.AddNotes(sparks);

        resultTitle.text = Loc.T(caught ? "CAUGHT!" : "LEVEL FAILED");
        resultTitle.color = Color.white;
        resultScore.text = "0";
        resultStats.text = SongStats();
        if (resultInfo != null) resultInfo.text = Loc.F("LEVEL {0}", level.Number) + "  -  " + level.GoalText;
        resultNewBest.gameObject.SetActive(false);
        SetSparkLine(0, walletBefore);
        SetupButtons(false, "RETRY");
        SetStars(0, false);
        mascotHappy = false;

        DOVirtual.DelayedCall(0.6f, () => ShowResult(sparks, walletBefore, false, true), true).SetLink(gameObject);
    }

    // Kazaninca pistteki kopuk teller, notalar ve uyarilar kuculerek kaybolur.
    private void ClearTrack()
    {
        foreach (TrackItem item in items)
        {
            RemoveWarning(item);
            RectTransform rect = item.Rect;
            rect.DOKill();
            rect.DOScale(0f, 0.25f).SetEase(Ease.InBack).SetLink(rect.gameObject).OnComplete(() => Destroy(rect.gameObject));
        }
        items.Clear();
    }

    // ------------------------------------------------------------ OYUN SONU (ADVENTURE)

    private void EndGame()
    {
        state = State.Over;
        player.InputEnabled = false;
        player.SetMagnet(false);
        hud.SetMagnet(0f);

        int previousBest = PlayerData.BestScore;
        bool newBest = score > previousBest;
#if UNITY_EDITOR
        // Otopilot skoru rekor sayilmaz ve online tabloya gitmez.
        if (autoPilot) newBest = false;
#endif
        if (newBest) PlayerData.BestScore = score;
        int walletBefore = PlayerData.Notes;
        int earned = PlayerData.GrantAdventureNotes(sparks);

        resultTitle.text = Loc.T("GAME OVER");
        resultTitle.color = Color.white;
        resultScore.text = "0";
        resultStats.text = Loc.F("BEST {0}", Mathf.Max(previousBest, score)) + "    " +
            Loc.F("TODAY {0}", PlayerData.AdventureNotesToday + " / " + AdventureRules.DailyNoteCap);
        resultNewBest.text = Loc.T("NEW BEST!");
        resultNewBest.gameObject.SetActive(newBest);
        SetSparkLine(0, walletBefore);
        SetupButtons(false, "PLAY AGAIN");
        SetStars(0, false);
        SubmitToLeaderboard();

        // Carpmayi gorebilmek icin kisa bir bekleme.
        mascotHappy = newBest;
        DOVirtual.DelayedCall(0.6f, () => ShowResult(earned, walletBefore, newBest, !newBest), true).SetLink(gameObject);
    }

    // Rekor online tabloya gonderilir (tablo her oyuncunun en iyisini tutar). Sonuc gelince dunya sirasi yazilir.
    private void SubmitToLeaderboard()
    {
        if (resultInfo == null) return;
#if UNITY_EDITOR
        if (VideoTour.Active)
        {
            resultInfo.text = "";
            return;
        }
        if (autoPilot)
        {
            resultInfo.text = VideoTour.Active ? "" : Loc.T("AUTOPILOT RUN - NOT SUBMITTED");
            return;
        }
#endif
        if (!OnlineService.IsSignedIn)
        {
            resultInfo.text = Loc.T("OFFLINE - YOUR BEST IS SAVED AND SENT LATER");
            OnlineService.EnsureStarted();
            return;
        }

        resultInfo.text = Loc.T("SENDING SCORE...");
        TextMeshProUGUI info = resultInfo;
        OnlineService.SubmitBest(PlayerData.BestScore, rank =>
        {
            if (info == null) return;
            info.text = rank > 0 ? Loc.T("WORLD RANK") + "  #" + rank : Loc.T("COULD NOT REACH THE LEADERBOARD");
        });
    }

    private void SetSparkLine(int earned, int walletBefore)
    {
        if (resultSparks != null) resultSparks.text = "+" + earned + "     " + Loc.F("TOTAL {0}", walletBefore + earned);
    }

    private void SetupButtons(bool showNext, string restartText)
    {
        if (nextButton != null) nextButton.SetActive(showNext);
        if (restartLabel != null) restartLabel.text = Loc.T(restartText);
    }

    private void SetStars(int count, bool visible)
    {
        if (resultStarRow != null) resultStarRow.SetActive(visible);
        if (resultStars == null) return;
        foreach (Image star in resultStars)
            if (star != null) star.sprite = starEmpty;
        starsToShow = visible ? count : 0;
    }

    private int starsToShow;
    private bool mascotHappy;

    // Juice: sonuc karti pop + fade ile gelir, skor ve kazanilan kivilcim sayarak artar,
    // rekor kirildiysa "NEW BEST!" nabiz gibi atar, bolum bittiyse yildizlar sirayla dolar.
    private void ShowResult(int earned, int walletBefore, bool pulseBadge, bool playSad)
    {
        AudioManager.Play(playSad ? Sfx.GameOver : Sfx.Buy);
        resultPanel.Open();
        if (resultMascot != null) resultMascot.Show(mascotHappy);

        int target = score;
        DOTween.To(() => 0, (int value) => resultScore.text = value.ToString(), target, Mathf.Clamp(target * 0.02f, 0.4f, 1.2f))
            .SetDelay(0.2f)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetLink(resultPanel.gameObject);

        DOTween.To(() => 0, (int value) => SetSparkLine(value, walletBefore), earned, Mathf.Clamp(earned * 0.03f, 0.3f, 1f))
            .SetDelay(0.5f)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetLink(resultPanel.gameObject);

        for (int i = 0; i < starsToShow && resultStars != null && i < resultStars.Length; i++)
        {
            Image star = resultStars[i];
            float pitch = Mathf.Pow(2f, (i * 4) / 12f);
            DOVirtual.DelayedCall(0.45f + i * 0.28f, () =>
            {
                star.sprite = starFull;
                star.transform.localScale = Vector3.one * 1.6f;
                star.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(star.gameObject);
                AudioManager.Play(Sfx.Spark, pitch, 0.8f);
            }, true).SetLink(star.gameObject);
        }

        if (!pulseBadge) return;
        Transform badge = resultNewBest.transform;
        badge.localScale = Vector3.one;
        badge.DOScale(1.12f, 0.5f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetLink(resultNewBest.gameObject);
    }

    // ------------------------------------------------------------ SAHNE GECISLERI

    public void Restart()
    {
        LeaveTo(SceneManager.GetActiveScene().name);
    }

    // REGULAR: bir sonraki bolum (Game sahnesi yeniden yuklenir).
    public void NextLevel()
    {
        if (level == null) return;
        GameSession.StartLevel(level.Number + 1);
        LeaveTo(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        LeaveTo("MainMenu");
    }

    private void LeaveTo(string sceneName)
    {
        if (isLeaving) return;
        isLeaving = true;
        DOVirtual.DelayedCall(ClickDelay, () =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }, true);
    }
}
