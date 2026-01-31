using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.Analytics
{
    /// <summary>
    /// Interface for analytics services.
    /// </summary>
    public interface IAnalyticsService : IService
    {
        /// <summary>User ID for analytics.</summary>
        string UserId { get; }

        /// <summary>Initialize analytics service.</summary>
        Task<bool> InitializeAsync(CancellationToken cancellationToken = default);

        // Core tracking
        /// <summary>Track a custom event.</summary>
        void TrackEvent(string eventName);

        /// <summary>Track a custom event with parameters.</summary>
        void TrackEvent(string eventName, Dictionary<string, object> parameters);

        // Level events
        /// <summary>Track level start.</summary>
        void TrackLevelStart(int levelNumber, string levelName = null);

        /// <summary>Track level completion.</summary>
        void TrackLevelComplete(int levelNumber, int score = 0, float duration = 0);

        /// <summary>Track level failure.</summary>
        void TrackLevelFail(int levelNumber, string reason = null);

        // Tutorial events
        /// <summary>Track tutorial start.</summary>
        void TrackTutorialStart();

        /// <summary>Track tutorial step.</summary>
        void TrackTutorialStep(int step, string stepName = null);

        /// <summary>Track tutorial completion.</summary>
        void TrackTutorialComplete();

        /// <summary>Track tutorial skip.</summary>
        void TrackTutorialSkip(int atStep);

        // Economy events
        /// <summary>Track purchase.</summary>
        void TrackPurchase(string productId, decimal price, string currency, bool success);

        /// <summary>Track virtual currency earned.</summary>
        void TrackCurrencyEarned(string currencyType, int amount, string source);

        /// <summary>Track virtual currency spent.</summary>
        void TrackCurrencySpent(string currencyType, int amount, string itemType, string itemId);

        // Ad events
        /// <summary>Track ad impression.</summary>
        void TrackAdImpression(AdType type, string network, double revenue);

        /// <summary>Track ad click.</summary>
        void TrackAdClick(AdType type, string network);

        // UI events
        /// <summary>Track button click.</summary>
        void TrackButtonClick(string buttonName, string screen = null);

        /// <summary>Track screen view.</summary>
        void TrackScreenView(string screenName);

        // User properties
        /// <summary>Set user property (string).</summary>
        void SetUserProperty(string key, string value);

        /// <summary>Set user property (int).</summary>
        void SetUserProperty(string key, int value);

        /// <summary>Set user property (float).</summary>
        void SetUserProperty(string key, float value);

        /// <summary>Set user property (bool).</summary>
        void SetUserProperty(string key, bool value);

        // Session management
        /// <summary>Start a new session.</summary>
        void StartSession();

        /// <summary>End the current session.</summary>
        void EndSession();

        /// <summary>Flush pending events to server.</summary>
        void Flush();
    }
}
