using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.Update
{
    /// <summary>
    /// Bootstrap module for in-app update service.
    /// </summary>
    public class UpdateBootstrapModule : IBootstrapModule
    {
        public int Priority => 55; // After remote config (40), before optional phase (60)
        public string ModuleName => "Update";
        public string RequiredDefine => "PFC_UPDATE";

        public async Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
#if PFC_HAS_CONFIG
            if (!PFC.Config.FeatureManager.IsUpdateEnabled)
            {
                Debug.Log("[PFC.Update] Update service disabled in config, skipping.");
                return true;
            }
#endif

            IUpdateService service;

#if UNITY_ANDROID
            service = new GooglePlayUpdateService();
#elif UNITY_IOS
            service = new AppStoreUpdateService();
#else
            Debug.Log("[PFC.Update] Update service not available on this platform.");
            return true;
#endif

            ServiceLocator.Register<IUpdateService>(service);

            // Auto-check for updates on startup if configured
            bool autoCheck = true;

#if PFC_HAS_CONFIG
            var config = PFC.Config.PFCGameConfig.Instance;
            if (config != null)
            {
                autoCheck = config.AutoCheckForUpdates;
            }
#endif

            if (autoCheck)
            {
                var result = await service.CheckForUpdateAsync(cancellationToken);
                if (result.Success && result.UpdateAvailable)
                {
                    Debug.Log($"[PFC.Update] Update available: {result.Info.Version}");

                    // If force update is required, trigger immediate update
                    if (result.Info.ShouldForceUpdate)
                    {
                        Debug.LogWarning("[PFC.Update] Force update required!");
                        // The game should handle this by showing an update dialog
                    }
                }
            }

            Debug.Log("[PFC.Update] Update service initialized.");
            return true;
        }

        public void OnInitializationFailed()
        {
            Debug.LogError("[PFC.Update] Update service initialization failed.");
        }
    }
}
