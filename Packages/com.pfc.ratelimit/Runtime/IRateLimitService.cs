using System;
using PFC.Core;

namespace PFC.RateLimit
{
    /// <summary>
    /// Interface for rate limiting and cooldown management.
    /// </summary>
    public interface IRateLimitService : IService
    {
        /// <summary>Check if action can be executed (cooldown expired).</summary>
        bool CanExecute(string key);

        /// <summary>Execute action and start cooldown.</summary>
        void Execute(string key, TimeSpan cooldown);

        /// <summary>Get remaining time until cooldown expires.</summary>
        TimeSpan GetRemainingTime(string key);

        /// <summary>Get expiration time for a cooldown.</summary>
        DateTime GetExpirationTime(string key);

        /// <summary>Reset/clear a cooldown.</summary>
        void Reset(string key);

        /// <summary>Reset all cooldowns.</summary>
        void ResetAll();

        /// <summary>Check if a cooldown exists (even if expired).</summary>
        bool HasCooldown(string key);

        /// <summary>Get total duration of a cooldown.</summary>
        TimeSpan GetTotalDuration(string key);

        /// <summary>Fired when a cooldown expires.</summary>
        event Action<string> OnCooldownExpired;

        /// <summary>Fired when a cooldown starts.</summary>
        event Action<string, TimeSpan> OnCooldownStarted;
    }
}
