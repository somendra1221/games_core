# PFC Core Integration Guide

## Quick Start

### 1. Add Packages to manifest.json

Add to your `Packages/manifest.json`:

```json
{
    "dependencies": {
        "com.pfc.core": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.core#v1.0.0",
        "com.pfc.config": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.config#v1.0.0",
        "com.pfc.save": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.save#v1.0.0"
    }
}
```

### 2. Create Game Configuration

1. Open Unity
2. Go to **PFC > Game Configuration** in the menu
3. Configure your game settings
4. Config is saved to `Assets/Resources/PFCGameConfig.asset`

### 3. Enable Features

Add scripting defines in **Player Settings > Scripting Define Symbols**:

| Define | Feature |
|--------|---------|
| `PFC_UGS` | Unity Gaming Services (Analytics, Leaderboards, Remote Config) |
| `PFC_APPODEAL` | Appodeal Ads |
| `PFC_IAP` | In-App Purchases |
| `PFC_REVIEW` | App Review Prompts |
| `PFC_NOTIFS` | Local Notifications |
| `PFC_UPDATE` | In-App Updates |
| `PFC_DEBUG` | Debug Console |

### 4. Wait for Services

```csharp
using PFC.Core.Bootstrap;

public class GameManager : MonoBehaviour
{
    void Start()
    {
        if (PFCBootstrap.Instance.IsInitialized)
        {
            OnServicesReady();
        }
        else
        {
            PFCBootstrap.OnServicesReady += OnServicesReady;
        }
    }

    void OnServicesReady()
    {
        Debug.Log("All PFC services ready!");
        // Start your game
    }
}
```

---

## Package Dependencies

### Minimal Setup (New Projects)
```json
{
    "com.pfc.core": "...",
    "com.pfc.config": "...",
    "com.pfc.save": "..."
}
```

### With Analytics
```json
{
    "com.pfc.core": "...",
    "com.pfc.config": "...",
    "com.pfc.save": "...",
    "com.pfc.ugs.core": "...",
    "com.pfc.ugs.analytics": "..."
}
```
Also install: `com.unity.services.core`, `com.unity.services.authentication`, `com.unity.services.analytics`

### With Ads
```json
{
    "com.pfc.core": "...",
    "com.pfc.config": "...",
    "com.pfc.ads.appodeal": "..."
}
```
Also install: Appodeal SDK in `Assets/Appodeal/`

### Full Setup
```json
{
    "com.pfc.core": "...",
    "com.pfc.config": "...",
    "com.pfc.save": "...",
    "com.pfc.ugs.core": "...",
    "com.pfc.ugs.analytics": "...",
    "com.pfc.ugs.leaderboards": "...",
    "com.pfc.ugs.remotecfg": "...",
    "com.pfc.ads.appodeal": "...",
    "com.pfc.iap": "...",
    "com.pfc.review": "...",
    "com.pfc.notifications": "...",
    "com.pfc.update": "...",
    "com.pfc.debug": "..."
}
```

---

## Using Services

### Save System

```csharp
using PFC.Core;
using PFC.Save;

// Get the save provider
var save = ServiceLocator.Get<ISaveProvider>();

// Define your save data
[Serializable]
public class PlayerData
{
    public int Coins;
    public int HighScore;
    public List<int> UnlockedLevels;
}

// Save
var data = new PlayerData { Coins = 100, HighScore = 5000 };
await save.SaveAsync("player", data);

// Load
var result = await save.LoadAsync<PlayerData>("player");
if (result.Success)
{
    ApplyData(result.Data);
}

// Check migration
if (result.WasMigrated)
{
    Debug.Log($"Migrated from v{result.LoadedVersion}");
    await save.SaveAsync("player", result.Data); // Save migrated data
}
```

### Ads

```csharp
using PFC.Core;
using PFC.Ads;

var ads = ServiceLocator.Get<IAdsService>();

// Show rewarded ad
if (ads.IsRewardedReady)
{
    var result = await ads.ShowRewardedAsync("double_coins");
    if (result.WasRewarded)
    {
        GrantDoubleCoins();
    }
}

// Show interstitial
if (ads.CanShowInterstitial())
{
    await ads.ShowInterstitialAsync("level_complete");
}

// Banner
ads.ShowBanner(BannerPosition.Bottom);
```

