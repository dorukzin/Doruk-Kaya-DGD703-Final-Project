using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ana menu. Ekranin ortasinda yatay kaydirilan 5 sayfa var, altta sekme cubugu:
//   LEADERBOARD | ADVENTURE | HOME (bolumler) | STORY | SHOP
// Ust cubuk: ayarlar, kivilcim kasasi, arkadaslar ve REGULAR / ADVENTURE mod secici
// (secici HOME ile ADVENTURE sayfasi arasinda gecis yapar, sayfa degisince kendisi de guncellenir).
// PLAY'e basinca menu dagilir, ortada top belirir, yan teller ortadaki tele cekilir ve top telin ustune duser.
// Game sahnesi tam bu goruntuyle (tek tel, altta top, ayni gitar) acildigi icin gecis kesintisiz gorunur.
public class MainMenuController : MonoBehaviour
{
    public const int PageLeaderboard = 0;
    public const int PageAdventure = 1;
    public const int PageHome = 2;
    public const int PageSoon = 3;   // HIKAYE
    public const int PageShop = 4;

    [Header("Sayfalar ve paneller")]
    [SerializeField] private MenuPager pager;
    [SerializeField] private LevelMap levelMap;
    [SerializeField] private FameRoadPanel fameRoad;
    [SerializeField] private StoreItems storeItems;
    [SerializeField] private LevelPopup levelPopup;
    [SerializeField] private LeaderboardPage leaderboard;
    [SerializeField] private ShopMenu shop;
    [SerializeField] private FriendsPanel friends;
    [SerializeField] private PanelAnimator settingsPanel;
    [SerializeField] private PanelAnimator noLivesPanel;
    [SerializeField] private MascotGuide guide;

    [Header("Ust cubuk")]
    [SerializeField] private TextMeshProUGUI walletText;
    [SerializeField] private RectTransform modeKnob;
    [SerializeField] private Image modeKnobImage;
    [SerializeField] private Sprite knobRegular;
    [SerializeField] private Sprite knobAdventure;
    [SerializeField] private TextMeshProUGUI regularLabel;
    [SerializeField] private TextMeshProUGUI adventureLabel;
    [SerializeField] private float knobRegularX = -110f;
    [SerializeField] private float knobAdventureX = 110f;
    [SerializeField] private GameObject friendBadge;
    [SerializeField] private TextMeshProUGUI friendBadgeText;

    [Header("HOME ve ADVENTURE")]
    [SerializeField] private TextMeshProUGUI levelButtonText;
    [SerializeField] private TextMeshProUGUI starsText;
    [SerializeField] private TextMeshProUGUI adventureBestText;
    [SerializeField] private TextMeshProUGUI adventureRankText;
    [SerializeField] private RectTransform adventureEmblem;

    [Header("Oyuna gecis")]
    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform navBar;
    [SerializeField] private CanvasGroup pagesGroup;
    [SerializeField] private LaneField lanes;
    [Tooltip("Gecis topu: ust-ortaya gore konumlu, normalde gizli.")]
    [SerializeField] private RectTransform orb;
    [SerializeField] private RectTransform fxLayer;
    [SerializeField] private Sprite burstSprite;
    [SerializeField] private Color landColor = new Color(0.18f, 0.95f, 0.82f);
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private string puzzleSceneName = "Puzzle";
    [Tooltip("Oyun sahnesinde topun ekranin altindan yuksekligi (Game sahnesindeki PlayerOrb ile ayni).")]
    [SerializeField] private float gameOrbY = 390f;

    // Menu dusus animasyonunu oynattiysa Game sahnesi ayni dususu tekrar oynatmaz.
    private static bool handoff;
    // Oyundan donunce hangi sayfa acilsin (ADVENTURE'dan donen ADVENTURE'a, bolumden donen HOME'a).
    private static int returnPage = PageHome;

    private bool isLeaving;
    private bool adventureMode;

    public static bool ConsumeHandoff()
    {
        bool value = handoff;
        handoff = false;
        return value;
    }

