using System;
using System.Collections.Generic;
using UnityEngine;

namespace PFC.Engagement
{
    /// <summary>
    /// Persisted engagement tracking data.
    /// Stored in PlayerPrefs as JSON.
    /// </summary>
    [Serializable]
    public class EngagementData
    {
        public int TotalSessions;
        public int ConsecutiveDays;
        public int MaxConsecutiveDays;
        public float TotalPlayTimeSeconds;
        public string FirstPlayDate = "";
        public string LastPlayDate = "";
        public List<string> SessionDates = new List<string>();
        public int RetentionDay1;
        public int RetentionDay7;
        public int RetentionDay30;

        // Runtime only — not persisted
        [NonSerialized] public float CurrentSessionSeconds;

        /// <summary>Days since first play (computed).</summary>
        public int DaysSinceFirstPlay
        {
            get
            {
                if (string.IsNullOrEmpty(FirstPlayDate)) return 0;
                if (DateTime.TryParse(FirstPlayDate, out var first))
                    return Mathf.Max(0, (DateTime.UtcNow.Date - first.Date).Days);
                return 0;
            }
        }

        /// <summary>Days since last play (computed).</summary>
        public int DaysSinceLastPlay
        {
            get
            {
                if (string.IsNullOrEmpty(LastPlayDate)) return 0;
                if (DateTime.TryParse(LastPlayDate, out var last))
                    return Mathf.Max(0, (DateTime.UtcNow.Date - last.Date).Days);
                return 0;
            }
        }
    }
}
