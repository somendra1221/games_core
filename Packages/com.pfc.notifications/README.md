# PFC Notifications

Local notifications with scheduling and permission handling.

## Requirements

1. Add `PFC_NOTIFS` to Scripting Define Symbols
2. Install `com.unity.mobile.notifications`

## Features

- **Local Notifications**: Schedule notifications from the app
- **Permission Handling**: Request and track permission status
- **Cancellation**: Cancel specific or all notifications
- **Repeating**: Daily/weekly repeating notifications

## Usage

```csharp
var notifs = ServiceLocator.Get<INotificationService>();

// Request permission (required on iOS)
var granted = await notifs.RequestPermissionAsync();

// Schedule notification
var notification = new LocalNotification
{
    Title = "Come back!",
    Body = "Your energy is full!",
    FireTime = DateTime.Now.AddHours(4),
    SmallIcon = "icon_small",
    LargeIcon = "icon_large"
};
int id = notifs.Schedule(notification);

// Cancel
notifs.Cancel(id);
notifs.CancelAll();

// Check if app was launched from notification
if (notifs.WasLaunchedFromNotification(out var data))
{
    HandleNotificationData(data);
}
```

## Common Use Cases

- Energy refill reminders
- Daily login bonuses
- Event start/end reminders
- Comeback notifications
