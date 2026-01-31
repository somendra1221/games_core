using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.Review
{
    /// <summary>
    /// Interface for in-app review service.
    /// </summary>
    public interface IReviewService : IService
    {
        /// <summary>Whether review prompt is available.</summary>
        bool IsAvailable { get; }

        /// <summary>Number of sessions since install.</summary>
        int SessionCount { get; }

        /// <summary>Highest level completed.</summary>
        int HighestLevelCompleted { get; }

        /// <summary>Check if review should be prompted based on conditions.</summary>
        bool ShouldPromptReview();

        /// <summary>Request in-app review.</summary>
        Task<ReviewResult> RequestReviewAsync(bool force = false, CancellationToken cancellationToken = default);

        /// <summary>Track level completion for review trigger.</summary>
        void OnLevelComplete(int levelNumber);

        /// <summary>Track session start for review trigger.</summary>
        void OnSessionStart();

        /// <summary>Reset review tracking (for testing).</summary>
        void Reset();

        /// <summary>Fired when review is requested.</summary>
        event Action OnReviewRequested;

        /// <summary>Fired when review completes.</summary>
        event Action<ReviewResult> OnReviewComplete;
    }

    /// <summary>
    /// Result of review request.
    /// </summary>
    public readonly struct ReviewResult
    {
        public bool Success { get; }
        public bool WasShown { get; }
        public string Error { get; }

        public static ReviewResult Succeeded(bool wasShown)
            => new ReviewResult(true, wasShown, null);

        public static ReviewResult Failed(string error)
            => new ReviewResult(false, false, error);

        private ReviewResult(bool success, bool wasShown, string error)
        {
            Success = success;
            WasShown = wasShown;
            Error = error;
        }
    }
}
