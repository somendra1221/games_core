using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;

namespace PFC.GDPR
{
    /// <summary>
    /// Bootstrap module for GDPR compliance service.
    /// </summary>
    [Preserve]
    public class GDPRBootstrapModule : IBootstrapModule
    {
        public int Priority => 60; // Optional services phase
        public string ModuleName => "GDPR";
        public string RequiredDefine => null; // Always available

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            var service = new GDPRService();
            ServiceLocator.Register<IGDPRService>(service);

            UnityEngine.Debug.Log("[PFC.GDPR] GDPR service initialized.");
            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.GDPR] GDPR initialization failed.");
        }
    }
}
