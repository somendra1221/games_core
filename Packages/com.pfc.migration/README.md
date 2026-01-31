# PFC Migration

Adapters and shims for migrating legacy game templates to PFC Core.

## Purpose

This package helps existing games adopt PFC Core gradually without rewriting all code at once.

## Adapters

### LegacyPlayerPrefsSaveAdapter

Wraps PlayerPrefs-based saves to ISaveProvider:

```csharp
var adapter = new LegacyPlayerPrefsSaveAdapter();
ServiceLocator.Register<ISaveProvider>(adapter);

// Now all PFC save calls use PlayerPrefs under the hood
```

### LegacyJsonFileSaveAdapter

Wraps existing JSON file saves with custom paths:

```csharp
var adapter = new LegacyJsonFileSaveAdapter(
    legacyBasePath: Application.persistentDataPath + "/saves",
    legacyFileExtension: ".sav",
    keyToFileNameMapper: key => key.ToLower()
);
ServiceLocator.Register<ISaveProvider>(adapter);
```

### LegacyProgressionAdapter

Bridges old XP/level systems:

```csharp
var adapter = new LegacyProgressionAdapter(
    new StaticGameDataProgressionSource(),
    progressionConfig
);
```

## Shims

### SaveShim

Drop-in replacement for legacy save calls:

```csharp
// Old code: PlayerPrefs.SetInt("coins", coins);
// New code:
SaveShim.SaveInt("coins", coins);
```

### AnalyticsShim

Routes legacy analytics to new system:

```csharp
// Works whether PFC_UGS is defined or not
AnalyticsShim.TrackEvent("level_complete", new Dictionary<string, object> {
    { "level", 5 }
});
```

## Migration Steps

1. Add `com.pfc.migration` to manifest.json
2. Initialize adapters in your bootstrap
3. Replace old API calls with shims gradually
4. Eventually switch to direct PFC API usage
5. Remove migration package when done
