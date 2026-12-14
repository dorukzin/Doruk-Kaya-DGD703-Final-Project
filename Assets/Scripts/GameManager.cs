using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// LEAPLINE oyun dongusu (sonsuz mod).
// Giris: top tek bir cizginin ustunde durur, pist akmaya baslar, 3-2-1 sayilir ve GO'da cizgi uce ayrilir.
// Pist yukaridan asagi akar ve hiz hic durmadan artar. Belli saniyelerde bir serit daha eklenir (en fazla 6).
// Kivilcim = puan (kombo carpaniyla) + magazada harcanan para. Lazer = 1 can; 3 can biterse oyun biter.
// Ara sira guclendirme gelir: Kalkan (bir carpmayi affeder) ve Miknatis (yan seritlerdeki kivilcimlari ceker).
public class GameManager : MonoBehaviour
{
    private enum State { Intro, Playing, Paused, Over }
    private enum Kind { Spark, Barrier, Shield, Magnet }

    private class TrackItem
    {
        public RectTransform Rect;
        public RectTransform Warning;
        public int Lane;
        public Kind Kind;
        public bool Missed;
    }

    [Header("Sahne baglantilari")]
    [SerializeField] private PlayerOrb player;
    [SerializeField] private LaneField lanes;
    [SerializeField] private RectTransform track;
    [SerializeField] private RectTransform streakLayer;
    [SerializeField] private RectTransform fxLayer;
    [SerializeField] private RectTransform sparkTemplate;
    [SerializeField] private RectTransform barrierTemplate;
    [SerializeField] private RectTransform warningTemplate;
    [SerializeField] private RectTransform shieldTemplate;
    [SerializeField] private RectTransform magnetTemplate;
    [SerializeField] private GameHud hud;
    [SerializeField] private Sprite burstSprite;

    [Header("Sayim ve bildirimler")]
    [SerializeField] private TextMeshProUGUI countdownText;
    [SerializeField] private CanvasGroup hintGroup;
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

    [Header("Kurallar")]
    [SerializeField] private int startLives = 3;
    [SerializeField] private float startSpeed = 600f;
    [Tooltip("Saniyede eklenen hiz (px/s). Ust sinir yok: oyun hep hizlanir.")]
    [SerializeField] private float acceleration = 12f;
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
    [Tooltip("Lazerin genisligi, iki serit arasi mesafeye oranla.")]
    [SerializeField] private float barrierWidth = 0.84f;
    [Tooltip("Bu saniyelerde bir serit eklenir: 3 -> 4 -> 5 -> 6.")]
    [SerializeField] private float[] laneTimes = { 45f, 120f, 210f };
    [Tooltip("Serit eklenmeden once bu kadar saniye lazer gelmez (nefes payi).")]
    [SerializeField] private float laneBreather = 2.5f;

    [Header("Renkler")]
    [SerializeField] private Color sparkColor = new Color(1f, 0.82f, 0.25f);
    [SerializeField] private Color hitColor = new Color(1f, 0.31f, 0.6f);
    [SerializeField] private Color mintColor = new Color(0.18f, 0.95f, 0.82f);
    [SerializeField] private Color magnetColor = new Color(0.61f, 0.48f, 1f);
    [SerializeField] private Color streakColor = new Color(0.96f, 0.97f, 1f, 0.12f);

    private const float ClickDelay = 0.2f;
    private const float WarningInset = 34f;

    private readonly List<TrackItem> items = new List<TrackItem>();
    private readonly List<RectTransform> streaks = new List<RectTransform>();
    private readonly List<int> lastFree = new List<int>();
    private State state;
    private int score;
    private int sparks;
    private int combo;
    private int lives;
    private float elapsed;
    private float speed;
    private float timeFactor = 1f;
    private float distanceToNextRow;
    private float distanceToNextStreak;
    private float magnetLeft;
    private float nextSpeedUpAt;
    private float lastLaneChangeAt = -99f;
    private int nextLaneStep;
    private bool isLeaving;

    public static int BestScore => PlayerData.BestScore;

