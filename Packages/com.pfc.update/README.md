# PFC Update

In-app update support for Google Play and App Store.

## Requirements

Add `PFC_UPDATE` to Scripting Define Symbols.

## Features

- **Google Play In-App Updates**: Immediate and flexible update modes
- **App Store Version Check**: Check for updates and redirect to store
- **Force Update**: Block app until update is installed
- **Remote Config Integration**: Control min version remotely

## Usage

```csharp
var update = ServiceLocator.Get<IUpdateService>();

// Check for update
var info = await update.CheckForUpdateAsync();
if (info.IsUpdateAvailable)
{
    if (info.IsForceUpdate)
    {
        // Show blocking UI
        await update.StartImmediateUpdateAsync();
    }
    else
    {
        // Show optional prompt
        var userWants = await ShowUpdatePrompt(info);
        if (userWants)
        {
            await update.StartFlexibleUpdateAsync();
        }
    }
}

// Check update progress (flexible mode)
update.OnDownloadProgress += (progress) => {
    progressBar.value = progress;
};

// Complete flexible update (after download)
await update.CompleteUpdateAsync();
```

## Update Modes

- **Immediate**: Full-screen blocking update (force updates)
- **Flexible**: Background download with user prompt to install

## Remote Config Keys

- `min_app_version` - Minimum required version
- `force_update` - Whether to force the update
- `update_message` - Custom message to show
