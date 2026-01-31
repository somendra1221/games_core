namespace PFC.Config
{
    /// <summary>
    /// Centralized feature checking that combines compile-time defines and runtime config.
    /// Use this to check if a feature is enabled before using it.
    /// </summary>
    public static class FeatureManager
    {
        private static PFCGameConfig Config => PFCGameConfig.Instance;

        /// <summary>
        /// Check if UGS Analytics is enabled.
        /// </summary>
        public static bool IsAnalyticsEnabled
        {
            get
            {
#if !PFC_UGS
                return false;
#else
                return Config != null && Config.Features.EnableAnalytics;
#endif
            }
        }

        /// <summary>
        /// Check if Leaderboards are enabled.
        /// </summary>
        public static bool IsLeaderboardsEnabled
        {
            get
            {
#if !PFC_UGS
                return false;
#else
                return Config != null && Config.Features.EnableLeaderboards;
#endif
            }
        }

        /// <summary>
        /// Check if Remote Config is enabled.
        /// </summary>
        public static bool IsRemoteConfigEnabled
        {
            get
            {
#if !PFC_UGS
                return false;
#else
                return Config != null && Config.Features.EnableRemoteConfig;
#endif
            }
        }

        /// <summary>
        /// Check if any ads are enabled.
        /// </summary>
        public static bool IsAdsEnabled
        {
            get
            {
#if !PFC_APPODEAL
                return false;
#else
                return Config != null && Config.Features.EnableAds;
#endif
            }
        }

        /// <summary>
        /// Check if banner ads are enabled.
        /// </summary>
        public static bool IsBannerEnabled => IsAdsEnabled && Config.Features.EnableBannerAds;

        /// <summary>
        /// Check if interstitial ads are enabled.
        /// </summary>
        public static bool IsInterstitialEnabled => IsAdsEnabled && Config.Features.EnableInterstitialAds;

        /// <summary>
        /// Check if rewarded ads are enabled.
        /// </summary>
        public static bool IsRewardedEnabled => IsAdsEnabled && Config.Features.EnableRewardedAds;

        /// <summary>
        /// Check if IAP is enabled.
        /// </summary>
        public static bool IsIAPEnabled
        {
            get
            {
#if !PFC_IAP
                return false;
#else
                return Config != null && Config.Features.EnableIAP;
#endif
            }
        }

        /// <summary>
        /// Check if in-app review is enabled.
        /// </summary>
        public static bool IsReviewEnabled
        {
            get
            {
#if !PFC_REVIEW
                return false;
#else
                return Config != null && Config.Features.EnableReviewPrompts;
#endif
            }
        }

        /// <summary>
        /// Check if notifications are enabled.
        /// </summary>
        public static bool IsNotificationsEnabled
        {
            get
            {
#if !PFC_NOTIFS
                return false;
#else
                return Config != null && Config.Features.EnableNotifications;
#endif
            }
        }

        /// <summary>
        /// Check if in-app updates are enabled.
        /// </summary>
        public static bool IsInAppUpdatesEnabled
        {
            get
            {
#if !PFC_UPDATE
                return false;
#else
                return Config != null && Config.Features.EnableInAppUpdates;
#endif
            }
        }

        /// <summary>
        /// Check if in-app updates are enabled (alias for IsInAppUpdatesEnabled).
        /// </summary>
        public static bool IsUpdateEnabled => IsInAppUpdatesEnabled;

        /// <summary>
        /// Check if debug console is enabled.
        /// </summary>
        public static bool IsDebugEnabled
        {
            get
            {
#if !PFC_DEBUG
                return false;
#else
                return Config != null && Config.Features.EnableDebugConsole;
#endif
            }
        }

        /// <summary>
        /// Check if cheat menu is enabled.
        /// </summary>
        public static bool IsCheatMenuEnabled
        {
            get
            {
#if !PFC_DEBUG
                return false;
#else
                return Config != null && Config.Features.EnableCheatMenu;
#endif
            }
        }
    }
}
