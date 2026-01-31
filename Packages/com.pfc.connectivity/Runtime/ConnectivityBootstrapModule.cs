using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;

namespace PFC.Connectivity
{
    /// <summary>
    /// Bootstrap module for connectivity monitoring service.
    /// </summary>
    [Preserve]
    public class ConnectivityBootstrapModule : IBootstrapModule
    {
        public int Priority => 60; // Optional services phase
        public string ModuleName => "Connectivity";
        public string RequiredDefine => null; // Always available

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            var service = new ConnectivityService();
            ServiceLocator.Register<IConnectivityService>(service);

            UnityEngine.Debug.Log("[PFC.Connectivity] Connectivity service initialized.");
            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Connectivity] Connectivity initialization failed.");
        }
    }
}
