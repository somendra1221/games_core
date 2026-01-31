using System;
using UnityEngine;

namespace PFC.Config
{
    /// <summary>
    /// Configuration for ad placements.
    /// </summary>
    [Serializable]
    public class AdPlacementConfig
    {
        [Header("Interstitial Placements")]
        public string LevelComplete = "level_complete";
        public string MainMenu = "main_menu";
        public string GameOver = "game_over";
        public string Pause = "pause";

        [Header("Rewarded Placements")]
        public string ExtraLife = "extra_life";
        public string DoubleReward = "double_reward";
        public string SkipLevel = "skip_level";
        public string UnlockContent = "unlock_content";

        [Header("Banner")]
        public string Banner = "banner_default";

        [Header("Frequency Caps")]
        [Tooltip("Minimum seconds between interstitials.")]
        public int InterstitialCooldownSeconds = 60;

        [Tooltip("Maximum interstitials per session.")]
        public int MaxInterstitialsPerSession = 10;

        [Tooltip("Levels to wait before first interstitial.")]
        public int InterstitialStartLevel = 3;
    }
}
