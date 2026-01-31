using UnityEngine.Scripting;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.IAP
{
    /// <summary>
    /// Bootstrap module for IAP.
    /// </summary>
    [Preserve]
    public class IAPBootstrapModule : IBootstrapModule
    {
        public int Priority => 60; // Optional phase
        public string ModuleName => "IAP";
        public string RequiredDefine => "PFC_IAP";

        public async Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
#if PFC_HAS_CONFIG
            if (!PFC.Config.FeatureManager.IsIAPEnabled)
            {
                UnityEngine.Debug.Log("[PFC.IAP] IAP disabled in config, skipping.");
                return true;
            }
#endif

            var service = new UnityIAPService();
            ServiceLocator.Register<IIAPService>(service);

            // Note: Products should be configured elsewhere and passed to InitializeAsync
            // This is just a placeholder - actual initialization should happen when products are defined
            UnityEngine.Debug.Log("[PFC.IAP] IAP service registered. Call InitializeAsync with products to complete setup.");

            return await Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.IAP] IAP initialization failed.");
        }
    }
}
