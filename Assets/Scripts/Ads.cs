using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

// Reklamlar (Google AdMob). Oyunun geri kalani sadece su uc cagriyi bilir:
//   Ads.ShowRewarded(done)     -> odullu reklam; done(true) = oyuncu sonuna kadar izledi
//   Ads.ShowInterstitial(done) -> gecis (zorunlu) reklami; done her durumda cagrilir
//   Ads.LevelCompleted()       -> bitirilen bolum sayaci (10'da bir zorunlu reklam)
// Telefonda (Android/iOS build) Google AdMob kullanilir (paket: com.google.ads.mobile, Packages/manifest.json).
// Editorde ve PC'de 3 saniyelik "TEST AD" ekrani gosterilir: akis ayni kalir.
// AdMob uygulama kimligi: Assets > Google Mobile Ads > Settings. Avrupa/Turkiye icin once Google onay formu (UMP) sorulur.
// Kurallar AdRules'ta (testli). Reklam sirasinda oyun ve ses durur.
public class Ads : MonoBehaviour
{
    // AdMob reklam birimleri (RIFF RUSH, Android). Development Build'de Google'in TEST birimleri kullanilir:
    // kendi gercek reklamina tiklamak hesabi riske atar. iOS uygulamasi AdMob'a eklenince iOS kimlikleri yazilacak.
#if UNITY_IOS
    private const string LiveRewardedId = "ca-app-pub-3940256099942544/1712485313";
    private const string LiveInterstitialId = "ca-app-pub-3940256099942544/4411468910";
    private const string TestRewardedId = "ca-app-pub-3940256099942544/1712485313";
    private const string TestInterstitialId = "ca-app-pub-3940256099942544/4411468910";
#else
    private const string LiveRewardedId = "ca-app-pub-7570658644327855/6692124052";
    private const string LiveInterstitialId = "ca-app-pub-7570658644327855/5379042385";
    private const string TestRewardedId = "ca-app-pub-3940256099942544/5224354917";
    private const string TestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
#endif
    private static string RewardedId => Debug.isDebugBuild ? TestRewardedId : LiveRewardedId;
    private static string InterstitialId => Debug.isDebugBuild ? TestInterstitialId : LiveInterstitialId;

    private const string LevelsKey = "AdLevelsSinceAd";
    private const string LifeDayKey = "AdLifeDay";
    private const string LifeUsedKey = "AdLifeUsed";

    private static Ads instance;
    public static bool Showing { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("Ads");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Ads>();
        instance.Init();
    }

    // ------------------------------------------------------------ SAYACLAR

    public static int LevelsSinceAd
    {
        get => PlayerPrefs.GetInt(LevelsKey, 0);
        private set { PlayerPrefs.SetInt(LevelsKey, value); PlayerPrefs.Save(); }
    }

    public static void LevelCompleted() => LevelsSinceAd = LevelsSinceAd + 1;
    public static bool InterstitialDue => AdRules.InterstitialDue(LevelsSinceAd);

    private static AdLifeState LifeState => new AdLifeState
    {
        DayTicks = long.TryParse(PlayerPrefs.GetString(LifeDayKey, "0"), out long d) ? d : 0,
        Used = PlayerPrefs.GetInt(LifeUsedKey, 0)
    };

    public static int LifeAdsLeft => AdRules.LifeAdsLeft(LifeState, DateTime.UtcNow);

