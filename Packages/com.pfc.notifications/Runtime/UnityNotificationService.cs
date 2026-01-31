using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

#if UNITY_ANDROID && UNITY_NOTIFICATIONS
using Unity.Notifications.Android;
#endif

#if UNITY_IOS && UNITY_NOTIFICATIONS
using Unity.Notifications.iOS;
#endif

namespace PFC.Notifications
{
    /// <summary>
    /// Local notification service using Unity Mobile Notifications.
    /// Requires com.unity.mobile.notifications package.
    /// </summary>
    [Preserve]
    [Service(typeof(INotificationService))]
    public class UnityNotificationService : INotificationService
    {
        public bool IsInitialized { get; private set; }

#if (UNITY_ANDROID || UNITY_IOS) && UNITY_NOTIFICATIONS
        public bool IsAvailable => true;
#else
        public bool IsAvailable => false;
#endif

        public bool HasPermission { get; private set; }

        public event Action<NotificationData> OnNotificationReceived;
        public event Action<NotificationData> OnNotificationOpened;

        private int _nextNotificationId = 1;
        private readonly Dictionary<int, NotificationData> _scheduledNotifications = new Dictionary<int, NotificationData>();

        private const string DefaultChannelId = "pfc_default";
        private const string DefaultChannelName = "Game Notifications";

        public UnityNotificationService()
        {
            Initialize();
        }

        private void Initialize()
        {
#if UNITY_ANDROID && UNITY_NOTIFICATIONS
            InitializeAndroid();
#elif UNITY_IOS && UNITY_NOTIFICATIONS
            InitializeiOS();
#endif

            IsInitialized = true;
        }

#if UNITY_ANDROID && UNITY_NOTIFICATIONS
        private void InitializeAndroid()
        {
            // Create default notification channel
            var channel = new AndroidNotificationChannel
            {
                Id = DefaultChannelId,
                Name = DefaultChannelName,
                Importance = Importance.Default,
                Description = "Game notifications"
            };
            AndroidNotificationCenter.RegisterNotificationChannel(channel);

            // Check permission (Android 13+)
            HasPermission = AndroidNotificationCenter.UserPermissionToPost != PermissionStatus.Denied;

            // Handle notification received
            AndroidNotificationCenter.OnNotificationReceived += OnAndroidNotificationReceived;
        }

        private void OnAndroidNotificationReceived(AndroidNotificationIntentData data)
        {
            var notificationData = ConvertFromAndroid(data.Id, data.Notification);
            OnNotificationReceived?.Invoke(notificationData);
        }

        private NotificationData ConvertFromAndroid(int id, AndroidNotification notification)
        {
            return new NotificationData
            {
                Id = id,
                Title = notification.Title,
                Text = notification.Text,
                FireTime = notification.FireTime,
                SmallIcon = notification.SmallIcon,
                LargeIcon = notification.LargeIcon,
                Data = notification.IntentData
            };
        }
#endif

#if UNITY_IOS && UNITY_NOTIFICATIONS
        private void InitializeiOS()
        {
            // Check last response
            var lastResponse = iOSNotificationCenter.GetLastRespondedNotification();
            if (lastResponse != null)
            {
                var notificationData = ConvertFromiOS(lastResponse);
                OnNotificationOpened?.Invoke(notificationData);
            }

            // Permission will be requested via RequestPermissionAsync
            HasPermission = false;
        }

        private NotificationData ConvertFromiOS(iOSNotification notification)
        {
            return new NotificationData
            {
                Id = notification.Identifier.GetHashCode(),
                Title = notification.Title,
                Text = notification.Body,
                BadgeNumber = notification.Badge,
                Data = notification.Data
            };
        }
#endif

