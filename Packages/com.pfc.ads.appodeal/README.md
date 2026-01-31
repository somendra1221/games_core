# PFC Ads (Appodeal)

Appodeal ads wrapper with IAdsService interface.

## Requirements

1. Add `PFC_APPODEAL` to Scripting Define Symbols
2. Install Appodeal SDK in your Unity project (Assets/Appodeal/)

**Important**: The Appodeal native SDK must remain at the project level, not inside this package.

## Features

- **IAdsService Interface**: Clean abstraction for ads
- **Async/Await**: `ShowRewardedAsync()` returns result when ad closes
- **Frequency Caps**: Built-in cooldown support
- **Analytics Integration**: Auto-tracks ad impressions/clicks

## Usage

```csharp
var ads = ServiceLocator.Get<IAdsService>();

// Show rewarded ad
var result = await ads.ShowRewardedAsync("double_coins");
if (result.WasRewarded)
{
    GrantReward(result.RewardAmount);
}

// Show interstitial
if (ads.CanShowInterstitial())
{
    await ads.ShowInterstitialAsync("level_complete");
}

// Banner
ads.ShowBanner(BannerPosition.Bottom);
ads.HideBanner();

// Events
ads.OnAdRevenue += (data) => {
    analytics.TrackAdImpression(data.AdType, data.NetworkName, data.Revenue);
};
```

## Configuration

Configure Appodeal keys in `PFCGameConfig`:
- Android App Key
- iOS App Key
- Test Mode toggle
