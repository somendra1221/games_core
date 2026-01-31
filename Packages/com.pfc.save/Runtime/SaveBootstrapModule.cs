using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.Save
{
    /// <summary>
    /// Bootstrap module that initializes the save system.
    /// </summary>
    public class SaveBootstrapModule : IBootstrapModule
    {
        public int Priority => 15; // After Config (10), before UGS (20)
        public string ModuleName => "Save";
        public string RequiredDefine => null; // Always enabled

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            // Check if save provider is already registered (e.g., by migration adapter)
            if (ServiceLocator.IsRegistered<ISaveProvider>())
            {
                Debug.Log("[PFC.Save] Save provider already registered (likely by migration adapter).");
                return Task.FromResult(true);
            }

            // Get config for save version
            int version = 1;
#if PFC_HAS_CONFIG
            var config = PFC.Config.PFCGameConfig.Instance;
            if (config != null)
            {
                version = config.SaveFormatVersion;
            }
#endif

            // Register default JSON save provider
            var provider = new JsonSaveProvider(
                currentVersion: version,
                subFolder: "saves",
                fileExtension: ".json",
                createBackups: true
            );

            ServiceLocator.Register<ISaveProvider>(provider);
            Debug.Log($"[PFC.Save] Initialized JsonSaveProvider v{version}");

            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            Debug.LogError("[PFC.Save] Save system initialization failed.");
        }
    }
}
