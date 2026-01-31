namespace PFC.RemoteConfig
{
    /// <summary>
    /// Standard feature flag key names.
    /// </summary>
    public static class FeatureFlags
    {
        // Ads
        public const string AdsEnabled = "ads_enabled";
        public const string InterstitialCooldown = "interstitial_cooldown_seconds";
        public const string RewardedMultiplier = "rewarded_multiplier";
        public const string BannerEnabled = "banner_enabled";
        public const string InterstitialEnabled = "interstitial_enabled";
        public const string RewardedEnabled = "rewarded_enabled";

        // App version / updates
        public const string MinAppVersion = "min_app_version";
        public const string ForceUpdate = "force_update";
        public const string UpdateMessage = "update_message";
        public const string MaintenanceMode = "maintenance_mode";
        public const string MaintenanceMessage = "maintenance_message";

        // Review
        public const string ReviewPromptEnabled = "review_prompt_enabled";
        public const string ReviewPromptLevel = "review_prompt_level";
        public const string ReviewPromptSessionCount = "review_prompt_session_count";
        public const string ReviewCooldownDays = "review_cooldown_days";

        // Economy
        public const string StartingCoins = "starting_coins";
        public const string DailyBonus = "daily_bonus";
        public const string WatchAdReward = "watch_ad_reward";

        // Gameplay
        public const string TutorialEnabled = "tutorial_enabled";
        public const string DifficultyMultiplier = "difficulty_multiplier";

        // Debug
        public const string DebugOverlayEnabled = "debug_overlay_enabled";
        public const string CheatMenuEnabled = "cheat_menu_enabled";

        // A/B Testing
        public const string ABTestGroup = "ab_test_group";
    }
}
