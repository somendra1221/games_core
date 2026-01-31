# PFC Debug

Debug overlay, service inspector, and cheat tools for development.

## Requirements

Add `PFC_DEBUG` to Scripting Define Symbols.

**Important**: Remove `PFC_DEBUG` for production builds!

## Features

- **Debug Overlay**: On-screen console and controls
- **Service Inspector**: View status of all PFC services
- **Log Viewer**: Filter and search logs
- **Cheat Commands**: Quick testing shortcuts

## Activation

Triple-tap in corner or shake device to show overlay.

## Built-in Commands

```
// Save system
save.clear          - Clear all saves
save.export         - Export save to clipboard
save.import <json>  - Import save from JSON

// Ads
ads.show rewarded   - Force show rewarded
ads.show inter      - Force show interstitial
ads.reset           - Reset ad state

// Economy (game must implement)
coins.add 1000      - Add coins
gems.add 100        - Add gems

// Level
level.unlock all    - Unlock all levels
level.skip          - Skip current level

// Remote config
config.refresh      - Force fetch remote config
config.dump         - Print all config values
```

## Custom Commands

```csharp
DebugConsole.RegisterCommand("mycommand", args => {
    // Handle command
    return "Result message";
});
```