    private void Start()
    {
        Time.timeScale = 1f; // oyundan Pause ile donulduyse diye
        if (settingsPanel != null) settingsPanel.HideInstant();
        if (friends != null) friends.HideInstant();
        if (levelPopup != null) levelPopup.HideInstant();
        if (noLivesPanel != null) noLivesPanel.HideInstant();
        if (fameRoad != null) fameRoad.HideInstant();
        if (orb != null) orb.gameObject.SetActive(false);

        OnlineService.Changed += OnOnlineChanged;
        PlayerData.NotesChanged += OnNotesChanged;
        OnlineService.EnsureStarted();

        pager.JumpTo(returnPage);
        pager.PageChanged += OnPageChanged;
        SetModeToggle(returnPage == PageAdventure, false);

        if (walletText != null) walletText.text = PlayerData.Notes.ToString();
        UpdateHome();
        UpdateAdventure();
        UpdateFriendBadge();
        PlayIntro();
        DOVirtual.DelayedCall(0.7f, RunTour).SetLink(gameObject);
    }

    // ------------------------------------------------------------ ILK ACILIS TURU
    // Yeni oyuncu: ROKO kisaca selam verir, "SEVIYE 1'e dokun" der. Ilk iki bolum (kendi ogreticileriyle) oynanir,
    // 2. bolumden sonra oyuncu ana menuye doner ve ROKO oyunun tamamini TEK SEFERDE anlatir:
    // MACERA -> HIKAYE -> MAGAZA (100 nota hediye) -> SIRALAMA -> "Simdi oynamaya devam et, iyi oyunlar!".
    // Adimlar PlayerPrefs'te saklanir.
    private const string TourKey = "MenuTour2";
    private const string TourGiftKey = "MenuTourGift";
    private const int TourGift = 100;
    private const int TourPlaying = 1;
    private const int TourDone = 2;

    private static int TourStep
    {
        get
        {
            // Zaten oynamis oyuncu (eski kayit) zorunlu turu atlar, sekme anlatimlarini yine gorur.
            int fallback = PlayerData.IsLevelCleared(2) || PlayerData.BestScore > 0 ? TourDone
                : PlayerData.IsLevelCleared(1) ? TourPlaying : 0;
            return PlayerPrefs.GetInt(TourKey, fallback);
        }
        set
        {
            PlayerPrefs.SetInt(TourKey, value);
            PlayerPrefs.Save();
        }
    }

    // Bulmaca sahnesi sorar: tur bitmediyse 2. bolumden sonra "SONRAKI" ana menuye doner (tur orada devam eder).
    public static bool TourPending => TourStep < TourDone;

    private void RunTour()
    {
        if (guide == null || isLeaving) return;
        switch (TourStep)
        {
            case 0:
                TourGo(PageHome);
                guide.Play(MascotGuide.TabHome, ShowLevelTip);
                break;
            case TourPlaying:
                TourGo(PageHome);
                if (PlayerData.IsLevelCleared(2)) RunOverview();
                else ShowLevelTip();
                break;
            default:
                ShowTabGuide(pager.Page);
                break;
        }
    }

    // Tur bitene kadar ya da ROKO konusurken alt sekmeler ve sayfa kaydirma kilitli; sayfalari sadece tur degistirir.
    private bool NavLocked => !isLeaving && guide != null && (TourStep < TourDone || guide.IsShowing);
    private CanvasGroup navGroup;

    private void TourGo(int page)
    {
        if (isLeaving) return;
        pager.Locked = false;
        pager.GoTo(page);
        pager.Locked = NavLocked;
    }

    private void Update()
    {
        if (isLeaving) return;
        bool locked = NavLocked;
        pager.Locked = locked;
        if (navBar == null) return;
        if (navGroup == null)
        {
            navGroup = navBar.GetComponent<CanvasGroup>();
            if (navGroup == null) navGroup = navBar.gameObject.AddComponent<CanvasGroup>();
        }
        navGroup.interactable = !locked;
    }

    private void ShowLevelTip()
    {
        guide.ShowTip(Loc.F("Tap LEVEL {0} to play!", PlayerData.UnlockedLevel), true);
    }

    // Oyunun tamami tek seferde: her sayfaya gidilir, ROKO o sayfayi anlatir, sonra bir sonrakine gecilir.
    private void RunOverview()
    {
        guide.Play(MascotGuide.TourIntro, () =>
            TourPage(PageAdventure, MascotGuide.TabAdventure, () =>
            TourPage(PageSoon, MascotGuide.TabStory, () =>
            {
                if (PlayerPrefs.GetInt(TourGiftKey, 0) == 0)
                {
                    PlayerPrefs.SetInt(TourGiftKey, 1);
                    PlayerData.AddNotes(TourGift);
                    if (walletText != null) walletText.text = PlayerData.Notes.ToString();
                }
                TourPage(PageShop, MascotGuide.TabShop, () =>
                TourPage(PageLeaderboard, MascotGuide.TabLeaderboard, () =>
                TourPage(PageHome, MascotGuide.TourEnd, () =>
                {
                    TourStep = TourDone;
                    guide.ShowTip("Have fun!");
                    DOVirtual.DelayedCall(2f, () => guide.HideTip(null)).SetLink(gameObject);
                })));
            })));
    }

