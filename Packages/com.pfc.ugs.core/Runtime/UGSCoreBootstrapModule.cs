using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.UGS.Core
{
    /// <summary>
    /// Bootstrap module for UGS Core and Authentication.
    /// </summary>
    [Preserve]
    public class UGSCoreBootstrapModule : IBootstrapModule
    {
        public int Priority => 20; // UGS Core phase
        public string ModuleName => "UGS Core";
        public string RequiredDefine => "PFC_UGS";

        public async Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            var authService = new UGSAuthService();
            ServiceLocator.Register<IAuthService>(authService);

            var result = await authService.SignInAnonymouslyAsync(cancellationToken);

            if (result.Success)
            {
                UnityEngine.Debug.Log($"[PFC.UGS] Core initialized. Player ID: {result.PlayerId}");
                // Ads service user ID can be set by the consuming project
            }
            else
            {
                UnityEngine.Debug.LogError($"[PFC.UGS] Core initialization failed: {result.Error}");
            }

            return result.Success;
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.UGS] UGS Core initialization failed.");
        }
    }
}
