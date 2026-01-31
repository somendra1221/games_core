# PFC Analytics

Unified analytics service with standard events and UGS Analytics integration.

## Requirements

Add `PFC_UGS` to Scripting Define Symbols.

Install: `com.unity.services.analytics`

## Standard Events

```csharp
var analytics = ServiceLocator.Get<IAnalyticsService>();

// Level events
analytics.TrackLevelStart(levelNumber: 5, levelName: "Forest");
analytics.TrackLevelComplete(levelNumber: 5, score: 1500, duration: 120f);
analytics.TrackLevelFail(levelNumber: 5, reason: "time_out");

// Tutorial
analytics.TrackTutorialStart();
analytics.TrackTutorialStep(step: 3, stepName: "movement");
analytics.TrackTutorialComplete();

// Economy
analytics.TrackPurchase("gems_100", 0.99m, "USD", success: true);
analytics.TrackAdImpression(AdType.Rewarded, "appodeal", 0.05);

// Custom events
analytics.TrackEvent("custom_event", new Dictionary<string, object> {
    { "key", "value" }
});
```

## Event Constants

Use `AnalyticsEvents` and `AnalyticsParams` for standard event/parameter names.
