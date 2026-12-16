using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

// Gercek magaza (Google Play / App Store) - Unity IAP 5.
// Akis: PurchaseProduct -> OnPurchasePending -> Store.Grant (kaydeder) -> ConfirmPurchase.
// Onaylanmayan odeme bir sonraki acilista tekrar gelir; Store.Grant islem numarasiyla ikinci kez vermez.
// Urun kimlikleri Play Console'da ayni olmali: plates_120, plates_350, plates_800, plates_2000, superstar_pass (hepsi tuketilebilir).
public class UnityIapBackend : MonoBehaviour, Store.IBackend
{
    private StoreController store;
    private bool fetched;
    private readonly Dictionary<string, Action<bool>> waiting = new Dictionary<string, Action<bool>>();
    private readonly Dictionary<string, string> prices = new Dictionary<string, string>();

    public bool Ready => store != null && fetched && store.GetConnectionState() == ConnectionState.Connected;

    private async void Start()
    {
        try
        {
            store = UnityIAPServices.StoreController();
            // Tum olaylar Connect'ten ONCE baglanir: bekleyen eski odemeler baglanir baglanmaz gelebilir.
            store.OnStoreDisconnected += OnDisconnected;
            store.OnProductsFetched += OnProductsFetched;
            store.OnProductsFetchFailed += OnProductsFetchFailed;
            store.OnPurchasePending += OnPurchasePending;
            store.OnPurchaseConfirmed += OnPurchaseConfirmed;
            store.OnPurchaseFailed += OnPurchaseFailed;
            store.OnPurchaseDeferred += OnPurchaseDeferred;
            store.OnPurchasesFetched += OnPurchasesFetched;
            store.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
            await store.Connect();

            var definitions = new List<ProductDefinition>();
            foreach (string id in Store.ProductIds) definitions.Add(new ProductDefinition(id, ProductType.Consumable));
            store.FetchProducts(definitions);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[IAP] setup failed: " + e.Message);
        }
    }

    private void OnDestroy()
    {
        if (store == null) return;
        store.OnStoreDisconnected -= OnDisconnected;
        store.OnProductsFetched -= OnProductsFetched;
        store.OnProductsFetchFailed -= OnProductsFetchFailed;
        store.OnPurchasePending -= OnPurchasePending;
        store.OnPurchaseConfirmed -= OnPurchaseConfirmed;
        store.OnPurchaseFailed -= OnPurchaseFailed;
        store.OnPurchaseDeferred -= OnPurchaseDeferred;
        store.OnPurchasesFetched -= OnPurchasesFetched;
        store.OnPurchasesFetchFailed -= OnPurchasesFetchFailed;
    }

    public void Buy(string productId, Action<bool> done)
    {
        Product product = Ready ? store.GetProductById(productId) : null;
        if (product == null || !product.availableToPurchase) { done?.Invoke(false); return; }
        waiting[productId] = done;
        store.PurchaseProduct(product);
    }

    public string PriceOf(string productId) => prices.TryGetValue(productId, out string p) ? p : null;

    private void OnProductsFetched(List<Product> products)
    {
        foreach (Product p in products)
            if (p?.definition != null && p.metadata != null) prices[p.definition.id] = p.metadata.localizedPriceString;
        fetched = true;
        // Onceki oturumda odenip onaylanmamis siparisler varsa OnPurchasePending ile yeniden gelir.
        store.FetchPurchases();
    }

    private void OnPurchasePending(PendingOrder order)
    {
        string tx = order.Info?.TransactionID;
        foreach (CartItem item in order.CartOrdered.Items())
        {
            string id = item.Product?.definition?.id;
            if (string.IsNullOrEmpty(id)) continue;
            Store.Grant(id, tx);   // once kaydet (PlayerPrefs.Save), sonra onayla
            Finish(id, true);
        }
        store.ConfirmPurchase(order);
    }

    private void OnPurchaseConfirmed(Order order)
    {
        // Onay basarisiz olsa da odul verildi; magaza tekrar gonderirse islem numarasi engeller.
        if (order is FailedOrder failed) Debug.LogWarning("[IAP] confirm failed: " + failed.FailureReason + " " + failed.Details);
    }

    private void OnPurchaseFailed(FailedOrder order)
    {
        Debug.Log("[IAP] purchase failed: " + order.FailureReason + " " + order.Details);
        foreach (CartItem item in order.CartOrdered.Items()) Finish(item.Product?.definition?.id, false);
    }

    // Ebeveyn onayi / bekleyen odeme: simdilik verilmez; onaylaninca OnPurchasePending ile gelir.
    private void OnPurchaseDeferred(DeferredOrder order)
    {
        foreach (CartItem item in order.CartOrdered.Items()) Finish(item.Product?.definition?.id, false);
    }

    private void OnPurchasesFetched(Orders orders) { }

    private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure) =>
        Debug.LogWarning("[IAP] purchases fetch failed: " + failure.FailureReason + " " + failure.Message);

    private void OnProductsFetchFailed(ProductFetchFailed failure) =>
        Debug.LogWarning("[IAP] products fetch failed: " + failure.FailureReason);

    private void OnDisconnected(StoreConnectionFailureDescription description)
    {
        Debug.LogWarning("[IAP] store disconnected: " + description.message);
        foreach (var done in waiting.Values) done?.Invoke(false);
        waiting.Clear();
    }

    private void Finish(string productId, bool ok)
    {
        if (string.IsNullOrEmpty(productId) || !waiting.TryGetValue(productId, out var done)) return;
        waiting.Remove(productId);
        done?.Invoke(ok);
    }
}
