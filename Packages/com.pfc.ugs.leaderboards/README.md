# PFC Leaderboards

Leaderboards and achievements with offline queue support.

## Requirements

Add `PFC_UGS` to Scripting Define Symbols.

Install: `com.unity.services.leaderboards`

## Features

- **Score Submission**: Submit scores with automatic retry
- **Offline Queue**: Scores persist locally when offline
- **Achievements**: Unlock and track progress
- **Leaderboard Queries**: Get scores around player, top scores

## Usage

```csharp
var leaderboards = ServiceLocator.Get<ILeaderboardsService>();

// Submit score
var result = await leaderboards.SubmitScoreAsync("main_leaderboard", 1500);
if (result.WasQueued)
{
    Debug.Log("Offline - score queued for later");
}

// Get scores around player
var page = await leaderboards.GetScoresAroundPlayerAsync("main_leaderboard", range: 5);
foreach (var entry in page.Data.Entries)
{
    Debug.Log($"{entry.Rank}. {entry.PlayerName}: {entry.Score}");
}

// Achievements
await leaderboards.UnlockAchievementAsync("first_win");
await leaderboards.IncrementAchievementAsync("games_played", steps: 1);
```

## Offline Queue

Pending scores are automatically resubmitted when connectivity returns. Call `ProcessOfflineQueue()` to manually trigger.
