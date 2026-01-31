using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

#if PFC_APPODEAL
using AppodealStack.Monetization.Api;
using AppodealStack.Monetization.Common;
#endif

#if UNITY_IOS && !UNITY_EDITOR
using Unity.Advertisement.IosSupport;
#endif

namespace PFC.Ads
{
    /// <summary>
    /// Appodeal implementation of IAdsService.
    /// Requires Appodeal SDK to be installed in the project.
    /// </summary>
    [Service(typeof(IAdsService))]
    public class AppodealAdsService : IAdsService
#if PFC_APPODEAL
        , IAppodealInitializationListener
        , IRewardedVideoAdListener
        , IInterstitialAdListener
        , IBannerAdListener
#endif
    {
        public bool IsInitialized { get; private set; }

#if PFC_APPODEAL
        public bool IsRewardedReady => Appodeal.IsLoaded(AppodealAdType.RewardedVideo);
        public bool IsInterstitialReady => Appodeal.IsLoaded(AppodealAdType.Interstitial);
        public bool IsBannerReady => Appodeal.IsLoaded(AppodealAdType.Banner);
#else
        public bool IsRewardedReady => false;
        public bool IsInterstitialReady => false;
        public bool IsBannerReady => false;
#endif
        public bool IsBannerVisible { get; private set; }

        public ConsentStatus ConsentStatus { get; private set; } = ConsentStatus.Unknown;
        public TrackingAuthorizationStatus TrackingStatus { get; private set; } = TrackingAuthorizationStatus.NotDetermined;

#if PFC_APPODEAL
        public bool IsConsentRequired => Appodeal.ShouldCollectConsent();
#else
        public bool IsConsentRequired => false;
#endif

        private const string ConsentKey = "pfc_ads_consent";
        private const string CCPAKey = "pfc_ads_ccpa";

        public event Action<AdType> OnAdLoaded;
        public event Action<AdType, string> OnAdFailedToLoad;
        public event Action<AdType> OnAdShown;
        public event Action<AdType, string> OnAdFailedToShow;
        public event Action<AdType> OnAdClosed;
        public event Action<AdType> OnAdClicked;
        public event Action<RewardedAdResult> OnRewardedCompleted;
        public event Action<AdRevenueData> OnAdRevenue;

        private TaskCompletionSource<bool> _initTcs;
        private TaskCompletionSource<RewardedAdResult> _rewardedTcs;
        private TaskCompletionSource<bool> _interstitialTcs;

        private bool _rewardedEarned;
        private double _rewardedAmount;
        private string _rewardedCurrency;
        private bool _wasClicked;
        private string _currentPlacement;

        public async Task<bool> InitializeAsync(CancellationToken cancellationToken = default)
        {
            if (IsInitialized) return true;

#if PFC_APPODEAL
            var config = PFC.Config.PFCGameConfig.Instance;
            if (config == null || !config.HasAppodealKey)
            {
                Debug.LogError("[PFC.Ads] Appodeal app key not configured.");
                return false;
            }

            _initTcs = new TaskCompletionSource<bool>();

            // Configure
            Appodeal.SetTesting(config.AppodealTestMode);
            Appodeal.SetAutoCache(AppodealAdType.Interstitial | AppodealAdType.RewardedVideo, true);

            if (config.ChildDirectedTreatment)
            {
                Appodeal.SetChildDirectedTreatment(true);
            }

            // Set callbacks
            Appodeal.SetRewardedVideoCallbacks(this);
            Appodeal.SetInterstitialCallbacks(this);
            Appodeal.SetBannerCallbacks(this);

            // Initialize
            int adTypes = AppodealAdType.Interstitial | AppodealAdType.RewardedVideo;
            if (config.Features.EnableBannerAds)
            {
                adTypes |= AppodealAdType.Banner;
            }

            Appodeal.Initialize(config.AppodealKey, adTypes, this);

            using (cancellationToken.Register(() => _initTcs.TrySetCanceled()))
            {
                return await _initTcs.Task;
            }
#else
            Debug.LogWarning("[PFC.Ads] Appodeal not available. Add PFC_APPODEAL to scripting defines.");
            IsInitialized = true;
            return true;
#endif
        }

        public async Task<RewardedAdResult> ShowRewardedAsync(string placement = null, CancellationToken cancellationToken = default)
        {
#if PFC_APPODEAL
            if (!IsRewardedReady)
            {
                return RewardedAdResult.Failed("Rewarded ad not ready");
            }

            _rewardedTcs = new TaskCompletionSource<RewardedAdResult>();
            _rewardedEarned = false;
            _rewardedAmount = 0;
            _rewardedCurrency = null;
            _wasClicked = false;
            _currentPlacement = placement;

            bool shown = string.IsNullOrEmpty(placement)
                ? Appodeal.Show(AppodealShowStyle.RewardedVideo)
                : Appodeal.Show(AppodealShowStyle.RewardedVideo, placement);

            if (!shown)
            {
                return RewardedAdResult.Failed("Failed to show rewarded ad");
            }

            using (cancellationToken.Register(() => _rewardedTcs.TrySetResult(RewardedAdResult.Failed("Cancelled"))))
            {
                return await _rewardedTcs.Task;
            }
#else
            return RewardedAdResult.Failed("Appodeal not available");
#endif
        }

        public async Task<bool> ShowInterstitialAsync(string placement = null, CancellationToken cancellationToken = default)
        {
#if PFC_APPODEAL
            if (!IsInterstitialReady)
            {
                return false;
            }

            _interstitialTcs = new TaskCompletionSource<bool>();
            _currentPlacement = placement;

            bool shown = string.IsNullOrEmpty(placement)
                ? Appodeal.Show(AppodealShowStyle.Interstitial)
                : Appodeal.Show(AppodealShowStyle.Interstitial, placement);

            if (!shown)
            {
                return false;
            }

            using (cancellationToken.Register(() => _interstitialTcs.TrySetResult(false)))
            {
                return await _interstitialTcs.Task;
            }
#else
            return false;
#endif
        }

        public bool CanShowInterstitial(string placement = null)
        {
#if PFC_APPODEAL
            return string.IsNullOrEmpty(placement)
                ? Appodeal.CanShow(AppodealAdType.Interstitial)
                : Appodeal.CanShow(AppodealAdType.Interstitial, placement);
#else
            return false;
#endif
        }

        public void ShowBanner(BannerPosition position, string placement = null)
        {
#if PFC_APPODEAL
            int showStyle = position == BannerPosition.Top
                ? AppodealShowStyle.BannerTop
                : AppodealShowStyle.BannerBottom;

            if (string.IsNullOrEmpty(placement))
                Appodeal.Show(showStyle);
            else
                Appodeal.Show(showStyle, placement);

            IsBannerVisible = true;
#endif
        }

        public void HideBanner()
        {
#if PFC_APPODEAL
            Appodeal.Hide(AppodealAdType.Banner);
            IsBannerVisible = false;
#endif
        }

        public void DestroyBanner()
        {
#if PFC_APPODEAL
            Appodeal.Destroy(AppodealAdType.Banner);
            IsBannerVisible = false;
#endif
        }

        public void SetUserId(string userId)
        {
#if PFC_APPODEAL
            Appodeal.SetUserId(userId);
#endif
        }

        public void SetTestMode(bool enabled)
        {
#if PFC_APPODEAL
            Appodeal.SetTesting(enabled);
#endif
        }

        public void SetChildDirectedTreatment(bool enabled)
        {
#if PFC_APPODEAL
            Appodeal.SetChildDirectedTreatment(enabled);
#endif
        }

        public async Task<TrackingAuthorizationStatus> RequestTrackingAuthorizationAsync(CancellationToken cancellationToken = default)
        {
#if UNITY_IOS && !UNITY_EDITOR
            // Check current status first
            var currentStatus = ATTrackingStatusBinding.GetAuthorizationTrackingStatus();

            if (currentStatus == ATTrackingStatusBinding.AuthorizationTrackingStatus.NotDetermined)
            {
                // Request permission
                ATTrackingStatusBinding.RequestAuthorizationTracking();

                // Wait for user response
                while (ATTrackingStatusBinding.GetAuthorizationTrackingStatus() ==
                       ATTrackingStatusBinding.AuthorizationTrackingStatus.NotDetermined)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        TrackingStatus = TrackingAuthorizationStatus.NotDetermined;
                        return TrackingStatus;
                    }
                    await Task.Yield();
                }

                currentStatus = ATTrackingStatusBinding.GetAuthorizationTrackingStatus();
            }

