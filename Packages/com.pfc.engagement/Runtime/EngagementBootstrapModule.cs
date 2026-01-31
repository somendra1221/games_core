using UnityEngine;
using UnityEngine.Scripting;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;

namespace PFC.Engagement
{
    /// <summary>
    /// Bootstrap module for engagement tracking.
    /// </summary>
    [Preserve]
    public class EngagementBootstrapModule : IBootstrapModule
    {
        public int Priority => 60; // Optional phase
        public string ModuleName => "Engagement";
        public string RequiredDefine => null; // Always enabled

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            var service = new EngagementService();
            ServiceLocator.Register<IEngagementService>(service);

            service.RecordSessionStart();

            // Create a helper MonoBehaviour to track app lifecycle
            var helperGO = new GameObject("[PFC.Engagement]");
            Object.DontDestroyOnLoad(helperGO);
            helperGO.hideFlags = HideFlags.HideInHierarchy;
            var helper = helperGO.AddComponent<EngagementLifecycleHelper>();
            helper.Initialize(service);

            UnityEngine.Debug.Log("[PFC.Engagement] Engagement service initialized.");
            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            UnityEngine.Debug.LogError("[PFC.Engagement] Engagement initialization failed.");
        }
    }

    /// <summary>
    /// Hidden MonoBehaviour that hooks into app lifecycle to record session end
    /// and track pause/resume for accurate play time.
    /// </summary>
    internal class EngagementLifecycleHelper : MonoBehaviour
    {
        private EngagementService _service;

        public void Initialize(EngagementService service)
        {
            _service = service;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (_service == null) return;

            if (pauseStatus)
            {
                // App going to background — save accumulated time
                _service.RecordSessionEnd();
            }
            else
            {
                // App resuming — restart session timer (won't increment session count)
                _service.RecordSessionStart();
            }
        }

        private void OnApplicationQuit()
        {
            if (_service == null) return;
            _service.RecordSessionEnd();
            UnityEngine.Debug.Log("[PFC.Engagement] App quit — session saved.");
        }
    }
}
