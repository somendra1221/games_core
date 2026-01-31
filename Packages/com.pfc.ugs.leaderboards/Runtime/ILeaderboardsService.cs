using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.Leaderboards
{
    /// <summary>
    /// Interface for leaderboards and achievements service.
    /// </summary>
    public interface ILeaderboardsService : IService
    {
        /// <summary>Whether the device is online.</summary>
        bool IsOnline { get; }

        /// <summary>Number of pending offline submissions.</summary>
        int PendingQueueCount { get; }

        // Score submission
        /// <summary>Submit a score to a leaderboard.</summary>
        Task<LeaderboardResult> SubmitScoreAsync(string leaderboardId, long score, CancellationToken cancellationToken = default);

        // Score retrieval
        /// <summary>Get the current player's score.</summary>
        Task<LeaderboardResult<LeaderboardEntry>> GetPlayerScoreAsync(string leaderboardId, CancellationToken cancellationToken = default);

        /// <summary>Get top scores.</summary>
        Task<LeaderboardResult<LeaderboardPage>> GetScoresAsync(string leaderboardId, int offset = 0, int limit = 10, CancellationToken cancellationToken = default);

        /// <summary>Get scores around the current player.</summary>
        Task<LeaderboardResult<LeaderboardPage>> GetScoresAroundPlayerAsync(string leaderboardId, int range = 5, CancellationToken cancellationToken = default);

        // Achievements
        /// <summary>Unlock an achievement.</summary>
        Task<AchievementResult> UnlockAchievementAsync(string achievementId, CancellationToken cancellationToken = default);

        /// <summary>Increment progress on an achievement.</summary>
        Task<AchievementResult> IncrementAchievementAsync(string achievementId, int steps = 1, CancellationToken cancellationToken = default);

        /// <summary>Get all achievements.</summary>
        Task<AchievementResult<List<Achievement>>> GetAchievementsAsync(CancellationToken cancellationToken = default);

        // Offline queue management
        /// <summary>Process pending offline submissions.</summary>
        Task ProcessOfflineQueueAsync();

        /// <summary>Clear the offline queue.</summary>
        void ClearOfflineQueue();

        // Events
        /// <summary>Fired when a score is successfully submitted.</summary>
        event Action<string, long> OnScoreSubmitted;

        /// <summary>Fired when an achievement is unlocked.</summary>
        event Action<string> OnAchievementUnlocked;

        /// <summary>Fired when the offline queue is processed.</summary>
        event Action OnQueueProcessed;

        /// <summary>Fired when an error occurs.</summary>
        event Action<string> OnError;
    }
}