        public async Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default)
        {
            if (!IsAvailable)
            {
                return false;
            }

#if UNITY_ANDROID && UNITY_NOTIFICATIONS
            var request = new PermissionRequest();
            while (request.Status == PermissionStatus.RequestPending)
            {
                await Task.Yield();
                if (cancellationToken.IsCancellationRequested)
                {
                    return false;
                }
            }
            HasPermission = request.Status == PermissionStatus.Allowed;
            return HasPermission;
#elif UNITY_IOS && UNITY_NOTIFICATIONS
            using (var request = new AuthorizationRequest(
                AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound,
                true))
            {
                while (!request.IsFinished)
                {
                    await Task.Yield();
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return false;
                    }
                }
                HasPermission = request.Granted;
                return HasPermission;
            }
#else
            await Task.CompletedTask;
            return false;
#endif
        }

        public int Schedule(NotificationData notification)
        {
            if (!IsAvailable || !HasPermission)
            {
                UnityEngine.Debug.LogWarning("[PFC.Notifications] Cannot schedule: not available or no permission.");
                return -1;
            }

            notification.Id = _nextNotificationId++;

#if UNITY_ANDROID && UNITY_NOTIFICATIONS
            var androidNotification = new AndroidNotification
            {
                Title = notification.Title,
                Text = notification.Text,
                FireTime = notification.FireTime,
                SmallIcon = string.IsNullOrEmpty(notification.SmallIcon) ? "icon_0" : notification.SmallIcon,
                LargeIcon = notification.LargeIcon,
                IntentData = notification.Data
            };

            if (notification.Repeats && notification.RepeatInterval.TotalSeconds > 0)
            {
                androidNotification.RepeatInterval = notification.RepeatInterval;
            }

            var channelId = string.IsNullOrEmpty(notification.ChannelId) ? DefaultChannelId : notification.ChannelId;
            AndroidNotificationCenter.SendNotification(androidNotification, channelId);
#elif UNITY_IOS && UNITY_NOTIFICATIONS
            var iOSNotification = new iOSNotification
            {
                Identifier = notification.Id.ToString(),
                Title = notification.Title,
                Body = notification.Text,
                Badge = notification.BadgeNumber,
                Data = notification.Data,
                ShowInForeground = true,
                ForegroundPresentationOption = PresentationOption.Alert | PresentationOption.Badge | PresentationOption.Sound
            };

            var timeTrigger = new iOSNotificationTimeIntervalTrigger
            {
                TimeInterval = notification.FireTime - DateTime.UtcNow,
                Repeats = notification.Repeats
            };
            iOSNotification.Trigger = timeTrigger;

            iOSNotificationCenter.ScheduleNotification(iOSNotification);
#endif

            _scheduledNotifications[notification.Id] = notification;

            // Analytics tracking can be done by the consuming project

            UnityEngine.Debug.Log($"[PFC.Notifications] Scheduled notification {notification.Id}: {notification.Title}");
            return notification.Id;
        }

        public void Cancel(int notificationId)
        {
            if (!IsAvailable) return;

#if UNITY_ANDROID && UNITY_NOTIFICATIONS
            AndroidNotificationCenter.CancelNotification(notificationId);
#elif UNITY_IOS && UNITY_NOTIFICATIONS
            iOSNotificationCenter.RemoveScheduledNotification(notificationId.ToString());
#endif

            _scheduledNotifications.Remove(notificationId);
            UnityEngine.Debug.Log($"[PFC.Notifications] Cancelled notification {notificationId}");
        }

        public void CancelAll()
        {
            if (!IsAvailable) return;

#if UNITY_ANDROID && UNITY_NOTIFICATIONS
            AndroidNotificationCenter.CancelAllNotifications();
#elif UNITY_IOS && UNITY_NOTIFICATIONS
            iOSNotificationCenter.RemoveAllScheduledNotifications();
#endif

            _scheduledNotifications.Clear();
            UnityEngine.Debug.Log("[PFC.Notifications] Cancelled all notifications");
        }

        public NotificationData[] GetScheduled()
        {
            var result = new NotificationData[_scheduledNotifications.Count];
            _scheduledNotifications.Values.CopyTo(result, 0);
            return result;
        }
    }
}
