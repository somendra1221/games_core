using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.Notifications
{
    /// <summary>
    /// Interface for local notification service.
    /// </summary>
    public interface INotificationService : IService
    {
        /// <summary>Whether notifications are available on this platform.</summary>
        bool IsAvailable { get; }

        /// <summary>Whether user has granted notification permission.</summary>
        bool HasPermission { get; }

        /// <summary>Request notification permission from user.</summary>
        Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default);

        /// <summary>Schedule a local notification.</summary>
        /// <returns>Notification ID for cancellation.</returns>
        int Schedule(NotificationData notification);

        /// <summary>Cancel a scheduled notification by ID.</summary>
        void Cancel(int notificationId);

        /// <summary>Cancel all scheduled notifications.</summary>
        void CancelAll();

        /// <summary>Get all pending scheduled notifications.</summary>
        NotificationData[] GetScheduled();

        /// <summary>Fired when a notification is received while app is in foreground.</summary>
        event Action<NotificationData> OnNotificationReceived;

        /// <summary>Fired when app is opened from a notification.</summary>
        event Action<NotificationData> OnNotificationOpened;
    }

    /// <summary>
    /// Local notification data.
    /// </summary>
    [Serializable]
    public class NotificationData
    {
        /// <summary>Unique identifier (assigned on schedule).</summary>
        public int Id;

        /// <summary>Notification title.</summary>
        public string Title;

        /// <summary>Notification body text.</summary>
        public string Text;

        /// <summary>Time to fire the notification (UTC).</summary>
        public DateTime FireTime;

        /// <summary>Optional small icon name (Android).</summary>
        public string SmallIcon;

        /// <summary>Optional large icon name (Android).</summary>
        public string LargeIcon;

        /// <summary>Optional notification channel ID (Android).</summary>
        public string ChannelId;

        /// <summary>Optional badge number (iOS).</summary>
        public int BadgeNumber;

        /// <summary>Optional custom data payload.</summary>
        public string Data;

        /// <summary>Whether to repeat.</summary>
        public bool Repeats;

        /// <summary>Repeat interval if Repeats is true.</summary>
        public TimeSpan RepeatInterval;

        public static NotificationData Create(string title, string text, TimeSpan delay)
        {
            return new NotificationData
            {
                Title = title,
                Text = text,
                FireTime = DateTime.UtcNow + delay
            };
        }

        public static NotificationData CreateRepeating(string title, string text, TimeSpan delay, TimeSpan interval)
        {
            return new NotificationData
            {
                Title = title,
                Text = text,
                FireTime = DateTime.UtcNow + delay,
                Repeats = true,
                RepeatInterval = interval
            };
        }
    }
}
