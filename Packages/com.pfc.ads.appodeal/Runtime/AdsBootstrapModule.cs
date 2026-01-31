using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.Ads
{
    /// <summary>
    /// Bootstrap module for initializing ads.
    /// </summary>
    [Preserve]
    public class AdsBootstrapModule : IBootstrapModule
    {
        public int Priority => 50; // Ads phase
        public string ModuleName => "Ads";
        public string RequiredDefine => "PFC_APPODEAL";

        public async Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            // Check feature flag
#if PFC_HAS_CONFIG
            if (!PFC.Config.FeatureManager.IsAdsEnabled)
            {
                UnityEngine.Debug.Log("[PFC.Ads] Ads disabled in config, skipping.");
                return true;
            }
#endif

            var adsService = new AppodealAdsService();
            ServiceLocator.Register<IAdsService>(adsService);

            // Step 1: Request iOS ATT permission BEFORE initializing ads
#if UNITY_IOS
            var attStatus = await adsService.RequestTrackingAuthorizationAsync(cancellationToken);
            UnityEngine.Debug.Log($"[PFC.Ads] iOS ATT authorization: {attStatus}");
#endif

            // Step 2: Restore saved consent status
            adsService.RestoreConsentStatus();

            // Step 3: Apply default consent if none saved and configured to do so
#if PFC_HAS_CONFIG
            if (adsService.ConsentStatus == ConsentStatus.Unknown)
            {
                var config = PFC.Config.PFCGameConfig.Instance;
                if (config != null && config.DefaultToNonPersonalized)
                {
                    UnityEngine.Debug.Log("[PFC.Ads] No consent saved, defaulting to non-personalized ads.");
                    adsService.UpdateGDPRConsent(false);
                }
            }
#endif

            // Step 4: Initialize Appodeal
            var success = await adsService.InitializeAsync(cancellationToken);

            if (success)
            {
                UnityEngine.Debug.Log("[PFC.Ads] Ads initialized successfully.");
            }

            return success;
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Ads] Ads initialization failed.");
        }
    }
}