            TrackingStatus = currentStatus switch
            {
                ATTrackingStatusBinding.AuthorizationTrackingStatus.Authorized => TrackingAuthorizationStatus.Authorized,
                ATTrackingStatusBinding.AuthorizationTrackingStatus.Denied => TrackingAuthorizationStatus.Denied,
                ATTrackingStatusBinding.AuthorizationTrackingStatus.Restricted => TrackingAuthorizationStatus.Restricted,
                _ => TrackingAuthorizationStatus.NotDetermined
            };

            Debug.Log($"[PFC.Ads] iOS ATT status: {TrackingStatus}");
            return TrackingStatus;
#else
            // Non-iOS platforms: assume authorized
            await Task.CompletedTask;
            TrackingStatus = TrackingAuthorizationStatus.Authorized;
            return TrackingStatus;
#endif
        }

        public void UpdateGDPRConsent(bool hasConsent)
        {
#if PFC_APPODEAL
            Appodeal.UpdateGDPRUserConsent(hasConsent
                ? GDPRUserConsent.Personalized
                : GDPRUserConsent.NonPersonalized);
#endif

            ConsentStatus = hasConsent ? ConsentStatus.Personalized : ConsentStatus.NonPersonalized;
            SaveConsentStatus();

            Debug.Log($"[PFC.Ads] GDPR consent updated: {ConsentStatus}");
        }

        public void UpdateCCPAConsent(bool hasOptedOut)
        {
#if PFC_APPODEAL
            Appodeal.UpdateCCPAUserConsent(hasOptedOut
                ? CCPAUserConsent.OptOut
                : CCPAUserConsent.OptIn);
#endif

            PlayerPrefs.SetInt(CCPAKey, hasOptedOut ? 1 : 0);
            PlayerPrefs.Save();

            Debug.Log($"[PFC.Ads] CCPA consent updated: opted out = {hasOptedOut}");
        }

        public void RestoreConsentStatus()
        {
            // Restore GDPR consent
            var savedConsent = PlayerPrefs.GetInt(ConsentKey, -1);
            if (savedConsent >= 0)
            {
                ConsentStatus = (ConsentStatus)savedConsent;

#if PFC_APPODEAL
                Appodeal.UpdateGDPRUserConsent(ConsentStatus == ConsentStatus.Personalized
                    ? GDPRUserConsent.Personalized
                    : GDPRUserConsent.NonPersonalized);
#endif

                Debug.Log($"[PFC.Ads] Restored GDPR consent: {ConsentStatus}");
            }

            // Restore CCPA consent
            var savedCCPA = PlayerPrefs.GetInt(CCPAKey, -1);
            if (savedCCPA >= 0)
            {
#if PFC_APPODEAL
                Appodeal.UpdateCCPAUserConsent(savedCCPA == 1
                    ? CCPAUserConsent.OptOut
                    : CCPAUserConsent.OptIn);
#endif

                Debug.Log($"[PFC.Ads] Restored CCPA consent: opted out = {savedCCPA == 1}");
            }
        }

        public void SaveConsentStatus()
        {
            PlayerPrefs.SetInt(ConsentKey, (int)ConsentStatus);
            PlayerPrefs.Save();
        }

