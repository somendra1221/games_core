using System;

namespace PFC.Consent
{
    /// <summary>
    /// Interface for custom consent implementations.
    /// </summary>
    public interface IConsentProvider
    {
        /// <summary>Whether the user has already given or declined consent.</summary>
        bool HasUserConsented { get; }

        /// <summary>Show the consent dialog and invoke callback with the result.</summary>
        void ShowConsentDialog(Action<bool> onResult);

        /// <summary>Reset consent state (for testing).</summary>
        void ResetConsent();
    }
}
