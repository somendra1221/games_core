# PFC Review

In-app review prompts with smart triggering.

## Requirements

Add `PFC_REVIEW` to Scripting Define Symbols.

## Features

- **Native Review API**: Uses Google Play In-App Review / iOS StoreKit
- **Smart Triggering**: Condition-based prompts
- **Cooldown Management**: Prevents over-prompting
- **Analytics Integration**: Tracks review prompt events

## Usage

```csharp
var review = ServiceLocator.Get<IReviewService>();

// Check and prompt (respects cooldowns)
if (review.ShouldPromptReview())
{
    await review.RequestReviewAsync();
}

// Manual trigger conditions
review.OnLevelComplete(levelNumber: 10);
review.OnSessionStart(sessionCount: 5);

// Force prompt (use sparingly)
await review.RequestReviewAsync(force: true);
```

## Trigger Configuration

Configure in `PFCGameConfig` or via Remote Config:
- `review_prompt_level` - Prompt after completing this level
- `review_prompt_session_count` - Prompt after N sessions
- Cooldown period between prompts

## Platform Notes

- **Android**: Uses Play Core In-App Review API
- **iOS**: Uses SKStoreReviewController
- **Editor**: Logs prompt (no native dialog)
