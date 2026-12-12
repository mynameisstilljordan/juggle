using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using Juggle;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>
/// Ads, consent, and the Remove Ads purchase in one place. Creates itself at startup
/// and lives across scenes.
///
/// Flow: Google's consent form (UMP) runs first and shows only where the law
/// requires it (EEA, UK, Switzerland). Ads load once consent allows. Interstitials
/// show between games unless Remove Ads was bought. Rewarded ads are always opt-in.
/// </summary>
public class Monetization : MonoBehaviour
{
    // Editor and development builds use Google's public test units, so testing can
    // never count as invalid clicks on the real account.
    static bool UseTestAds => Application.isEditor || Debug.isDebugBuild;
    static string InterstitialUnitId => UseTestAds ? "ca-app-pub-3940256099942544/1033173712" : "ca-app-pub-8559921247440230/9308502121";
    static string RewardedUnitId => UseTestAds ? "ca-app-pub-3940256099942544/5224354917" : "ca-app-pub-8559921247440230/7349672751";

    /// <summary>Must match the in-app product ID created in Google Play Console.</summary>
    public const string RemoveAdsProductId = "remove_ads";
    public const string PrivacyPolicyUrl = "https://moonvibe.io/privacy";

    const string AdsRemovedKey = "adsRemoved";
    const int GamesPerInterstitial = 2;
    const float MaxRetryDelay = 64f;

    public static Monetization Instance { get; private set; }

    /// <summary>Raised on the main thread whenever ad, store, or consent state changes.</summary>
    public static event Action Changed;

    public bool AdsRemoved => PlayerPrefs.GetInt(AdsRemovedKey, 0) == 1;
    public bool RewardedReady => _rewarded != null && _rewarded.CanShowAd();
    public bool CanBuyRemoveAds => !AdsRemoved && _removeAdsProduct != null && _removeAdsProduct.availableToPurchase;
    public string RemoveAdsPrice => _removeAdsProduct?.metadata?.localizedPriceString;
    public bool PrivacyOptionsRequired =>
        ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

