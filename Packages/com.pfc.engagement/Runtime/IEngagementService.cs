using System;
using PFC.Core;

namespace PFC.Engagement
{
    /// <summary>
    /// Interface for session and engagement tracking.
    /// </summary>
    public interface IEngagementService : IService
    {
        /// <summary>Full engagement data.</summary>
        EngagementData Data { get; }

        /// <summary>Total number of sessions.</summary>
        int SessionCount { get; }

        /// <summary>Current streak of consecutive days played.</summary>
        int ConsecutiveDays { get; }

        /// <summary>Duration of current session in seconds.</summary>
        float CurrentSessionDuration { get; }

        /// <summary>Total play time across all sessions in seconds.</summary>
        float TotalPlayTime { get; }

        /// <summary>Whether this is the very first session.</summary>
        bool IsFirstSession { get; }

        /// <summary>Whether the player has played on a previous day.</summary>
        bool IsReturnPlayer { get; }

        /// <summary>Days since the first ever session.</summary>
        int DaysSinceInstall { get; }

        /// <summary>Record a new session start.</summary>
        void RecordSessionStart();

        /// <summary>Record session end and persist data.</summary>
        void RecordSessionEnd();

        /// <summary>Fired when a session starts.</summary>
        event Action<EngagementData> OnSessionStarted;

        /// <summary>Fired when a session ends.</summary>
        event Action<EngagementData> OnSessionEnded;

        /// <summary>Fired when a milestone session count is reached (1, 5, 10, 25, 50, 100).</summary>
        event Action<int> OnMilestoneReached;
    }
}
