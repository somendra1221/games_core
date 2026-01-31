using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.Config
{
    /// <summary>
    /// Bootstrap module that loads and validates game configuration.
    /// </summary>
    [Preserve]
    public class ConfigBootstrapModule : IBootstrapModule
    {
        public int Priority => 10; // Config phase
        public string ModuleName => "Config";
        public string RequiredDefine => null; // Always enabled

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            var config = PFCGameConfig.Instance;

            if (config == null)
            {
                UnityEngine.Debug.LogError("[PFC.Config] PFCGameConfig not found. Create one via PFC > Game Configuration menu.");
                return Task.FromResult(false);
            }

            // Validate configuration
            if (string.IsNullOrEmpty(config.GameId))
            {
                UnityEngine.Debug.LogWarning("[PFC.Config] GameId is not set in PFCGameConfig.");
            }

#if PFC_APPODEAL
            if (!config.HasAppodealKey)
            {
                UnityEngine.Debug.LogWarning("[PFC.Config] Appodeal is enabled but no app key is configured.");
            }
#endif

            UnityEngine.Debug.Log($"[PFC.Config] Loaded config for {config.GameName} v{config.GameVersion}");
            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Config] Configuration loading failed.");
        }
    }
}
