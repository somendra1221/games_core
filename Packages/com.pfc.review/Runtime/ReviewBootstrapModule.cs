using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.Review
{
    /// <summary>
    /// Bootstrap module for in-app review.
    /// </summary>
    [Preserve]
    public class ReviewBootstrapModule : IBootstrapModule
    {
        public int Priority => 60; // Optional phase
        public string ModuleName => "Review";
        public string RequiredDefine => "PFC_REVIEW";

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
#if PFC_HAS_CONFIG
            if (!PFC.Config.FeatureManager.IsReviewEnabled)
            {
                UnityEngine.Debug.Log("[PFC.Review] Review disabled in config, skipping.");
                return Task.FromResult(true);
            }
#endif

            var service = new NativeReviewService();
            ServiceLocator.Register<IReviewService>(service);

            // Track session start
            service.OnSessionStart();

            UnityEngine.Debug.Log("[PFC.Review] Review service initialized.");
            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Review] Review initialization failed.");
        }
    }
}
