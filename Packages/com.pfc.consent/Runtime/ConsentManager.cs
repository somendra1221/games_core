using System;
using UnityEngine;

namespace PFC.Consent
{
    /// <summary>
    /// Static utility for managing first-launch consent.
    /// </summary>
    public static class ConsentManager
    {
        private const string ConsentShownKey = "pfc_consent_shown";
        private const string ConsentAcceptedKey = "pfc_consent_accepted";

        /// <summary>Whether the consent dialog has been shown (user made a choice).</summary>
        public static bool HasConsented => PlayerPrefs.GetInt(ConsentShownKey, 0) == 1;

        /// <summary>Whether the user accepted consent.</summary>
        public static bool ConsentGiven => PlayerPrefs.GetInt(ConsentAcceptedKey, 0) == 1;

        /// <summary>
        /// Show the consent dialog if the user hasn't consented yet.
        /// </summary>
        /// <param name="onComplete">Callback with true if accepted, false if declined. Null if already consented.</param>
        public static void ShowIfNeeded(Action<bool> onComplete = null)
        {
            if (HasConsented)
            {
                UnityEngine.Debug.Log("[PFC.Consent] User already consented, skipping dialog.");
                onComplete?.Invoke(ConsentGiven);
                return;
            }

            string privacyUrl = "";
#if PFC_HAS_CONFIG
            var config = PFC.Config.PFCGameConfig.Instance;
            if (config != null)
            {
                privacyUrl = config.PrivacyPolicyUrl;
            }
#endif

            var dialogGO = new GameObject("[PFC Consent Dialog]");
            var dialog = dialogGO.AddComponent<ConsentDialog>();
            dialog.Initialize(privacyUrl, (accepted) =>
            {
                SaveConsent(accepted);
                onComplete?.Invoke(accepted);
            });
        }

        /// <summary>
        /// Reset consent state for testing.
        /// </summary>
        public static void Reset()
        {
            PlayerPrefs.DeleteKey(ConsentShownKey);
            PlayerPrefs.DeleteKey(ConsentAcceptedKey);
            PlayerPrefs.Save();
            UnityEngine.Debug.Log("[PFC.Consent] Consent state reset.");
        }

        internal static void SaveConsent(bool accepted)
        {
            PlayerPrefs.SetInt(ConsentShownKey, 1);
            PlayerPrefs.SetInt(ConsentAcceptedKey, accepted ? 1 : 0);
            PlayerPrefs.Save();

#if PFC_HAS_GDPR
            var gdprService = PFC.Core.ServiceLocator.Get<PFC.GDPR.IGDPRService>();
            if (gdprService != null)
            {
                gdprService.SetDataCollectionConsent(accepted);
            }
#endif

            UnityEngine.Debug.Log($"[PFC.Consent] Consent saved: {(accepted ? "Accepted" : "Declined")}");
        }
    }
}
