using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.Ads
{
    /// <summary>
    /// Interface for ads services.
    /// </summary>
    public interface IAdsService : IService
    {
        // State
        /// <summary>Whether a rewarded ad is ready to show.</summary>
        bool IsRewardedReady { get; }

        /// <summary>Whether an interstitial ad is ready to show.</summary>
        bool IsInterstitialReady { get; }

        /// <summary>Whether a banner ad is ready to show.</summary>
        bool IsBannerReady { get; }

        /// <summary>Whether a banner is currently visible.</summary>
        bool IsBannerVisible { get; }

        // Events
        /// <summary>Fired when an ad is loaded.</summary>
        event Action<AdType> OnAdLoaded;

        /// <summary>Fired when an ad fails to load.</summary>
        event Action<AdType, string> OnAdFailedToLoad;

        /// <summary>Fired when an ad is shown.</summary>
        event Action<AdType> OnAdShown;

        /// <summary>Fired when an ad fails to show.</summary>
        event Action<AdType, string> OnAdFailedToShow;

        /// <summary>Fired when an ad is closed.</summary>
        event Action<AdType> OnAdClosed;

        /// <summary>Fired when an ad is clicked.</summary>
        event Action<AdType> OnAdClicked;

        /// <summary>Fired when a rewarded ad completes.</summary>
        event Action<RewardedAdResult> OnRewardedCompleted;

        /// <summary>Fired when ad revenue is received (for analytics).</summary>
        event Action<AdRevenueData> OnAdRevenue;

        // Initialization
        /// <summary>Initialize the ads service.</summary>
        Task<bool> InitializeAsync(CancellationToken cancellationToken = default);

        // Rewarded
        /// <summary>Show a rewarded ad and wait for result.</summary>
        Task<RewardedAdResult> ShowRewardedAsync(string placement = null, CancellationToken cancellationToken = default);

        // Interstitial
        /// <summary>Show an interstitial ad.</summary>
        Task<bool> ShowInterstitialAsync(string placement = null, CancellationToken cancellationToken = default);

        /// <summary>Check if interstitial can be shown (respects frequency caps).</summary>
        bool CanShowInterstitial(string placement = null);

        // Banner
        /// <summary>Show a banner ad.</summary>
        void ShowBanner(BannerPosition position, string placement = null);

        /// <summary>Hide the banner ad.</summary>
        void HideBanner();

        /// <summary>Destroy the banner ad.</summary>
        void DestroyBanner();

        // Configuration
        /// <summary>Set user ID for ad targeting.</summary>
        void SetUserId(string userId);

        /// <summary>Enable or disable test mode.</summary>
        void SetTestMode(bool enabled);

        /// <summary>Set COPPA compliance.</summary>
        void SetChildDirectedTreatment(bool enabled);

        // Consent & Privacy
        /// <summary>Current user consent status for personalized ads.</summary>
        ConsentStatus ConsentStatus { get; }

        /// <summary>Current iOS ATT tracking authorization status.</summary>
        TrackingAuthorizationStatus TrackingStatus { get; }

        /// <summary>Whether consent is required for the current user (region-based).</summary>
        bool IsConsentRequired { get; }

        /// <summary>Request iOS App Tracking Transparency permission. Call before showing ads.</summary>
        Task<TrackingAuthorizationStatus> RequestTrackingAuthorizationAsync(CancellationToken cancellationToken = default);

        /// <summary>Update GDPR consent status. Call after user makes consent choice.</summary>
        /// <param name="hasConsent">True if user consented to personalized ads.</param>
        void UpdateGDPRConsent(bool hasConsent);

        /// <summary>Update CCPA consent status.</summary>
        /// <param name="hasOptedOut">True if user opted out of data sale.</param>
        void UpdateCCPAConsent(bool hasOptedOut);

        /// <summary>Restore consent status from persistent storage.</summary>
        void RestoreConsentStatus();

        /// <summary>Save current consent status to persistent storage.</summary>
        void SaveConsentStatus();
    }
}
