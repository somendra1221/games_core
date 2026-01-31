using System;

namespace PFC.Review
{
    /// <summary>
    /// Persisted review tracking data.
    /// </summary>
    [Serializable]
    internal class ReviewData
    {
        public int SessionCount;
        public int HighestLevelCompleted;
        public long LastReviewRequestTime;
        public int ReviewRequestCount;
        public bool HasReviewed;

        public DateTime LastReviewRequestDate =>
            LastReviewRequestTime > 0
                ? DateTimeOffset.FromUnixTimeSeconds(LastReviewRequestTime).DateTime
                : DateTime.MinValue;
    }
}