    private void TourPage(int page, string key, System.Action next)
    {
        if (isLeaving) return;
        TourGo(page);
        DOVirtual.DelayedCall(0.45f, () => guide.Play(key, next)).SetLink(gameObject);
    }

    private void ShowTabGuide(int page)
    {
        if (guide == null || guide.IsShowing || TourStep < TourDone) return;
        string key = page switch
        {
            PageHome => MascotGuide.TabHome,
            PageAdventure => MascotGuide.TabAdventure,
            PageShop => MascotGuide.TabShop,
            PageLeaderboard => MascotGuide.TabLeaderboard,
            PageSoon => MascotGuide.TabStory,
            _ => null,
        };
        if (MascotGuide.IsNew(key)) guide.Play(key, null);
    }

    private void OnDestroy()
    {
        OnlineService.Changed -= OnOnlineChanged;
        PlayerData.NotesChanged -= OnNotesChanged;
    }

    // Sandik / Sohret Yolu notasi: ust sayac hemen guncellenir (magazanin geri sayim animasyonu ustune yazar).
    private void OnNotesChanged()
    {
        if (this == null || walletText == null) return;
        walletText.text = PlayerData.Notes.ToString();
    }

    private void OnOnlineChanged()
    {
        if (this == null) return;
        UpdateFriendBadge();
        if (pager.Page == PageAdventure) UpdateAdventure();
    }

    // Juice: ust cubuk yukaridan, alt cubuk asagidan "yaylanarak" gelir; sayfalar belirir.
    private void PlayIntro()
    {
        if (topBar != null)
        {
            Vector2 target = topBar.anchoredPosition;
            topBar.anchoredPosition = target + new Vector2(0f, 260f);
            topBar.DOAnchorPos(target, 0.5f).SetEase(Ease.OutBack).SetDelay(0.05f).SetLink(topBar.gameObject);
        }
        if (navBar != null)
        {
            Vector2 target = navBar.anchoredPosition;
            navBar.anchoredPosition = target - new Vector2(0f, 320f);
            navBar.DOAnchorPos(target, 0.5f).SetEase(Ease.OutBack).SetDelay(0.12f).SetLink(navBar.gameObject);
        }
        if (pagesGroup != null)
        {
            CanvasGroup group = pagesGroup;
            group.alpha = 0f;
            DOTween.To(() => group.alpha, value => group.alpha = value, 1f, 0.35f).SetDelay(0.1f).SetLink(group.gameObject);
        }
    }

    // ------------------------------------------------------------ SAYFALAR

    // Sicak oda arka plani: magazada gitar onizlemesi gorunsun diye orada saydamlasir.
    [SerializeField] private CanvasGroup menuBackdrop;

    private void ShowBackdrop(bool visible, bool instant)
    {
        if (menuBackdrop == null) return;
        menuBackdrop.DOKill();
        float target = visible ? 1f : 0f;
        if (instant) menuBackdrop.alpha = target;
        else menuBackdrop.DOFade(target, 0.25f).SetUpdate(true).SetLink(menuBackdrop.gameObject);
    }

    private void OnPageChanged(int page)
    {
        ShowBackdrop(page != PageShop, false);
        if (page == PageAdventure) SetModeToggle(true, true);
        else if (page == PageHome) SetModeToggle(false, true);

        if (page == PageShop && shop != null) shop.Show();
        if (page == PageLeaderboard && leaderboard != null) leaderboard.Refresh();
        if (page == PageAdventure)
        {
            UpdateAdventure();
            PunchEmblem();
        }
        DOVirtual.DelayedCall(0.35f, () => { if (pager.Page == page) ShowTabGuide(page); }).SetLink(gameObject);
    }

    // Mod seciciye dokununca: REGULAR -> HOME (bolumler), ADVENTURE -> ADVENTURE sayfasi.
    public void SelectRegular()
    {
        if (isLeaving) return;
        pager.GoTo(PageHome);
        SetModeToggle(false, true);
    }

