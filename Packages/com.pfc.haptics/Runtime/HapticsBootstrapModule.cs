using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;

namespace PFC.Haptics
{
    /// <summary>
    /// Bootstrap module for haptics service.
    /// </summary>
    [Preserve]
    public class HapticsBootstrapModule : IBootstrapModule
    {
        public int Priority => 60; // Optional services phase
        public string ModuleName => "Haptics";
        public string RequiredDefine => null; // Always available

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            var service = new HapticsService();
            ServiceLocator.Register<IHapticsService>(service);

            UnityEngine.Debug.Log("[PFC.Haptics] Haptics service initialized.");
            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Haptics] Haptics initialization failed.");
        }
    }
}