    private void Start()
    {
        Time.timeScale = 1f;
        lives = startLives;
        speed = 0f;
        distanceToNextRow = 300f;
        nextSpeedUpAt = speedUpEvery;

        foreach (RectTransform template in new[] { sparkTemplate, barrierTemplate, warningTemplate, shieldTemplate, magnetTemplate })
            if (template != null) template.gameObject.SetActive(false);
        if (pausePanel != null) pausePanel.HideInstant();
        if (settingsPanel != null) settingsPanel.HideInstant();
        if (resultPanel != null) resultPanel.HideInstant();
        if (bannerText != null) bannerText.alpha = 0f;
        if (countdownText != null) countdownText.alpha = 0f;
        if (hintGroup != null) hintGroup.alpha = 0f;

        hud.SetScore(0, false);
        hud.SetSparks(0, false);
        hud.SetTime(0f);
        hud.FadeIn(0.4f);

        lanes.Build(1);
        player.SetLane(0);
        StartIntro();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) OnEscape();

        if (state == State.Paused || state == State.Over) return;

        float dt = Time.deltaTime * timeFactor;
        MoveStreaks(dt);
        if (state != State.Playing) return;

        elapsed += dt;
        speed = startSpeed + acceleration * elapsed;
        hud.SetTime(elapsed);

        if (nextLaneStep < laneTimes.Length && elapsed >= laneTimes[nextLaneStep])
        {
            nextLaneStep++;
            AddLane();
        }

        if (elapsed >= nextSpeedUpAt)
        {
            nextSpeedUpAt += speedUpEvery;
            if (elapsed - lastLaneChangeAt > 2f) PlaySpeedUp();
        }

        if (magnetLeft > 0f)
        {
            magnetLeft -= dt;
            hud.SetMagnet(Mathf.Max(0f, magnetLeft / magnetDuration));
            if (magnetLeft <= 0f) player.SetMagnet(false);
        }

        // Hiz artinca satirlar biraz aralanir, yine de tepki suresi hep kisalir.
        distanceToNextRow -= speed * dt;
        if (distanceToNextRow <= 0f)
        {
            SpawnRow();
            distanceToNextRow += rowGap * Mathf.Sqrt(speed / startSpeed);
        }

