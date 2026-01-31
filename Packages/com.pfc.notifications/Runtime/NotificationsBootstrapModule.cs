using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Core.Bootstrap;
using UnityEngine;

namespace PFC.Notifications
{
    /// <summary>
    /// Bootstrap module for local notifications.
    /// </summary>
    public class NotificationsBootstrapModule : IBootstrapModule
    {
        public int Priority => 60; // Optional phase
        public string ModuleName => "Notifications";
        public string RequiredDefine => "PFC_NOTIFS";

        public Task<bool> InitializeAsync(CancellationToken cancellationToken)
        {
#if PFC_HAS_CONFIG
            if (!PFC.Config.FeatureManager.IsNotificationsEnabled)
            {
                Debug.Log("[PFC.Notifications] Notifications disabled in config, skipping.");
                return Task.FromResult(true);
            }
#endif

            var service = new UnityNotificationService();
            ServiceLocator.Register<INotificationService>(service);

            Debug.Log("[PFC.Notifications] Notification service initialized.");
            return Task.FromResult(true);
        }

        public void OnInitializationFailed()
        {
            Debug.LogError("[PFC.Notifications] Notification initialization failed.");
        }
    }
}
