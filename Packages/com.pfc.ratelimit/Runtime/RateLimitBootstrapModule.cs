using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;

namespace PFC.RateLimit
{
    /// <summary>
    /// Bootstrap module for rate limiting service.
    /// </summary>
    [Preserve]
    public class RateLimitBootstrapModule : IBootstrapModule
    {
        public int Priority => 60; // Optional services phase
        public string ModuleName => "RateLimit";
        public string RequiredDefine => null; // Always available

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            var service = new RateLimitService();
            ServiceLocator.Register<IRateLimitService>(service);

            UnityEngine.Debug.Log("[PFC.RateLimit] RateLimit service initialized.");
            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.RateLimit] RateLimit initialization failed.");
        }
    }
}
