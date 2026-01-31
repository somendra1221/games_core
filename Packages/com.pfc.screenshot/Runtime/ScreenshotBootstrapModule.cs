using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.Screenshot
{
    /// <summary>
    /// Bootstrap module for screenshot capture service.
    /// </summary>
    [Preserve]
    public class ScreenshotBootstrapModule : IBootstrapModule
    {
        public int Priority => 60; // Optional phase
        public string ModuleName => "Screenshot";
        public string RequiredDefine => null; // Always enabled

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            // ScreenshotService is a MonoBehaviour — needs a GameObject
            var go = new GameObject("[PFC Screenshot Service]");
            Object.DontDestroyOnLoad(go);
            var service = go.AddComponent<ScreenshotService>();

            ServiceLocator.Register<IScreenshotService>(service);

            UnityEngine.Debug.Log("[PFC.Screenshot] Screenshot service initialized.");
            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Screenshot] Screenshot initialization failed.");
        }
    }
}
