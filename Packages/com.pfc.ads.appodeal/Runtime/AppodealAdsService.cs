using UnityEngine.Scripting;
using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

#if PFC_APPODEAL && APPODEAL_SDK
using AppodealAds.Unity.Api;
using AppodealAds.Unity.Common;
#endif

#if UNITY_IOS && !UNITY_EDITOR
using Unity.Advertisement.IosSupport;
#endif

namespace PFC.Ads
{
    [Preserve]
    [Service(typeof(IAdsService))]
    public class AppodealAdsService : IAdsService
#if PFC_APPODEAL && APPODEAL_SDK
        , IAppodealInitializationListener
        , IRewardedVideoAdListener
        , IInterstitialAdListener
        , IBannerAdListener
#endif
    {
        public bool IsInitialized { get; private set; }

#if PFC_APPODEAL && APPODEAL_SDK
        public bool IsRewardedReady => Appodeal.isLoaded(Appodeal.REWARDED_VIDEO);
        public bool IsInterstitialReady => Appodeal.isLoaded(Appodeal.INTERSTITIAL);
        public bool IsBannerReady => Appodeal.isLoaded(Appodeal.BANNER);
#else
        public bool IsRewardedReady => false;
        public bool IsInterstitialReady => false;
        public bool IsBannerReady => false;
#endif
        public bool IsBannerVisible { get; private set; }

        public ConsentStatus ConsentStatus { get; private set; } = ConsentStatus.Unknown;
        public TrackingAuthorizationStatus TrackingStatus { get; private set; } = TrackingAuthorizationStatus.NotDetermined;
        public bool IsConsentRequired => false;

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

#if PFC_APPODEAL && APPODEAL_SDK
            var config = PFC.Config.PFCGameConfig.Instance;
            if (config == null || !config.HasAppodealKey)
            {
                UnityEngine.Debug.LogError("[PFC.Ads] Appodeal app key not configured.");
                return false;
            }

            _initTcs = new TaskCompletionSource<bool>();

            Appodeal.setTesting(config.AppodealTestMode);
            Appodeal.setAutoCache(Appodeal.INTERSTITIAL | Appodeal.REWARDED_VIDEO, true);

            if (config.ChildDirectedTreatment)
                Appodeal.setChildDirectedTreatment(true);

            Appodeal.setRewardedVideoCallbacks(this);
            Appodeal.setInterstitialCallbacks(this);
            Appodeal.setBannerCallbacks(this);

            int adTypes = Appodeal.INTERSTITIAL | Appodeal.REWARDED_VIDEO;
            if (config.Features.EnableBannerAds)
                adTypes |= Appodeal.BANNER;

            Appodeal.initialize(config.AppodealKey, adTypes, this);

            using (cancellationToken.Register(() => _initTcs.TrySetCanceled()))
            {
                return await _initTcs.Task;
            }
#else
            UnityEngine.Debug.LogWarning("[PFC.Ads] Appodeal not available.");
            IsInitialized = true;
            return true;
#endif
        }

        public async Task<RewardedAdResult> ShowRewardedAsync(string placement = null, CancellationToken cancellationToken = default)
        {
#if PFC_APPODEAL && APPODEAL_SDK
            if (!IsRewardedReady)
                return RewardedAdResult.Failed("Rewarded ad not ready");

            _rewardedTcs = new TaskCompletionSource<RewardedAdResult>();
            _rewardedEarned = false;
            _rewardedAmount = 0;
            _rewardedCurrency = null;
            _wasClicked = false;
            _currentPlacement = placement;

            bool shown = string.IsNullOrEmpty(placement)
                ? Appodeal.show(Appodeal.REWARDED_VIDEO)
                : Appodeal.show(Appodeal.REWARDED_VIDEO, placement);

            if (!shown)
                return RewardedAdResult.Failed("Failed to show rewarded ad");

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
#if PFC_APPODEAL && APPODEAL_SDK
            if (!IsInterstitialReady) return false;

            _interstitialTcs = new TaskCompletionSource<bool>();
            _currentPlacement = placement;

            bool shown = string.IsNullOrEmpty(placement)
                ? Appodeal.show(Appodeal.INTERSTITIAL)
                : Appodeal.show(Appodeal.INTERSTITIAL, placement);

            if (!shown) return false;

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
#if PFC_APPODEAL && APPODEAL_SDK
            return Appodeal.isLoaded(Appodeal.INTERSTITIAL);
#else
            return false;
#endif
        }

        public void ShowBanner(BannerPosition position, string placement = null)
        {
#if PFC_APPODEAL && APPODEAL_SDK
            int showStyle = position == BannerPosition.Top
                ? Appodeal.BANNER_TOP
                : Appodeal.BANNER_BOTTOM;

            if (string.IsNullOrEmpty(placement))
                Appodeal.show(showStyle);
            else
                Appodeal.show(showStyle, placement);

            IsBannerVisible = true;
#endif
        }

        public void HideBanner()
        {
#if PFC_APPODEAL && APPODEAL_SDK
            Appodeal.hide(Appodeal.BANNER);
            IsBannerVisible = false;
#endif
        }

        public void DestroyBanner()
        {
#if PFC_APPODEAL && APPODEAL_SDK
            Appodeal.destroy(Appodeal.BANNER);
            IsBannerVisible = false;
#endif
        }

        public void SetUserId(string userId)
        {
#if PFC_APPODEAL && APPODEAL_SDK
            Appodeal.setUserId(userId);
#endif
        }

