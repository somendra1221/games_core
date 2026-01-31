using System;
using UnityEngine;

namespace PFC.Config
{
    /// <summary>
    /// Runtime feature toggles for the game.
    /// </summary>
    [Serializable]
    public class FeatureToggles
    {
        [Header("Core Features")]
        [Tooltip("Enable Unity Gaming Services analytics.")]
        public bool EnableAnalytics = true;

        [Tooltip("Enable leaderboards and achievements.")]
        public bool EnableLeaderboards = false;

        [Tooltip("Enable remote configuration.")]
        public bool EnableRemoteConfig = false;

        [Header("Monetization")]
        [Tooltip("Enable all ads.")]
        public bool EnableAds = true;

        [Tooltip("Enable banner ads.")]
        public bool EnableBannerAds = true;

        [Tooltip("Enable interstitial ads.")]
        public bool EnableInterstitialAds = true;

        [Tooltip("Enable rewarded ads.")]
        public bool EnableRewardedAds = true;

        [Tooltip("Enable in-app purchases.")]
        public bool EnableIAP = false;

        [Header("Engagement")]
        [Tooltip("Enable in-app review prompts.")]
        public bool EnableReviewPrompts = true;

        [Tooltip("Enable local notifications.")]
        public bool EnableNotifications = false;

        [Tooltip("Enable in-app updates.")]
        public bool EnableInAppUpdates = true;

        [Header("Debug")]
        [Tooltip("Enable debug console overlay.")]
        public bool EnableDebugConsole = true;

        [Tooltip("Enable debug overlay (same as EnableDebugConsole).")]
        public bool EnableDebugOverlay = true;

        [Tooltip("Enable cheat menu.")]
        public bool EnableCheatMenu = false;
    }
}