### Analytics

```csharp
using PFC.Core;
using PFC.Analytics;

var analytics = ServiceLocator.Get<IAnalyticsService>();

// Level tracking
analytics.TrackLevelStart(levelNumber: 5);
analytics.TrackLevelComplete(levelNumber: 5, score: 1500, duration: 120f);

// Custom events
analytics.TrackEvent("item_collected", new Dictionary<string, object>
{
    { "item_type", "gem" },
    { "item_id", "ruby" },
    { "count", 5 }
});
```

---

## Migrating Existing Projects

### Step 1: Add Migration Package

```json
{
    "com.pfc.migration": "..."
}
```

### Step 2: Create Bootstrap with Legacy Adapter

```csharp
using PFC.Core;
using PFC.Save;
using PFC.Migration.Adapters;

public class LegacyBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        // If your game used PlayerPrefs:
        var adapter = new LegacyPlayerPrefsSaveAdapter(currentVersion: 2);

        // Or if your game used custom JSON files:
        // var adapter = new LegacyJsonFileSaveAdapter(
        //     currentVersion: 2,
        //     basePath: Application.persistentDataPath + "/saves",
        //     fileExtension: ".sav"
        // );

        // Register migrations
        adapter.RegisterMigration<PlayerData>(1, 2, data =>
        {
            // v1 -> v2: Added UnlockedLevels field
            data.UnlockedLevels ??= new List<int> { 1 };
            return data;
        });

        ServiceLocator.Register<ISaveProvider>(adapter);
    }
}
```

### Step 3: Gradually Replace Old Calls

**Old code:**
```csharp
PlayerPrefs.SetInt("coins", coins);
PlayerPrefs.Save();
```

**Using shim (minimal change):**
```csharp
using PFC.Migration.Shims;

SaveShim.SaveInt("coins", coins);
```

**Using new API (final):**
```csharp
var save = ServiceLocator.Get<ISaveProvider>();
await save.SaveAsync("player", playerData);
```

---

## Versioning Strategy

### Semantic Versioning

All packages follow semver: `MAJOR.MINOR.PATCH`

- **MAJOR**: Breaking API changes
- **MINOR**: New features (backwards compatible)
- **PATCH**: Bug fixes

### Updating Projects

1. **Test first**: Update 2-3 pilot projects
2. **Batch update**: Use script to update manifest.json across repos
3. **Version lock**: Pin specific versions in production

```bash
# Example: Update all projects to v1.2.0
find . -name "manifest.json" -exec sed -i 's/#v1\.[0-9]*\.[0-9]*/#v1.2.0/g' {} \;
```

### Breaking Changes

When upgrading major versions, check `CHANGELOG.md` for migration notes.

---

## Project Structure

```
YourGame/
├── Assets/
│   ├── Appodeal/              # Native SDK (NOT in packages)
│   ├── Plugins/
│   │   ├── Android/
│   │   └── iOS/
│   ├── Resources/
│   │   └── PFCGameConfig.asset
│   └── Scripts/
│       └── GameManager.cs
├── Packages/
│   └── manifest.json          # Package references
└── ProjectSettings/
    └── ProjectSettings.asset  # Scripting defines
```

---

## Troubleshooting

### "Service not found"
- Check scripting defines are set
- Ensure bootstrap has completed (`PFCBootstrap.IsInitialized`)
- Verify package is in manifest.json

### "Appodeal not initializing"
- Verify Appodeal SDK is in `Assets/Appodeal/`
- Check app key is configured in PFCGameConfig
- Ensure `PFC_APPODEAL` define is set

### "Save data corrupted"
- Check for backup files (`.backup.json`)
- Verify migration handlers are registered
- Check Unity version compatibility

### Build errors
- Clean Library folder
- Reimport packages
- Check for duplicate assembly definitions