    public void SelectAdventure()
    {
        if (isLeaving) return;
        pager.GoTo(PageAdventure);
        SetModeToggle(true, true);
    }

    // Juice: secici dugmesi OutBack ile kayar ve rengi moda gore degisir (yesil REGULAR, altin ADVENTURE).
    private void SetModeToggle(bool adventure, bool animate)
    {
        if (modeKnob == null || (adventure == adventureMode && animate)) return;
        adventureMode = adventure;
        float x = adventure ? knobAdventureX : knobRegularX;
        modeKnob.DOKill();
        if (animate) modeKnob.DOAnchorPosX(x, 0.3f).SetEase(Ease.OutBack).SetLink(modeKnob.gameObject);
        else modeKnob.anchoredPosition = new Vector2(x, modeKnob.anchoredPosition.y);
        if (modeKnobImage != null) modeKnobImage.sprite = adventure ? knobAdventure : knobRegular;
        if (regularLabel != null) regularLabel.alpha = adventure ? 0.6f : 1f;
        if (adventureLabel != null) adventureLabel.alpha = adventure ? 1f : 0.6f;
    }

    private void UpdateHome()
    {
        int current = PlayerData.UnlockedLevel;
        if (levelButtonText != null) levelButtonText.text = Loc.F("LEVEL {0}", current);
        // 10.000 bolumde "x / 30000" anlamsiz: sadece toplanan yildiz.
        if (starsText != null) starsText.text = PlayerData.TotalStars.ToString();
    }

    private async void UpdateAdventure()
    {
        if (adventureBestText != null) adventureBestText.text = PlayerData.BestScore.ToString();
        if (adventureRankText == null) return;
        if (!OnlineService.IsSignedIn)
        {
            adventureRankText.text = OnlineService.State == OnlineState.Connecting ? "..." : Loc.T("OFFLINE");
            return;
        }
        BoardRow me = await OnlineService.GetMyRowAsync();
        if (this == null || adventureRankText == null) return;
        adventureRankText.text = me != null ? "#" + me.Rank : "-";
    }

    private void PunchEmblem()
    {
        if (adventureEmblem == null) return;
        adventureEmblem.DOKill(true);
        adventureEmblem.localScale = Vector3.one;
        adventureEmblem.DOPunchScale(Vector3.one * 0.15f, 0.4f, 6, 0.7f).SetLink(adventureEmblem.gameObject);
    }

    // Gelen arkadaslik istegi varsa arkadas butonunda kirmizi sayi.
    private void UpdateFriendBadge()
    {
        if (friendBadge == null) return;
        int count = OnlineService.Requests.Count;
        bool show = count > 0;
        if (show && !friendBadge.activeSelf)
        {
            friendBadge.transform.localScale = Vector3.zero;
            friendBadge.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetLink(friendBadge);
        }
        friendBadge.SetActive(show);
        if (friendBadgeText != null) friendBadgeText.text = count.ToString();
    }

    // ------------------------------------------------------------ BUTONLAR

    // HOME'daki buyuk LEVEL butonu: siradaki bolumun kartini acar.
    public void OpenCurrentLevel()
    {
        if (isLeaving || levelMap == null) return;
        levelMap.OpenCurrent();
    }

    public void PlayAdventure()
    {
        if (!CanLeave()) return;
        GameSession.StartAdventure();
        returnPage = PageAdventure;
        PlayTransition();
    }

    public void PlayLevel(int level)
    {
        if (isLeaving) return;
        if (!Lives.CanPlay)
        {
            AudioManager.Play(Sfx.Deny);
            if (noLivesPanel != null) noLivesPanel.Open();
            return;
        }
        if (!CanLeave()) return;
        if (TourStep == 0) TourStep = TourPlaying;
        GameSession.StartLevel(level);
        returnPage = PageHome;
        PlayTransition();
    }

    // "Can yok" panelindeki MAGAZA: magazanin CANLAR sekmesini acar.
    public void OpenLivesShop()
    {
        if (noLivesPanel != null) noLivesPanel.Hide();
        if (shop != null) shop.ShowTab(ShopMenu.TabLives);
        pager.GoTo(PageShop);
    }

    // Ana ekrandaki SOHRET YOLU baloncugu.
    public void OpenFameRoad()
    {
        if (fameRoad != null) fameRoad.Open();
    }