    public static void UseLifeAd()
    {
        AdLifeState s = AdRules.UseLifeAd(LifeState, DateTime.UtcNow);
        PlayerPrefs.SetString(LifeDayKey, s.DayTicks.ToString());
        PlayerPrefs.SetInt(LifeUsedKey, s.Used);
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------ GOSTERIM

    public static void ShowRewarded(Action<bool> done)
    {
        if (instance == null || Showing) { done?.Invoke(false); return; }
        instance.Rewarded(done);
    }

    // Zorunlu reklam: sayac dolduysa gosterir ve sifirlar; dolmadiysa hemen devam eder.
    public static void ShowInterstitialIfDue(Action done)
    {
        if (instance == null || Showing || !InterstitialDue || VideoTour.Active) { done?.Invoke(); return; }
        LevelsSinceAd = 0;
        instance.Interstitial(done);
    }

    private float savedTimeScale = 1f;

    private void Begin()
    {
        Showing = true;
        savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    private void End()
    {
        Showing = false;
        Time.timeScale = savedTimeScale;
        AudioListener.pause = false;
    }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
    // ------------------------------------------------------------ ADMOB

    private RewardedAd rewarded;
    private InterstitialAd interstitial;

    private bool started;

    // Once onay (UMP) bilgisi guncellenir, gerekiyorsa form gosterilir; izin varsa reklamlar baslar.
    private void Init()
    {
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
        {
            if (updateError != null) { StartAds(); return; }
            ConsentForm.LoadAndShowConsentFormIfRequired(_ => StartAds());
        });
        StartAds(); // onceki oturumdan izin varsa beklemeden baslar
    }

    private void StartAds()
    {
        if (started || !ConsentInformation.CanRequestAds()) return;
        started = true;
        MobileAds.Initialize(_ => { LoadRewarded(); LoadInterstitial(); });
    }

    private void LoadRewarded()
    {
        rewarded?.Destroy();
        rewarded = null;
        RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null) { Invoke(nameof(LoadRewarded), 30f); return; }
            rewarded = ad;
        });
    }

    private void LoadInterstitial()
    {
        interstitial?.Destroy();
        interstitial = null;
        InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null) { Invoke(nameof(LoadInterstitial), 30f); return; }
            interstitial = ad;
        });
    }

    private void Rewarded(Action<bool> done)
    {
        if (rewarded == null || !rewarded.CanShowAd()) { done?.Invoke(false); LoadRewarded(); return; }
        bool earned = false;
        RewardedAd ad = rewarded;
        Begin();
        ad.OnAdFullScreenContentClosed += () => { End(); done?.Invoke(earned); LoadRewarded(); };
        ad.OnAdFullScreenContentFailed += _ => { End(); done?.Invoke(false); LoadRewarded(); };
        ad.Show(_ => earned = true);
    }

    private void Interstitial(Action done)
    {
        if (interstitial == null || !interstitial.CanShowAd()) { done?.Invoke(); LoadInterstitial(); return; }
        InterstitialAd ad = interstitial;
        Begin();
        ad.OnAdFullScreenContentClosed += () => { End(); done?.Invoke(); LoadInterstitial(); };
        ad.OnAdFullScreenContentFailed += _ => { End(); done?.Invoke(); LoadInterstitial(); };
        ad.Show();
    }
#else
    // ------------------------------------------------------------ TEST REKLAMI (SDK yokken)

    private const float FakeSeconds = 3f;

    private void Init() { }

    private void Rewarded(Action<bool> done) => StartCoroutine(FakeAd("REWARDED", r => done?.Invoke(r)));

    private void Interstitial(Action done) => StartCoroutine(FakeAd("INTERSTITIAL", _ => done?.Invoke()));

    private IEnumerator FakeAd(string kind, Action<bool> finish)
    {
        Begin();
        var canvasGo = new GameObject("TestAd", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(canvasGo);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);

        var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGo.transform, false);
        var bgRect = (RectTransform)bg.transform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = bgRect.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 1f);

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(bg.transform, false);
        var textRect = (RectTransform)textGo.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        var text = textGo.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 64;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;

        for (float left = FakeSeconds; left > 0f; left -= Time.unscaledDeltaTime)
        {
            text.text = "TEST AD (" + kind + ")\n\nGoogle AdMob will show here\n\n" + Mathf.CeilToInt(left);
            yield return null;
        }
        Destroy(canvasGo);
        End();
        finish(true);
    }
#endif
}