        MoveItems(dt);
    }

    // ------------------------------------------------------------ GIRIS + SAYIM

    // Menuden gelindiyse top zaten cizginin ustune dusmustur (MainMenuController).
    // Restart'ta ise top yukaridan cizgiye duser. Sonra pist akmaya baslar ve sayim gelir.
    private void StartIntro()
    {
        state = State.Intro;
        player.InputEnabled = false;

        float delay = 0.3f;
        if (!MainMenuController.ConsumeHandoff())
        {
            delay = 0.7f;
            player.Drop(900f, 0.45f, OnPlayerLanded);
        }

        DOTween.To(() => speed, value => speed = value, startSpeed, 1.2f)
            .SetDelay(delay * 0.5f)
            .SetEase(Ease.InQuad)
            .SetLink(gameObject);
        DOVirtual.DelayedCall(delay, StartCountdown).SetLink(gameObject);
    }

    private void OnPlayerLanded()
    {
        AudioManager.Play(Sfx.Land);
        UIBurst.Spawn(fxLayer, player.Position, burstSprite, mintColor, 10, 140f);
    }

    // Juice: "Kaydir" ipucu belirir, 3-2-1-GO! buyukten kuculerek gelir.
    // GO aninda tek cizgi uce ayrilir ve oyun baslar.
    private void StartCountdown()
    {
        player.InputEnabled = true; // tek seritte denemek serbest: top kenara carpip titrer
        if (hintGroup != null)
            DOTween.To(() => hintGroup.alpha, value => hintGroup.alpha = value, 1f, 0.3f).SetLink(hintGroup.gameObject);

        Sequence sequence = DOTween.Sequence().SetLink(gameObject);
        string[] steps = { "3", "2", "1", "GO!" };
        for (int i = 0; i < steps.Length; i++)
        {
            string label = steps[i];
            bool isGo = i == steps.Length - 1;
            sequence.AppendCallback(() => ShowCountdownStep(label, isGo));
            if (isGo) sequence.AppendCallback(SplitLanes);
            sequence.AppendInterval(isGo ? 0.45f : 0.7f);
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
        lanes.SplitFromCenter(3, 0.45f);
        player.SetLane(1);
        AudioManager.Play(Sfx.NewLane, 1.15f, 0.5f);
        ResetLastFree();
        state = State.Playing;
    }

    // ------------------------------------------------------------ SERITLER

    // Juice: "NEW LANE!" yazisi, kisa agir cekim, yeni cizgi yukaridan asagi cizilir,
    // diger seritler (ve uzerlerindeki her sey) kayip yer acar, ozel bir ses calar.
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
        ShowBanner("NEW LANE!", sparkColor);

        DOTween.Kill(this);
        DOTween.Sequence()
            .Append(DOTween.To(() => timeFactor, value => timeFactor = value, 0.35f, 0.12f))
            .AppendInterval(0.45f)
            .Append(DOTween.To(() => timeFactor, value => timeFactor = value, 1f, 0.5f).SetEase(Ease.InQuad))
            .SetTarget(this)
            .SetLink(gameObject);
    }

    // Serit eklenmeden hemen once ve hemen sonra lazer gelmez.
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
        if (elapsed > powerUpAfter && Random.value < powerUpChance)
        {
            bool canShield = !player.HasShield && !HasItemOfKind(Kind.Shield);
            bool canMagnet = magnetLeft <= 0f && !HasItemOfKind(Kind.Magnet);
            if (canShield && (!canMagnet || Random.value < 0.5f)) Spawn(Kind.Shield, free[slot++]);
            else if (canMagnet) Spawn(Kind.Magnet, free[slot++]);
        }

        if (slot < free.Count && Random.value < sparkChance) Spawn(Kind.Spark, free[slot++]);
        // Genis pistte bazen ikinci bir kivilcim gelir.
        if (count >= 5 && slot < free.Count && Random.value < 0.35f) Spawn(Kind.Spark, free[slot]);
    }

    // Kural: 3 seritte en az 1, 4+ seritte en az 2 cikis kalir. Zamanla daha cok lazer gelir.
    private List<int> PickBarrierLanes(int count)
    {
        int minFree = count >= 4 ? 2 : 1;
        int maxBarriers = count - minFree;
        int wanted = 1;
        float extraChance = Mathf.Min(0.55f, 0.1f + elapsed / 150f);
        if (elapsed > 8f)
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
            Kind.Barrier => barrierTemplate,
            Kind.Shield => shieldTemplate,
            _ => magnetTemplate
        };
        if (template == null) return;

        float top = track.rect.height;
        RectTransform rect = Instantiate(template, track);
        rect.gameObject.SetActive(true);
        rect.anchoredPosition = new Vector2(lanes.X(lane), top + spawnAbove);
        var item = new TrackItem { Rect = rect, Lane = lane, Kind = kind };

        if (kind == Kind.Barrier)
        {
            rect.sizeDelta = new Vector2(lanes.Spacing * barrierWidth, rect.sizeDelta.y);
            item.Warning = SpawnWarning(lanes.X(lane), top);
        }
        items.Add(item);
    }

    // Juice: lazer ekrana girmeden once seridin tepesinde pembe "!" belirir ve nabiz gibi atar.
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
            .OnComplete(() => warning.DOScale(1.2f, 0.14f).SetLoops(-1, LoopType.Yoyo).SetLink(warning.gameObject));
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

        for (int i = items.Count - 1; i >= 0; i--)
        {
            TrackItem item = items[i];
            Vector2 position = item.Rect.anchoredPosition;
            position.x = lanes.X(item.Lane);
            position.y -= speed * dt;
            item.Rect.anchoredPosition = position;
            float dy = position.y - playerY;

            if (item.Kind == Kind.Barrier)
            {
                item.Rect.sizeDelta = new Vector2(lanes.Spacing * barrierWidth, item.Rect.sizeDelta.y);
                if (item.Warning != null)
                {
                    if (position.y > top - 20f) item.Warning.anchoredPosition = new Vector2(position.x, top - WarningInset);
                    else RemoveWarning(item);
                }
            }

            if (item.Kind == Kind.Spark && magnetOn && !item.Missed && dy > -40f && dy < magnetRange && item.Lane != player.Lane)
            {
                items.RemoveAt(i);
                CollectSpark(item, true);
                continue;
            }

            if (item.Lane == player.Lane && !item.Missed)
            {
                float range = item.Kind == Kind.Barrier ? barrierHitRange : pickupHitRange;
                if (Mathf.Abs(dy) < range)
                {
                    if (item.Kind == Kind.Barrier)
                    {
                        if (!player.IsInvulnerable)
                        {
                            items.RemoveAt(i);
                            HitBarrier(item);
                            if (state != State.Playing) return;
                        }
                    }
                    else
                    {
                        items.RemoveAt(i);
                        if (item.Kind == Kind.Spark) CollectSpark(item, false);
                        else CollectPowerUp(item);
                    }
                    continue;
                }
            }

            // Kivilcim kacirildi: kombo sifirlanir.
            if (item.Kind == Kind.Spark && !item.Missed && dy < -pickupHitRange)
            {
                item.Missed = true;
                combo = 0;
                hud.SetCombo(1);
            }

            if (position.y < -150f)
            {
                items.RemoveAt(i);
                RemoveWarning(item);
                Destroy(item.Rect.gameObject);
            }
        }
    }

    // Juice: hiz cizgileri. Pistte asagi akan soluk cizgiler; hiz arttikca uzar, hiz hissi verir.
    private void MoveStreaks(float dt)
    {
        if (streakLayer == null || speed <= 0f) return;

        float top = streakLayer.rect.height;
        distanceToNextStreak -= speed * dt;
        if (distanceToNextStreak <= 0f)
        {
            distanceToNextStreak = Random.Range(70f, 170f);
            SpawnStreak(top);
        }

        float length = 40f + speed * 0.06f;
        for (int i = streaks.Count - 1; i >= 0; i--)
        {
            RectTransform streak = streaks[i];
            streak.anchoredPosition += Vector2.down * (speed * 1.15f * dt);
            streak.sizeDelta = new Vector2(streak.sizeDelta.x, length);
            if (streak.anchoredPosition.y < -length)
            {
                streaks.RemoveAt(i);
                Destroy(streak.gameObject);
            }
        }
    }

    private void SpawnStreak(float top)
    {
        var go = new GameObject("Streak", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(streakLayer, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(Random.Range(-520f, 520f), top);
        rect.sizeDelta = new Vector2(Random.Range(3f, 5f), 40f);
        var image = go.GetComponent<Image>();
        image.sprite = burstSprite;
        image.color = new Color(streakColor.r, streakColor.g, streakColor.b, streakColor.a * Random.Range(0.5f, 1.2f));
        image.raycastTarget = false;
        streaks.Add(rect);
    }

    private int Multiplier => Mathf.Min(maxMultiplier, 1 + combo / sparksPerMultiplier);

    // Juice: kivilcim patlar (parcaciklar), kivilcim sayaci punch + altin flas yapar, kombo artarken ses incelir.
    private void CollectSpark(TrackItem item, bool pulledByMagnet)
    {
        combo++;
        sparks++;
        int multiplier = Multiplier;
        score += multiplier;
        hud.SetScore(score, true);
        hud.SetSparks(sparks, true);
        hud.SetCombo(multiplier);
        AudioManager.Play(Sfx.Spark, 1f + (multiplier - 1) * 0.08f, 0.8f);

        RectTransform rect = item.Rect;
        if (pulledByMagnet)
        {
            // Miknatis: kivilcim topa dogru ucar, varinca patlar.
            DOTween.To(() => rect.anchoredPosition, value => rect.anchoredPosition = value, player.Position, 0.18f)
                .SetEase(Ease.InQuad)
                .SetLink(rect.gameObject)
                .OnComplete(() =>
                {
                    UIBurst.Spawn(fxLayer, rect.anchoredPosition, burstSprite, sparkColor, 8, 120f);
                    Destroy(rect.gameObject);
                });
            return;
        }

        UIBurst.Spawn(fxLayer, rect.anchoredPosition, burstSprite, sparkColor, 10, 150f);
        rect.DOScale(1.8f, 0.15f)
            .SetEase(Ease.OutQuad)
            .SetLink(rect.gameObject)
            .OnComplete(() => Destroy(rect.gameObject));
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
            hud.SetMagnet(1f);
        }
        Destroy(item.Rect.gameObject);
    }

    // Juice: lazer ortadan coker ve pembe kivilcimlara dagilir, pist sarsilir, top yanip soner,
    // kalp sallanip soner. Kalkan varsa can gitmez, kalkan kirilir.
    private void HitBarrier(TrackItem item)
    {
        RemoveWarning(item);
        RectTransform rect = item.Rect;
        UIBurst.Spawn(fxLayer, rect.anchoredPosition, burstSprite, hitColor, 10, 160f);
        rect.DOScaleX(0f, 0.18f)
            .SetEase(Ease.InBack)
            .SetLink(rect.gameObject)
            .OnComplete(() => Destroy(rect.gameObject));

        if (player.HasShield)
        {
            player.SetShield(false);
            AudioManager.Play(Sfx.ShieldBreak);
            UIBurst.Spawn(fxLayer, player.Position, burstSprite, mintColor, 14, 200f);
            return;
        }

        lives--;
        combo = 0;
        hud.SetCombo(1);
        hud.LoseHeart(lives);
        player.Hit();
        AudioManager.Play(Sfx.Hit);
        UIBurst.Spawn(fxLayer, player.Position, burstSprite, hitColor, 12, 180f);

        track.DOKill(true);
        track.DOShakePosition(0.3f, new Vector3(28f, 18f, 0f), 18).SetLink(track.gameObject);

        if (lives <= 0) EndGame();
    }

    // Juice: her hizlanmada seritler parlar, "SPEED UP!" yazisi gelir ve yukselen bir ses calar.
    private void PlaySpeedUp()
    {
        AudioManager.Play(Sfx.SpeedUp, 1f, 0.7f);
        ShowBanner("SPEED UP!", mintColor);
        lanes.Flash();
    }

    private void ShowBanner(string text, Color color)
    {
        if (bannerText == null) return;
        bannerText.text = text;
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

    private void OnEscape()
    {
        if (state == State.Playing) Pause();
        else if (state == State.Paused)
        {
            if (settingsPanel != null && settingsPanel.IsOpen) settingsPanel.Hide();
            else Resume();
        }
    }

    // ------------------------------------------------------------ OYUN SONU

    private void EndGame()
    {
        state = State.Over;
        player.InputEnabled = false;
        player.SetMagnet(false);
        hud.SetMagnet(0f);

        int previousBest = PlayerData.BestScore;
        bool newBest = score > previousBest;
        if (newBest) PlayerData.BestScore = score;
        int walletBefore = PlayerData.Sparks;
        PlayerData.AddSparks(sparks);

        resultTitle.text = "GAME OVER";
        resultTitle.color = hitColor;
        resultScore.text = "0";
        resultStats.text = "BEST " + Mathf.Max(previousBest, score) + "    TIME " + GameHud.FormatTime(elapsed);
        resultNewBest.gameObject.SetActive(newBest);
        SetSparkLine(0, walletBefore);

        // Carpmayi gorebilmek icin kisa bir bekleme.
        DOVirtual.DelayedCall(0.6f, () => ShowResult(newBest, walletBefore), true).SetLink(gameObject);
    }

    private void SetSparkLine(int earned, int walletBefore)
    {
        if (resultSparks != null) resultSparks.text = "+" + earned + "     TOTAL " + (walletBefore + earned);
    }

    // Juice: sonuc karti pop + fade ile gelir, skor ve kazanilan kivilcim sayarak artar,
    // rekor kirildiysa "NEW BEST!" nabiz gibi atar.
    private void ShowResult(bool newBest, int walletBefore)
    {
        AudioManager.Play(Sfx.GameOver);
        resultPanel.Open();

        int target = score;
        DOTween.To(() => 0, (int value) => resultScore.text = value.ToString(), target, Mathf.Clamp(target * 0.02f, 0.4f, 1.2f))
            .SetDelay(0.2f)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetLink(resultPanel.gameObject);

        int earned = sparks;
        DOTween.To(() => 0, (int value) => SetSparkLine(value, walletBefore), earned, Mathf.Clamp(earned * 0.03f, 0.3f, 1f))
            .SetDelay(0.5f)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetLink(resultPanel.gameObject);

        if (!newBest) return;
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