    // Plak sayacina dokununca: magazanin MAGAZA sekmesi, en ustte plak paketleri.
    public void OpenPlateShop()
    {
        if (fameRoad != null && fameRoad.IsOpen) fameRoad.Close();
        if (shop != null) shop.ShowTab(ShopMenu.TabLives);
        if (storeItems != null) storeItems.ScrollToTop();
        pager.GoTo(PageShop);
    }

    public void CloseNoLives()
    {
        if (noLivesPanel != null) noLivesPanel.Hide();
    }

    public void OpenFriends()
    {
        if (friends != null && !isLeaving) friends.Open();
    }

    // Settings paneli: fade in + pop ile acilir, daha hizli kapanir (PanelAnimator).
    public void OpenSettings()
    {
        if (settingsPanel != null && !isLeaving) settingsPanel.Open();
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.Hide();
    }

    public void Quit()
    {
        if (isLeaving) return;
        isLeaving = true;
        DOVirtual.DelayedCall(0.25f, QuitGame, true);
    }

    private void QuitGame()
    {
        Debug.Log("Quit");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private bool CanLeave()
    {
        if (isLeaving) return false;
        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogWarning("Play: '" + gameSceneName + "' sahnesi Build Profiles listesinde yok.");
            return false;
        }
        isLeaving = true;
        return true;
    }

    // ------------------------------------------------------------ OYUNA GECIS

    private void PlayTransition()
    {
        pager.Locked = true;
        if (levelMap != null) levelMap.HideMarker();

        // Ust cubuk yukari, alt cubuk asagi kacar; sayfalar soner.
        if (topBar != null) topBar.DOAnchorPosY(topBar.anchoredPosition.y + 320f, 0.4f).SetEase(Ease.InBack).SetLink(topBar.gameObject);
        if (navBar != null) navBar.DOAnchorPosY(navBar.anchoredPosition.y - 380f, 0.4f).SetEase(Ease.InBack).SetLink(navBar.gameObject);
        if (pagesGroup != null)
        {
            CanvasGroup group = pagesGroup;
            group.blocksRaycasts = false;
            DOTween.To(() => group.alpha, value => group.alpha = value, 0f, 0.3f).SetLink(group.gameObject);
        }

        if (lanes != null) lanes.MergeToCenter(0.4f);
        DropOrb();
    }

    private void SetOrbY(float y)
    {
        orb.anchoredPosition = new Vector2(orb.anchoredPosition.x, y);
    }

    // Juice: top ortada "pop" ederek belirir, kucuk bir ziplayisla yukari cikar,
    // sonra hizlanarak telin ustune duser ve ezilir.
    private void DropOrb()
    {
        if (orb == null)
        {
            DOVirtual.DelayedCall(0.6f, LoadGame).SetLink(gameObject);
            return;
        }

        float canvasHeight = ((RectTransform)orb.parent).rect.height;
        float startY = -canvasHeight * 0.5f + 120f;
        float groundY = -(canvasHeight - gameOrbY); // top ust-ortaya gore konumlu
        orb.gameObject.SetActive(true);
        orb.anchoredPosition = new Vector2(0f, startY);
        orb.localScale = Vector3.zero;

        AudioManager.Play(Sfx.Hop, lanes != null ? lanes.Pitch(lanes.Count / 2) : 1f, 0.6f);
        DOTween.Sequence()
            .Append(orb.DOScale(1f, 0.25f).SetEase(Ease.OutBack))
            .Append(DOTween.To(() => orb.anchoredPosition.y, SetOrbY, startY + 150f, 0.22f).SetEase(Ease.OutQuad))
            .Append(DOTween.To(() => orb.anchoredPosition.y, SetOrbY, groundY, 0.42f).SetEase(Ease.InQuad))
            .AppendCallback(Land)
            .AppendInterval(0.35f)
            .AppendCallback(LoadGame)
            .SetLink(gameObject);
    }

    private void Land()
    {
        AudioManager.Play(Sfx.Land);
        if (lanes != null) lanes.Pluck(lanes.Count / 2, 16f);
        orb.DOPunchScale(new Vector3(0.45f, -0.35f, 0f), 0.35f, 6, 0.7f).SetLink(orb.gameObject);
        UIBurst.Spawn(fxLayer, new Vector2(orb.anchoredPosition.x, gameOrbY), burstSprite, landColor, 10, 140f);
    }

    private void LoadGame()
    {
        handoff = true;
        SceneManager.LoadScene(GameSession.Mode == GameMode.Regular ? puzzleSceneName : gameSceneName);
    }
}
