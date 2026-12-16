using System;
using System.Collections.Generic;
using UnityEngine;

// TL ile satin alma katmani (plak paketleri, Superstar Yolu).
// Cihazda (Android/iOS) gercek magaza: Unity IAP (UnityIapBackend). Editorde TEST MAGAZASI: aninda verir.
// Odul verme burada tek yerde (Grant): magaza odemeyi uygulama kapaliyken de teslim edebilir,
// ayni islem numarasi iki kez gelirse ikinci kez verilmez.
public static class Store
{
    public interface IBackend
    {
        bool Ready { get; }
        // Satin almayi baslatir; sonuc (basarili / iptal / hata) done ile doner. Odulu Backend degil Store.Grant verir.
        void Buy(string productId, Action<bool> done);
        // Magazanin kendi yerel fiyat yazisi ("₺29,99"); bilinmiyorsa null.
        string PriceOf(string productId);
    }

    // Editor test magazasi: aninda basarili sayar ve odulu verir.
    private class TestBackend : IBackend
    {
        public bool Ready => Application.isEditor || Debug.isDebugBuild;

        public void Buy(string productId, Action<bool> done)
        {
            Debug.Log("[TEST STORE] purchase " + productId);
            if (!Ready) { done(false); return; }
            Grant(productId, "test_" + Guid.NewGuid().ToString("N"));
            done(true);
        }

        public string PriceOf(string productId) => null;
    }

    public static IBackend Backend = new TestBackend();

    public static bool Ready => Backend != null && Backend.Ready;

    public static bool IsTestStore => Backend is TestBackend;

    // Magazada satilan tum urunler (hepsi tuketilebilir: Superstar her sezon yeniden alinir).
    public static IEnumerable<string> ProductIds
    {
        get
        {
            foreach (var pack in GoldRules.PlatePacks) yield return pack.ProductId;
            yield return GoldRules.SuperstarProductId;
        }
    }

    // Cihazda gercek magazayi acar (editorde test magazasi kalir).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (Application.isEditor) return;
        if (Application.platform != RuntimePlatform.Android && Application.platform != RuntimePlatform.IPhonePlayer) return;
        var go = new GameObject("UnityIap");
        UnityEngine.Object.DontDestroyOnLoad(go);
        Backend = go.AddComponent<UnityIapBackend>();
    }

    public static string PriceText(string productId, string fallback)
    {
        string price = Backend?.PriceOf(productId);
        return string.IsNullOrEmpty(price) ? fallback : price;
    }

    // Odemesi alinan urunun odulu. Ayni islem numarasi ikinci kez gelirse false (verilmedi).
    public static bool Grant(string productId, string transactionId)
    {
        string key = "IapTx_" + transactionId;
        if (!string.IsNullOrEmpty(transactionId) && PlayerPrefs.GetInt(key, 0) == 1) return false;
        bool known = false;
        foreach (var pack in GoldRules.PlatePacks)
        {
            if (pack.ProductId != productId) continue;
            GoldWallet.Add(pack.Plates);
            known = true;
        }
        if (productId == GoldRules.SuperstarProductId)
        {
            if (Fame.HasSuperstar) GoldWallet.Add(GoldRules.SuperstarRefundPlates);
            else Fame.UnlockSuperstar();
            known = true;
        }
        if (!known) { Debug.LogWarning("[STORE] unknown product " + productId); return false; }
        if (!string.IsNullOrEmpty(transactionId)) PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
        Granted?.Invoke(productId);
        return true;
    }

    // Odul verildi (gec gelen odemeler dahil): acik ekranlar kendini yeniler.
    public static event Action<string> Granted;

    public static void BuyPlates(int packIndex, Action<bool> done)
    {
        if (packIndex < 0 || packIndex >= GoldRules.PlatePacks.Length || !Ready) { done?.Invoke(false); return; }
        Backend.Buy(GoldRules.PlatePacks[packIndex].ProductId, ok => done?.Invoke(ok));
    }

    public static void BuySuperstar(Action<bool> done)
    {
        if (Fame.HasSuperstar || !Ready) { done?.Invoke(false); return; }
        Backend.Buy(GoldRules.SuperstarProductId, ok => done?.Invoke(ok));
    }
}
