// API stand-ins for compile-checking only (never shipped). Mirrors the public surface used by
// AdMobProvider.cs (Google Mobile Ads Unity plugin 9.x) and UnityIapProvider.cs (Unity IAP 5.x).
using System;
namespace GoogleMobileAds.Api
{
    public class InitializationStatus { }
    public class AdRequest { }
    public class AdError { public string GetMessage() => ""; }
    public class LoadAdError : AdError { }
    public class Reward { public string Type; public double Amount; }
    public enum AdPosition { Top, Bottom }
    public class AdSize { public static readonly AdSize Banner = new AdSize(); }
    public static class MobileAds
    {
        public static bool RaiseAdEventsOnUnityMainThread { get; set; }
        public static void Initialize(Action<InitializationStatus> done) { }
    }
    public class BannerView
    {
        public BannerView(string adUnitId, AdSize size, AdPosition position) { }
        public event Action OnBannerAdLoaded;
        public event Action<LoadAdError> OnBannerAdLoadFailed;
        public void LoadAd(AdRequest r) { }
        public void Show() { }
        public void Hide() { }
        public void Destroy() { }
    }
    public class InterstitialAd
    {
        public static void Load(string adUnitId, AdRequest request, Action<InterstitialAd, LoadAdError> done) { }
        public event Action OnAdFullScreenContentClosed;
        public event Action<AdError> OnAdFullScreenContentFailed;
        public bool CanShowAd() => true;
        public void Show() { }
        public void Destroy() { }
    }
    public class ServerSideVerificationOptions
    {
        public class Builder
        {
            public Builder SetUserId(string id) => this;
            public Builder SetCustomData(string data) => this;
            public ServerSideVerificationOptions Build() => new ServerSideVerificationOptions();
        }
    }
    public class RewardedAd
    {
        public static void Load(string adUnitId, AdRequest request, Action<RewardedAd, LoadAdError> done) { }
        public event Action OnAdFullScreenContentClosed;
        public event Action<AdError> OnAdFullScreenContentFailed;
        public bool CanShowAd() => true;
        public void SetServerSideVerificationOptions(ServerSideVerificationOptions o) { }
        public void Show(Action<Reward> userRewardEarned) { }
        public void Destroy() { }
    }
}
namespace UnityEngine.Purchasing
{
    // Unity IAP 5.x (StoreController API)
    public enum ProductType { Consumable, NonConsumable, Subscription }
    public enum PurchaseFailureReason { PurchasingUnavailable, ExistingPurchasePending, ProductUnavailable, SignatureInvalid, UserCancelled, PaymentDeclined, DuplicateTransaction, Unknown }
    public class ProductDefinition { public ProductDefinition(string id, ProductType type) { this.id = id; } public string id; }
    public class ProductMetadata { public string localizedPriceString; }
    public class Product { public ProductDefinition definition; public bool availableToPurchase; public ProductMetadata metadata; }
    public class CartItem { public Product Product { get; } }
    public interface ICart { System.Collections.Generic.IReadOnlyList<CartItem> Items(); }
    public interface IOrderInfo { string Receipt { get; } string TransactionID { get; } }
    public abstract class Order { public ICart CartOrdered { get; } public IOrderInfo Info { get; } }
    public class PendingOrder : Order { }
    public class FailedOrder : Order { public PurchaseFailureReason FailureReason { get; } public string Details { get; } }
    public class Orders { public System.Collections.Generic.IReadOnlyList<PendingOrder> PendingOrders { get; } }
    public class ProductFetchFailed { }
    public class StoreController
    {
        public event System.Action<System.Collections.Generic.List<Product>> OnProductsFetched;
        public event System.Action<ProductFetchFailed> OnProductsFetchFailed;
        public event System.Action<Orders> OnPurchasesFetched;
        public event System.Action<PendingOrder> OnPurchasePending;
        public event System.Action<FailedOrder> OnPurchaseFailed;
        public System.Threading.Tasks.Task Connect() => System.Threading.Tasks.Task.CompletedTask;
        public void FetchProducts(System.Collections.Generic.List<ProductDefinition> products) { }
        public void FetchPurchases() { }
        public void PurchaseProduct(Product product) { }
        public void ConfirmPurchase(PendingOrder order) { }
    }
    public static class UnityIAPServices { public static StoreController StoreController() => new StoreController(); }
}

namespace Unity.Notifications.Android
{
    // Mobile Notifications 2.x (stand-ins for the compile check)
    public enum Importance { None, Low, Default, High }
    public struct AndroidNotificationChannel { public AndroidNotificationChannel(string id, string name, string description, Importance importance) { } }
    public struct AndroidNotification { public AndroidNotification(string title, string text, System.DateTime fireTime) { } }
    public static class AndroidNotificationCenter
    {
        public static bool Initialize() => true;
        public static void RegisterNotificationChannel(AndroidNotificationChannel c) { }
        public static void SendNotificationWithExplicitID(AndroidNotification n, string channelId, int id) { }
        public static void CancelAllScheduledNotifications() { }
        public static void CancelAllDisplayedNotifications() { }
    }
    public class PermissionRequest { }
}

