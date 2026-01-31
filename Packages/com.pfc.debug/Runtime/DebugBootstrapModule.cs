using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.Debug
{
    /// <summary>
    /// Bootstrap module for debug overlay.
    /// </summary>
    [Preserve]
    public class DebugBootstrapModule : IBootstrapModule
    {
        public int Priority => 70; // Last, after all other services
        public string ModuleName => "Debug";
        public string RequiredDefine => "PFC_DEBUG";

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            // Check if debug should be enabled
            bool enableDebug = UnityEngine.Debug.isDebugBuild;

#if PFC_HAS_CONFIG
            var config = PFC.Config.PFCGameConfig.Instance;
            if (config != null)
            {
                enableDebug = config.Features.EnableDebugOverlay;
            }
#endif

            if (!enableDebug)
            {
                UnityEngine.Debug.Log("[PFC.Debug] Debug overlay disabled in config.");
                return Task.FromResult(true);
            }

            // Create debug service
            var service = new DebugService();
            ServiceLocator.Register<IDebugService>(service);

            // Create debug overlay GameObject
            var overlayGo = new GameObject("[PFC Debug Overlay]");
            Object.DontDestroyOnLoad(overlayGo);
            overlayGo.AddComponent<DebugOverlay>();

            UnityEngine.Debug.Log("[PFC.Debug] Debug overlay initialized. Press ` to toggle.");
            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Debug] Debug initialization failed.");
        }
    }
}
