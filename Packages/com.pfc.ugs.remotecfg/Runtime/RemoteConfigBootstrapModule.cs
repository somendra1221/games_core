using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.RemoteConfig
{
    /// <summary>
    /// Bootstrap module for Remote Config.
    /// </summary>
    [Preserve]
    public class RemoteConfigBootstrapModule : IBootstrapModule
    {
        public int Priority => 40; // Remote Config phase
        public string ModuleName => "Remote Config";
        public string RequiredDefine => "PFC_UGS";

        public async Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
#if PFC_HAS_CONFIG
            if (!PFC.Config.FeatureManager.IsRemoteConfigEnabled)
            {
                UnityEngine.Debug.Log("[PFC.RemoteConfig] Remote Config disabled in config, skipping.");
                return true;
            }
#endif

            var service = new UGSRemoteConfigService();
            ServiceLocator.Register<IRemoteConfigService>(service);

            // Fetch config
            var success = await service.FetchAsync(cancellationToken);

            if (success)
            {
                UnityEngine.Debug.Log("[PFC.RemoteConfig] Remote Config initialized and fetched.");
            }
            else
            {
                UnityEngine.Debug.LogWarning("[PFC.RemoteConfig] Remote Config fetch failed, using cached/defaults.");
            }

            // Return true even if fetch failed - we can use cached values
            return true;
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.RemoteConfig] Remote Config initialization failed.");
        }
    }
}
