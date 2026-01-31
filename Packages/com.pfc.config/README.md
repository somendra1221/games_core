# PFC Config

Game configuration system with ScriptableObject-based settings and feature flags.

## Features

- **PFCGameConfig**: Central ScriptableObject for all game settings
- **Feature Flags**: Enable/disable features at compile-time and runtime
- **Platform-specific Keys**: Separate Appodeal keys for Android/iOS
- **Editor Window**: Easy configuration via PFC > Game Configuration menu

## Setup

1. Go to **PFC > Game Configuration** in Unity menu
2. Configure your game settings
3. Config is auto-saved to `Assets/Resources/PFCGameConfig.asset`

## Scripting Defines

Enable features by adding defines to Player Settings:
- `PFC_UGS` - Unity Gaming Services
- `PFC_APPODEAL` - Appodeal Ads
- `PFC_IAP` - In-App Purchases
- `PFC_REVIEW` - App Review Prompts
- `PFC_NOTIFS` - Local Notifications
- `PFC_UPDATE` - In-App Updates
- `PFC_DEBUG` - Debug Tools
