# PFC Remote Config

Remote configuration and feature flags via Unity Remote Config.

## Requirements

Add `PFC_UGS` to Scripting Define Symbols.

Install: `com.unity.remote-config`

## Features

- **Feature Flags**: Toggle features remotely
- **A/B Testing**: Different values for user segments
- **Type-safe Access**: GetBool, GetInt, GetFloat, GetString, GetJson
- **Caching**: Works offline with cached values

## Usage

```csharp
var config = ServiceLocator.Get<IRemoteConfigService>();

// Feature flags
bool adsEnabled = config.GetBool(FeatureFlags.AdsEnabled, defaultValue: true);
int cooldown = config.GetInt(FeatureFlags.InterstitialCooldown, defaultValue: 60);

// Force update check
string minVersion = config.GetString(FeatureFlags.MinAppVersion, "1.0.0");
bool forceUpdate = config.GetBool(FeatureFlags.ForceUpdate, false);

// Custom keys
var promoConfig = config.GetJson<PromoConfig>("promo_config");

// Manual fetch
await config.FetchAsync();
```

## Standard Feature Flags

See `FeatureFlags` class for standard flag names:
- `ads_enabled`, `interstitial_cooldown_seconds`
- `maintenance_mode`, `min_app_version`, `force_update`
- `review_prompt_level`, `debug_overlay_enabled`