        public void SetTestMode(bool enabled)
        {
#if PFC_APPODEAL && APPODEAL_SDK
            Appodeal.setTesting(enabled);
#endif
        }

        public void SetChildDirectedTreatment(bool enabled)
        {
#if PFC_APPODEAL && APPODEAL_SDK
            Appodeal.setChildDirectedTreatment(enabled);
#endif
        }

        public async Task<TrackingAuthorizationStatus> RequestTrackingAuthorizationAsync(CancellationToken cancellationToken = default)
        {
#if UNITY_IOS && !UNITY_EDITOR
            var currentStatus = ATTrackingStatusBinding.GetAuthorizationTrackingStatus();
            if (currentStatus == ATTrackingStatusBinding.AuthorizationTrackingStatus.NotDetermined)
            {
                ATTrackingStatusBinding.RequestAuthorizationTracking();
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
            return TrackingStatus;
#else
            await Task.CompletedTask;
            TrackingStatus = TrackingAuthorizationStatus.Authorized;
            return TrackingStatus;
#endif
        }

        public void UpdateGDPRConsent(bool hasConsent)
        {
            ConsentStatus = hasConsent ? ConsentStatus.Personalized : ConsentStatus.NonPersonalized;
            SaveConsentStatus();
        }

        public void UpdateCCPAConsent(bool hasOptedOut)
        {
            PlayerPrefs.SetInt(CCPAKey, hasOptedOut ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void RestoreConsentStatus()
        {
            var savedConsent = PlayerPrefs.GetInt(ConsentKey, -1);
            if (savedConsent >= 0)
                ConsentStatus = (ConsentStatus)savedConsent;
        }

        public void SaveConsentStatus()
        {
            PlayerPrefs.SetInt(ConsentKey, (int)ConsentStatus);
            PlayerPrefs.Save();
        }

#if PFC_APPODEAL && APPODEAL_SDK
        // IAppodealInitializationListener
        public void onInitializationFinished(System.Collections.Generic.List<string> errors)
        {
            IsInitialized = errors == null || errors.Count == 0;
            _initTcs?.TrySetResult(IsInitialized);

            if (!IsInitialized && errors != null)
                UnityEngine.Debug.LogWarning($"[PFC.Ads] Init errors: {string.Join(", ", errors)}");
            else
                UnityEngine.Debug.Log("[PFC.Ads] Appodeal initialized.");
        }

        // IRewardedVideoAdListener
        public void onRewardedVideoLoaded(bool precache) => OnAdLoaded?.Invoke(AdType.Rewarded);
        public void onRewardedVideoFailedToLoad() => OnAdFailedToLoad?.Invoke(AdType.Rewarded, "Failed to load");
        public void onRewardedVideoShowFailed()
        {
            OnAdFailedToShow?.Invoke(AdType.Rewarded, "Failed to show");
            _rewardedTcs?.TrySetResult(RewardedAdResult.Failed("Show failed"));
        }
        public void onRewardedVideoShown() => OnAdShown?.Invoke(AdType.Rewarded);
        public void onRewardedVideoFinished(double amount, string name)
        {
            _rewardedEarned = true;
            _rewardedAmount = amount;
            _rewardedCurrency = name;
        }
        public void onRewardedVideoClosed(bool finished)
        {
            OnAdClosed?.Invoke(AdType.Rewarded);
            var result = _rewardedEarned
                ? RewardedAdResult.Rewarded(_rewardedAmount, _rewardedCurrency, _wasClicked)
                : RewardedAdResult.NotRewarded();
            OnRewardedCompleted?.Invoke(result);
            _rewardedTcs?.TrySetResult(result);
        }
        public void onRewardedVideoExpired() { }
        public void onRewardedVideoClicked()
        {
            _wasClicked = true;
            OnAdClicked?.Invoke(AdType.Rewarded);
        }

        // IInterstitialAdListener
        public void onInterstitialLoaded(bool isPrecache) => OnAdLoaded?.Invoke(AdType.Interstitial);
        public void onInterstitialFailedToLoad() => OnAdFailedToLoad?.Invoke(AdType.Interstitial, "Failed to load");
        public void onInterstitialShowFailed()
        {
            OnAdFailedToShow?.Invoke(AdType.Interstitial, "Failed to show");
            _interstitialTcs?.TrySetResult(false);
        }
        public void onInterstitialShown() => OnAdShown?.Invoke(AdType.Interstitial);
        public void onInterstitialClosed()
        {
            OnAdClosed?.Invoke(AdType.Interstitial);
            _interstitialTcs?.TrySetResult(true);
        }
        public void onInterstitialClicked() => OnAdClicked?.Invoke(AdType.Interstitial);
        public void onInterstitialExpired() { }

        // IBannerAdListener
        public void onBannerLoaded(int height, bool isPrecache) => OnAdLoaded?.Invoke(AdType.Banner);
        public void onBannerFailedToLoad() => OnAdFailedToLoad?.Invoke(AdType.Banner, "Failed to load");
        public void onBannerShown() => OnAdShown?.Invoke(AdType.Banner);
        public void onBannerShowFailed() => OnAdFailedToShow?.Invoke(AdType.Banner, "Failed to show");
        public void onBannerClicked() => OnAdClicked?.Invoke(AdType.Banner);
        public void onBannerExpired() { }
#endif
    }
}