    readonly ConcurrentQueue<Action> _mainThread = new ConcurrentQueue<Action>();
    bool _adsStarted;
    int _gamesSinceInterstitial;
    int _interstitialFailures, _rewardedFailures;
    InterstitialAd _interstitial;
    RewardedAd _rewarded;
    StoreController _store;
    Product _removeAdsProduct;
    bool _connecting;   // one store connection attempt at a time
    bool _buying;       // the player pressed Remove Ads and is waiting on something

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var host = new GameObject(nameof(Monetization));
        DontDestroyOnLoad(host);
        Instance = host.AddComponent<Monetization>();
    }

    void Start()
    {
        GatherConsent();
        OpenStore();
    }

    void Update()
    {
        while (_mainThread.TryDequeue(out Action action)) action();
    }

    void RunOnMainThread(Action action) => _mainThread.Enqueue(action);
    void NotifyChanged() => Changed?.Invoke();

    // ---------------------------------------------------------------- consent

    void GatherConsent()
    {
        // Consent from an earlier session lets ads start loading while the update runs.
        if (ConsentInformation.CanRequestAds()) StartAds();

        ConsentInformation.Update(new ConsentRequestParameters(), updateError => RunOnMainThread(() =>
        {
            if (updateError != null) Debug.LogWarning("Consent info update failed: " + updateError.Message);

            ConsentForm.LoadAndShowConsentFormIfRequired(formError => RunOnMainThread(() =>
            {
                if (formError != null) Debug.LogWarning("Consent form failed: " + formError.Message);
                if (ConsentInformation.CanRequestAds()) StartAds();
                NotifyChanged();
            }));
        }));
    }

    /// <summary>
    /// The privacy button: reopens Google's consent choices where they apply,
    /// otherwise opens the privacy policy.
    /// </summary>
    public void OpenPrivacy()
    {
        if (!PrivacyOptionsRequired)
        {
            Application.OpenURL(PrivacyPolicyUrl);
            return;
        }

        ConsentForm.ShowPrivacyOptionsForm(error => RunOnMainThread(() =>
        {
            if (error != null) Debug.LogWarning("Privacy options form failed: " + error.Message);
            if (ConsentInformation.CanRequestAds()) StartAds();
            NotifyChanged();
        }));
    }

    // ---------------------------------------------------------------- ads

    void StartAds()
    {
        if (_adsStarted) return;
        _adsStarted = true;
        MobileAds.Initialize(_ => RunOnMainThread(() =>
        {
            LoadRewarded();
            LoadInterstitial();
        }));
    }

    /// <summary>Call once per finished game.</summary>
    public void RecordGamePlayed() => _gamesSinceInterstitial++;

    /// <summary>True while a full-screen ad covers the game.</summary>
    public bool ShowingAd { get; private set; }

    /// <summary>
    /// Shows an interstitial if one is due, loaded, and ads aren't removed.
    /// <paramref name="then"/> runs once the ad closes, or straight away if none shows.
    /// </summary>
    public void ShowInterstitialIfDue(Action then = null)
    {
        if (AdsRemoved || _gamesSinceInterstitial < GamesPerInterstitial
            || _interstitial == null || !_interstitial.CanShowAd())
        {
            then?.Invoke();
            return;
        }
        _gamesSinceInterstitial = 0;
        _afterInterstitial = then;
        ShowingAd = true;
        _interstitial.Show();
    }

    Action _afterInterstitial;

    void LoadInterstitial()
    {
        if (AdsRemoved || _interstitial != null) return;
        InterstitialAd.Load(InterstitialUnitId, new AdRequest(), (ad, error) => RunOnMainThread(() =>
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning("Interstitial failed to load: " + error);
                StartCoroutine(RetryAfter(++_interstitialFailures, LoadInterstitial));
                return;
            }
            _interstitialFailures = 0;
            _interstitial = ad;
            ad.OnAdFullScreenContentClosed += () => RunOnMainThread(ReplaceInterstitial);
            ad.OnAdFullScreenContentFailed += _ => RunOnMainThread(ReplaceInterstitial);
        }));
    }

    void ReplaceInterstitial()
    {
        ShowingAd = false;
        var then = _afterInterstitial;
        _afterInterstitial = null;
        then?.Invoke();
        DestroyInterstitial();
        LoadInterstitial();
    }

    void DestroyInterstitial()
    {
        _interstitial?.Destroy();
        _interstitial = null;
    }

    /// <summary>Shows a rewarded ad. <paramref name="onRewarded"/> runs after it closes, only if it was watched.</summary>
    public void ShowRewarded(Action onRewarded, Action onNotRewarded = null)
    {
        if (!RewardedReady) { onNotRewarded?.Invoke(); return; }

        RewardedAd ad = _rewarded;
        _rewarded = null;
        bool earned = false;
        ShowingAd = true;

        void Finish()
        {
            ShowingAd = false;
            ad.Destroy();
            if (earned)
            {
                _gamesSinceInterstitial = 0; // they just watched one; don't follow it with another
                onRewarded?.Invoke();
            }
            else onNotRewarded?.Invoke();
            LoadRewarded();
            NotifyChanged();
        }

        ad.OnAdFullScreenContentClosed += () => RunOnMainThread(Finish);
        ad.OnAdFullScreenContentFailed += _ => RunOnMainThread(Finish);
        ad.Show(_ => RunOnMainThread(() => earned = true));
    }

    void LoadRewarded()
    {
        if (_rewarded != null) return;
        RewardedAd.Load(RewardedUnitId, new AdRequest(), (ad, error) => RunOnMainThread(() =>
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning("Rewarded ad failed to load: " + error);
                StartCoroutine(RetryAfter(++_rewardedFailures, LoadRewarded));
                return;
            }
            _rewardedFailures = 0;
            _rewarded = ad;
            NotifyChanged();
        }));
    }

    static IEnumerator RetryAfter(int failures, Action load)
    {
        yield return new WaitForSecondsRealtime(Mathf.Min(MaxRetryDelay, Mathf.Pow(2f, failures)));
        load();
    }

    // ---------------------------------------------------------------- store

    async void OpenStore()
    {
        _connecting = true;
        try
        {
            await UnityServices.InitializeAsync();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Unity Services failed to initialize: " + e.Message);
        }

        _store = UnityIAPServices.StoreController();
        _store.OnProductsFetched += OnProductsFetched;
        _store.OnProductsFetchFailed += failure => StoreFailed("Product fetch failed: " + failure.FailureReason);
        _store.OnPurchasesFetched += OnPurchasesFetched;
        _store.OnPurchasesFetchFailed += failure => Debug.LogWarning("Purchase fetch failed: " + failure.message);
        _store.OnPurchasePending += OnPurchasePending;
        _store.OnPurchaseConfirmed += _ => { };
        _store.OnPurchaseDeferred += _ =>
        {
            _buying = false;
            Toast.Show("PAYMENT PENDING");
        };
        _store.OnPurchaseFailed += failed =>
        {
            Debug.Log("Purchase not completed: " + failed.FailureReason + " " + failed.Details);
            if (_buying && failed.FailureReason != PurchaseFailureReason.UserCancelled) Toast.Show("PURCHASE DIDN'T GO THROUGH");
            _buying = false;
            NotifyChanged();
        };
        _store.OnStoreConnected += () => { };
        _store.OnStoreDisconnected += failure => StoreFailed("Store disconnected: " + failure.Message);

        ConnectStore();
    }

    async void ConnectStore()
    {
        _connecting = true;
        try
        {
            await _store.Connect();
        }
        catch (Exception e)
        {
            StoreFailed("Store connection failed: " + e.Message);
            return;
        }

        _store.FetchProducts(new List<ProductDefinition>
        {
            new ProductDefinition(RemoveAdsProductId, ProductType.NonConsumable)
        });
    }

    void StoreFailed(string why)
    {
        Debug.LogWarning(why);
        _connecting = false;
        if (_buying) Toast.Show("CAN'T REACH THE STORE");
        _buying = false;
    }

    void OnProductsFetched(List<Product> products)
    {
        _connecting = false;
        _removeAdsProduct = products.Find(p => p.definition?.id == RemoveAdsProductId);
        _store.FetchPurchases(); // restores Remove Ads on reinstall or a new device
        NotifyChanged();
        if (!_buying) return;
        if (CanBuyRemoveAds) _store.PurchaseProduct(_removeAdsProduct);
        else StoreFailed("Remove Ads isn't available in the store.");
    }

    void OnPurchasesFetched(Orders orders)
    {
        foreach (ConfirmedOrder order in orders.ConfirmedOrders)
            if (ContainsRemoveAds(order)) GrantRemoveAds();
        foreach (PendingOrder order in orders.PendingOrders)
            OnPurchasePending(order);
    }

    void OnPurchasePending(PendingOrder order)
    {
        if (ContainsRemoveAds(order)) GrantRemoveAds();
        _store.ConfirmPurchase(order);
    }

    /// <summary>Buys Remove Ads, connecting to the store first if that failed earlier.</summary>
    public void BuyRemoveAds()
    {
        if (AdsRemoved) return;
        _buying = true;
        if (CanBuyRemoveAds)
        {
            _store.PurchaseProduct(_removeAdsProduct);
            return;
        }
        Toast.Show("CONNECTING TO THE STORE");
        if (!_connecting && _store != null) ConnectStore();
    }

    static bool ContainsRemoveAds(Order order)
    {
        IReadOnlyList<CartItem> items = order?.CartOrdered?.Items();
        if (items == null) return false;
        foreach (CartItem item in items)
            if (item?.Product?.definition?.id == RemoveAdsProductId) return true;
        return false;
    }

    void GrantRemoveAds()
    {
        if (AdsRemoved) return;
        PlayerPrefs.SetInt(AdsRemovedKey, 1);
        PlayerPrefs.Save();
        DestroyInterstitial();
        if (_buying) Toast.Show("THANK YOU! ADS REMOVED");
        _buying = false;
        NotifyChanged();
    }
}