namespace Google.Play.Review
{
    public enum ReviewErrorCode { NoError, ErrorRequestingFlow, PlayStoreNotFound, ErrorLaunchingFlow }
    public class PlayReviewInfo { }
    public class PlayAsyncOperation<T, E> : UnityEngine.CustomYieldInstruction
    {
        public override bool keepWaiting => false;
        public E Error => default;
        public T GetResult() => default;
    }
    public class ReviewManager
    {
        public PlayAsyncOperation<PlayReviewInfo, ReviewErrorCode> RequestReviewFlow() => new PlayAsyncOperation<PlayReviewInfo, ReviewErrorCode>();
        public PlayAsyncOperation<object, ReviewErrorCode> LaunchReviewFlow(PlayReviewInfo info) => new PlayAsyncOperation<object, ReviewErrorCode>();
    }
}

// Unity LevelPlay ("Ads Mediation", com.unity.services.levelplay) – only the members LevelPlayProvider uses.
namespace Unity.Services.LevelPlay
{
    using System;
    public class LevelPlayConfiguration { }
    public class LevelPlayInitError { }
    public class LevelPlayAdInfo { }
    public class LevelPlayAdError { }
    public class LevelPlayReward { }
    public static class LevelPlay
    {
        public static event Action<LevelPlayConfiguration> OnInitSuccess;
        public static event Action<LevelPlayInitError> OnInitFailed;
        public static void Init(string appKey, string userId = null) { OnInitSuccess?.Invoke(null); OnInitFailed?.Invoke(null); }
        public static void SetMetaData(string key, string value) { }
    }
    public class LevelPlayBannerAd
    {
        public LevelPlayBannerAd(string adUnitId) { }
        public event Action<LevelPlayAdInfo> OnAdLoaded;
        public event Action<LevelPlayAdError> OnAdLoadFailed;
        public void LoadAd() { OnAdLoaded?.Invoke(null); OnAdLoadFailed?.Invoke(null); }
        public void ShowAd() { }
        public void HideAd() { }
        public void DestroyAd() { }
    }
    public class LevelPlayInterstitialAd
    {
        public LevelPlayInterstitialAd(string adUnitId) { }
        public event Action<LevelPlayAdInfo> OnAdLoaded, OnAdDisplayed, OnAdClosed;
        public event Action<LevelPlayAdError> OnAdLoadFailed;
        public void LoadAd() { OnAdLoaded?.Invoke(null); OnAdDisplayed?.Invoke(null); OnAdClosed?.Invoke(null); OnAdLoadFailed?.Invoke(null); }
        public bool IsAdReady() => true;
        public void ShowAd(string placementName = null) { }
    }
    public class LevelPlayRewardedAd
    {
        public LevelPlayRewardedAd(string adUnitId) { }
        public event Action<LevelPlayAdInfo> OnAdLoaded, OnAdDisplayed, OnAdClosed;
        public event Action<LevelPlayAdError> OnAdLoadFailed;
        public event Action<LevelPlayAdInfo, LevelPlayReward> OnAdRewarded;
        public void LoadAd() { OnAdLoaded?.Invoke(null); OnAdDisplayed?.Invoke(null); OnAdClosed?.Invoke(null); OnAdLoadFailed?.Invoke(null); OnAdRewarded?.Invoke(null, null); }
        public bool IsAdReady() => true;
        public void ShowAd(string placementName = null) { }
    }
}

// Google Play In-App Update (com.google.play.appupdate + com.google.play.common), signatures from the plugin's source.
namespace Google.Play.Common
{
    public class VoidResult { }
    public abstract class PlayAsyncOperation<TResult, TError> : UnityEngine.CustomYieldInstruction
    {
        public bool IsDone { get; protected set; }
        public abstract bool IsSuccessful { get; }
        public TError Error { get; protected set; }
        public override bool keepWaiting => !IsDone;
        public TResult GetResult() => default;
    }
}

namespace Google.Play.AppUpdate
{
    using Google.Play.Common;
    public enum AppUpdateErrorCode { NoError = 0 }
    public enum AppUpdateType { Flexible = 0, Immediate = 1 }
    public enum AppUpdateStatus { Unknown = 0, Pending = 1, Downloading = 2, Downloaded = 3, Installing = 4, Installed = 5, Failed = 6, Canceled = 7 }
    public enum UpdateAvailability { Unknown = 0, UpdateNotAvailable = 1, UpdateAvailable = 2, DeveloperTriggeredUpdateInProgress = 3 }
    public class AppUpdateOptions
    {
        public static AppUpdateOptions ImmediateAppUpdateOptions(bool allowAssetPackDeletion = false) => new AppUpdateOptions();
        public static AppUpdateOptions FlexibleAppUpdateOptions(bool allowAssetPackDeletion = false) => new AppUpdateOptions();
    }
    public class AppUpdateInfo
    {
        public int AvailableVersionCode => 0;
        public UpdateAvailability UpdateAvailability => default;
        public AppUpdateStatus AppUpdateStatus => default;
        public int UpdatePriority => 0;
        public bool IsUpdateTypeAllowed(AppUpdateOptions appUpdateOptions) => false;
    }
    public abstract class AppUpdateRequest : UnityEngine.CustomYieldInstruction
    {
        public bool IsDone { get; protected set; }
        public AppUpdateStatus Status { get; protected set; }
        public AppUpdateErrorCode Error { get; protected set; }
        public override bool keepWaiting => !IsDone;
    }
    public class AppUpdateManager
    {
        public PlayAsyncOperation<AppUpdateInfo, AppUpdateErrorCode> GetAppUpdateInfo() => null;
        public AppUpdateRequest StartUpdate(AppUpdateInfo appUpdateInfo, AppUpdateOptions appUpdateOptions) => null;
        public PlayAsyncOperation<VoidResult, AppUpdateErrorCode> CompleteUpdate() => null;
    }
}
