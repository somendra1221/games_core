namespace PFC.Ads
{
    /// <summary>
    /// Result of showing a rewarded ad.
    /// </summary>
    public readonly struct RewardedAdResult
    {
        /// <summary>Whether the user watched the ad and earned the reward.</summary>
        public bool WasRewarded { get; }

        /// <summary>Whether the user clicked the ad.</summary>
        public bool WasClicked { get; }

        /// <summary>Reward amount (if applicable).</summary>
        public double RewardAmount { get; }

        /// <summary>Reward currency/type (if applicable).</summary>
        public string RewardCurrency { get; }

        /// <summary>Error message if failed.</summary>
        public string Error { get; }

        /// <summary>Whether the ad was shown (even if not rewarded).</summary>
        public bool WasShown => string.IsNullOrEmpty(Error);

        public static RewardedAdResult Rewarded(double amount = 1, string currency = "reward", bool clicked = false)
            => new RewardedAdResult(true, clicked, amount, currency, null);

        public static RewardedAdResult NotRewarded(string error = "Video not completed")
            => new RewardedAdResult(false, false, 0, null, error);

        public static RewardedAdResult Failed(string error)
            => new RewardedAdResult(false, false, 0, null, error);

        private RewardedAdResult(bool rewarded, bool clicked, double amount, string currency, string error)
        {
            WasRewarded = rewarded;
            WasClicked = clicked;
            RewardAmount = amount;
            RewardCurrency = currency;
            Error = error;
        }
    }

    /// <summary>
    /// Ad revenue data for analytics.
    /// </summary>
    public readonly struct AdRevenueData
    {
        public AdType AdType { get; }
        public string NetworkName { get; }
        public string AdUnitId { get; }
        public string Placement { get; }
        public double Revenue { get; }
        public string Currency { get; }
        public string Precision { get; }

        public AdRevenueData(AdType adType, string networkName, double revenue,
            string currency = "USD", string placement = null, string adUnitId = null, string precision = "estimated")
        {
            AdType = adType;
            NetworkName = networkName;
            Revenue = revenue;
            Currency = currency;
            Placement = placement;
            AdUnitId = adUnitId;
            Precision = precision;
        }
    }
}
