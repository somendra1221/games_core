using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.Leaderboards
{
    /// <summary>
    /// Bootstrap module for leaderboards.
    /// </summary>
    [Preserve]
    public class LeaderboardsBootstrapModule : IBootstrapModule
    {
        public int Priority => 35; // After Analytics (30), before Remote Config (40)
        public string ModuleName => "Leaderboards";
        public string RequiredDefine => "PFC_UGS";

        public async Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
#if PFC_HAS_CONFIG
            if (!PFC.Config.FeatureManager.IsLeaderboardsEnabled)
            {
                UnityEngine.Debug.Log("[PFC.Leaderboards] Leaderboards disabled in config, skipping.");
                return true;
            }
#endif

            var service = new UGSLeaderboardsService();
            ServiceLocator.Register<ILeaderboardsService>(service);

            // Process any pending offline scores
            await service.ProcessOfflineQueueAsync();

            UnityEngine.Debug.Log("[PFC.Leaderboards] Leaderboards initialized.");
            return true;
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Leaderboards] Leaderboards initialization failed.");
        }
    }
}