#if PFC_APPODEAL
        // IAppodealInitializationListener
        public void OnInitializationFinished(System.Collections.Generic.List<string> errors)
        {
            IsInitialized = errors == null || errors.Count == 0;
            _initTcs?.TrySetResult(IsInitialized);

            if (!IsInitialized && errors != null)
            {
                Debug.LogWarning($"[PFC.Ads] Initialization completed with errors: {string.Join(", ", errors)}");
            }
            else
            {
                Debug.Log("[PFC.Ads] Appodeal initialized successfully.");
            }
        }

        // IRewardedVideoAdListener
        public void OnRewardedVideoLoaded(bool isPrecache)
        {
            OnAdLoaded?.Invoke(AdType.Rewarded);
        }

        public void OnRewardedVideoFailedToLoad()
        {
            OnAdFailedToLoad?.Invoke(AdType.Rewarded, "Failed to load");
        }

        public void OnRewardedVideoShowFailed()
        {
            OnAdFailedToShow?.Invoke(AdType.Rewarded, "Failed to show");
            _rewardedTcs?.TrySetResult(RewardedAdResult.Failed("Show failed"));
        }

        public void OnRewardedVideoShown()
        {
            OnAdShown?.Invoke(AdType.Rewarded);
        }

        public void OnRewardedVideoFinished(double amount, string currency)
        {
            _rewardedEarned = true;
            _rewardedAmount = amount;
            _rewardedCurrency = currency;
        }

        public void OnRewardedVideoClosed(bool finished)
        {
            OnAdClosed?.Invoke(AdType.Rewarded);

            var result = _rewardedEarned
                ? RewardedAdResult.Rewarded(_rewardedAmount, _rewardedCurrency, _wasClicked)
                : RewardedAdResult.NotRewarded();

            OnRewardedCompleted?.Invoke(result);
            _rewardedTcs?.TrySetResult(result);
        }

        public void OnRewardedVideoExpired() { }

        public void OnRewardedVideoClicked()
        {
            _wasClicked = true;
            OnAdClicked?.Invoke(AdType.Rewarded);
        }

        // IInterstitialAdListener
        public void OnInterstitialLoaded(bool isPrecache)
        {
            OnAdLoaded?.Invoke(AdType.Interstitial);
        }

        public void OnInterstitialFailedToLoad()
        {
            OnAdFailedToLoad?.Invoke(AdType.Interstitial, "Failed to load");
        }

        public void OnInterstitialShowFailed()
        {
            OnAdFailedToShow?.Invoke(AdType.Interstitial, "Failed to show");
            _interstitialTcs?.TrySetResult(false);
        }

        public void OnInterstitialShown()
        {
            OnAdShown?.Invoke(AdType.Interstitial);
        }

        public void OnInterstitialClosed()
        {
            OnAdClosed?.Invoke(AdType.Interstitial);
            _interstitialTcs?.TrySetResult(true);
        }

        public void OnInterstitialClicked()
        {
            OnAdClicked?.Invoke(AdType.Interstitial);
        }

        public void OnInterstitialExpired() { }

        // IBannerAdListener
        public void OnBannerLoaded(int height, bool isPrecache)
        {
            OnAdLoaded?.Invoke(AdType.Banner);
        }

        public void OnBannerFailedToLoad()
        {
            OnAdFailedToLoad?.Invoke(AdType.Banner, "Failed to load");
        }

        public void OnBannerShown()
        {
            OnAdShown?.Invoke(AdType.Banner);
        }

        public void OnBannerShowFailed()
        {
            OnAdFailedToShow?.Invoke(AdType.Banner, "Failed to show");
        }

        public void OnBannerClicked()
        {
            OnAdClicked?.Invoke(AdType.Banner);
        }

        public void OnBannerExpired() { }
#endif
    }
}
