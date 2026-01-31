namespace PFC.Analytics
{
    /// <summary>
    /// Standard analytics event names.
    /// </summary>
    public static class AnalyticsEvents
    {
        // Level events
        public const string LevelStart = "level_start";
        public const string LevelComplete = "level_complete";
        public const string LevelFail = "level_fail";
        public const string LevelRestart = "level_restart";

        // Tutorial events
        public const string TutorialStart = "tutorial_start";
        public const string TutorialStep = "tutorial_step";
        public const string TutorialComplete = "tutorial_complete";
        public const string TutorialSkip = "tutorial_skip";

        // Economy events
        public const string Purchase = "purchase";
        public const string VirtualCurrencyEarned = "virtual_currency_earned";
        public const string VirtualCurrencySpent = "virtual_currency_spent";

        // Ad events
        public const string AdImpression = "ad_impression";
        public const string AdClick = "ad_click";
        public const string AdRewardGranted = "ad_reward_granted";

        // Engagement events
        public const string ButtonClick = "button_click";
        public const string ScreenView = "screen_view";
        public const string AppOpen = "app_open";
        public const string SessionStart = "session_start";
        public const string SessionEnd = "session_end";

        // Social events
        public const string Share = "share";
        public const string Invite = "invite";

        // Achievement events
        public const string AchievementUnlocked = "achievement_unlocked";
        public const string LeaderboardSubmit = "leaderboard_submit";
    }

    /// <summary>
    /// Standard analytics parameter names.
    /// </summary>
    public static class AnalyticsParams
    {
        // Level params
        public const string LevelNumber = "level_number";
        public const string LevelName = "level_name";
        public const string Score = "score";
        public const string Duration = "duration";
        public const string Success = "success";
        public const string Reason = "reason";

        // Tutorial params
        public const string StepNumber = "step_number";
        public const string StepName = "step_name";

        // Economy params
        public const string ProductId = "product_id";
        public const string Price = "price";
        public const string Currency = "currency";
        public const string TransactionId = "transaction_id";
        public const string ItemType = "item_type";
        public const string ItemId = "item_id";
        public const string Amount = "amount";

        // Ad params
        public const string AdType = "ad_type";
        public const string AdNetwork = "ad_network";
        public const string AdRevenue = "ad_revenue";
        public const string Placement = "placement";

        // UI params
        public const string ButtonName = "button_name";
        public const string ScreenName = "screen_name";

        // Achievement params
        public const string AchievementId = "achievement_id";
        public const string AchievementName = "achievement_name";
        public const string LeaderboardId = "leaderboard_id";
    }
}
