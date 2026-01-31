using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.Analytics
{
    /// <summary>
    /// Bootstrap module for analytics.
    /// </summary>
    [Preserve]
    public class AnalyticsBootstrapModule : IBootstrapModule
    {
        public int Priority => 30; // Analytics phase (after UGS Core)
        public string ModuleName => "Analytics";
        public string RequiredDefine => "PFC_UGS";

        public async Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
#if PFC_HAS_CONFIG
            if (!PFC.Config.FeatureManager.IsAnalyticsEnabled)
            {
                UnityEngine.Debug.Log("[PFC.Analytics] Analytics disabled in config, skipping.");
                return true;
            }
#endif

            var analyticsService = new UGSAnalyticsService();
            ServiceLocator.Register<IAnalyticsService>(analyticsService);

            var success = await analyticsService.InitializeAsync(cancellationToken);

            if (success)
            {
                analyticsService.StartSession();
                UnityEngine.Debug.Log("[PFC.Analytics] Analytics initialized and session started.");
            }

            return success;
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Analytics] Analytics initialization failed.");
        }
    }
}
