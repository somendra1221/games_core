using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

#if PFC_UGS && UNITY_LEADERBOARDS
using Unity.Services.Leaderboards;
#endif

namespace PFC.Leaderboards
{
    /// <summary>
    /// UGS Leaderboards service implementation with offline queue support.
    /// </summary>
    [Preserve]
    [Service(typeof(ILeaderboardsService))]
    public class UGSLeaderboardsService : ILeaderboardsService
    {
        public bool IsInitialized { get; private set; }
        public bool IsOnline => Application.internetReachability != NetworkReachability.NotReachable;
        public int PendingQueueCount => _offlineQueue?.Count ?? 0;

        public event Action<string, long> OnScoreSubmitted;
        public event Action<string> OnAchievementUnlocked;
        public event Action OnQueueProcessed;
        public event Action<string> OnError;

        private OfflineScoreQueue _offlineQueue;
        private Dictionary<string, Achievement> _achievementsCache;

        public UGSLeaderboardsService()
        {
            _offlineQueue = new OfflineScoreQueue();
            _achievementsCache = new Dictionary<string, Achievement>();
            IsInitialized = true;
        }

        public async Task<LeaderboardResult> SubmitScoreAsync(string leaderboardId, long score, CancellationToken cancellationToken = default)
        {
            if (!IsOnline)
            {
                _offlineQueue.Enqueue(leaderboardId, score);
                return LeaderboardResult.Queued();
            }

#if PFC_UGS && UNITY_LEADERBOARDS
            try
            {
                await LeaderboardsService.Instance.AddPlayerScoreAsync(leaderboardId, score);
                UnityEngine.Debug.Log($"[PFC.Leaderboards] Submitted score: {leaderboardId} = {score}");
                OnScoreSubmitted?.Invoke(leaderboardId, score);
                return LeaderboardResult.Succeeded();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.Leaderboards] Submit failed, queuing offline: {ex.Message}");
                _offlineQueue.Enqueue(leaderboardId, score);
                OnError?.Invoke(ex.Message);
                return LeaderboardResult.Queued();
            }
#else
            UnityEngine.Debug.Log($"[PFC.Leaderboards] Mock submit: {leaderboardId} = {score}");
            OnScoreSubmitted?.Invoke(leaderboardId, score);
            return await Task.FromResult(LeaderboardResult.Succeeded());
#endif
        }

        public async Task<LeaderboardResult<LeaderboardEntry>> GetPlayerScoreAsync(string leaderboardId, CancellationToken cancellationToken = default)
        {
#if PFC_UGS && UNITY_LEADERBOARDS
            try
            {
                var result = await LeaderboardsService.Instance.GetPlayerScoreAsync(leaderboardId);
                var entry = new LeaderboardEntry
                {
                    PlayerId = result.PlayerId,
                    PlayerName = result.PlayerName,
                    Score = (long)result.Score,
                    Rank = result.Rank,
                    UpdatedAt = DateTime.UtcNow
                };
                return LeaderboardResult<LeaderboardEntry>.Succeeded(entry);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.Leaderboards] Get player score failed: {ex.Message}");
                return LeaderboardResult<LeaderboardEntry>.Failed(ex.Message);
            }
#else
            var mockEntry = new LeaderboardEntry
            {
                PlayerId = "mock_player",
                PlayerName = "Player",
                Score = 1000,
                Rank = 1,
                UpdatedAt = DateTime.UtcNow
            };
            return await Task.FromResult(LeaderboardResult<LeaderboardEntry>.Succeeded(mockEntry));
#endif
        }

        public async Task<LeaderboardResult<LeaderboardPage>> GetScoresAsync(string leaderboardId, int offset = 0, int limit = 10, CancellationToken cancellationToken = default)
        {
#if PFC_UGS && UNITY_LEADERBOARDS
            try
            {
                var options = new GetScoresOptions { Offset = offset, Limit = limit };
                var result = await LeaderboardsService.Instance.GetScoresAsync(leaderboardId, options);

                var page = new LeaderboardPage
                {
                    Offset = offset,
                    TotalCount = result.Total,
                    HasMore = offset + result.Results.Count < result.Total,
                };

                foreach (var entry in result.Results)
                {
                    page.Entries.Add(new LeaderboardEntry
                    {
                        PlayerId = entry.PlayerId,
                        PlayerName = entry.PlayerName,
                        Score = (long)entry.Score,
                        Rank = entry.Rank,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                return LeaderboardResult<LeaderboardPage>.Succeeded(page);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.Leaderboards] Get scores failed: {ex.Message}");
                return LeaderboardResult<LeaderboardPage>.Failed(ex.Message);
            }
#else
            var mockPage = new LeaderboardPage
            {
                Offset = offset,
                TotalCount = 3,
                HasMore = false
            };
            for (int i = 0; i < 3; i++)
            {
                mockPage.Entries.Add(new LeaderboardEntry
                {
                    PlayerId = $"player_{i}",
                    PlayerName = $"Player {i + 1}",
                    Score = 1000 - i * 100,
                    Rank = i + 1
                });
            }
            return await Task.FromResult(LeaderboardResult<LeaderboardPage>.Succeeded(mockPage));
#endif
        }

        public async Task<LeaderboardResult<LeaderboardPage>> GetScoresAroundPlayerAsync(string leaderboardId, int range = 5, CancellationToken cancellationToken = default)
        {
#if PFC_UGS && UNITY_LEADERBOARDS
            try
            {
                var options = new GetPlayerRangeOptions { RangeLimit = range };
                var result = await LeaderboardsService.Instance.GetPlayerRangeAsync(leaderboardId, options);

                var page = new LeaderboardPage { TotalCount = result.Results?.Count ?? 0 };

                foreach (var entry in result.Results)
                {
                    page.Entries.Add(new LeaderboardEntry
                    {
                        PlayerId = entry.PlayerId,
                        PlayerName = entry.PlayerName,
                        Score = (long)entry.Score,
                        Rank = entry.Rank,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                return LeaderboardResult<LeaderboardPage>.Succeeded(page);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.Leaderboards] Get scores around player failed: {ex.Message}");
                return LeaderboardResult<LeaderboardPage>.Failed(ex.Message);
            }
#else
            return await GetScoresAsync(leaderboardId, 0, range * 2 + 1, cancellationToken);
#endif
        }

        public async Task<AchievementResult> UnlockAchievementAsync(string achievementId, CancellationToken cancellationToken = default)
        {
            // UGS doesn't have built-in achievements, so we manage them locally
            if (_achievementsCache.TryGetValue(achievementId, out var achievement))
            {
                if (achievement.IsUnlocked)
                {
                    return AchievementResult.Succeeded(newlyUnlocked: false);
                }
            }

            // Create or update achievement
            achievement = new Achievement
            {
                Id = achievementId,
                IsUnlocked = true,
                CurrentSteps = 1,
                TotalSteps = 1,
                UnlockedAt = DateTime.UtcNow
            };
            _achievementsCache[achievementId] = achievement;

            UnityEngine.Debug.Log($"[PFC.Leaderboards] Achievement unlocked: {achievementId}");
            OnAchievementUnlocked?.Invoke(achievementId);

            return await Task.FromResult(AchievementResult.Succeeded(newlyUnlocked: true));
        }

        public async Task<AchievementResult> IncrementAchievementAsync(string achievementId, int steps = 1, CancellationToken cancellationToken = default)
        {
            if (!_achievementsCache.TryGetValue(achievementId, out var achievement))
            {
                achievement = new Achievement
                {
                    Id = achievementId,
                    CurrentSteps = 0,
                    TotalSteps = 10, // Default, should be configured
                    IsUnlocked = false
                };
                _achievementsCache[achievementId] = achievement;
            }

            if (achievement.IsUnlocked)
            {
                return AchievementResult.Succeeded(newlyUnlocked: false);
            }

            achievement.CurrentSteps += steps;
            bool newlyUnlocked = false;

            if (achievement.CurrentSteps >= achievement.TotalSteps)
            {
                achievement.IsUnlocked = true;
                achievement.UnlockedAt = DateTime.UtcNow;
                newlyUnlocked = true;
                UnityEngine.Debug.Log($"[PFC.Leaderboards] Achievement unlocked: {achievementId}");
                OnAchievementUnlocked?.Invoke(achievementId);
            }

            return await Task.FromResult(AchievementResult.Succeeded(newlyUnlocked));
        }

        public async Task<AchievementResult<List<Achievement>>> GetAchievementsAsync(CancellationToken cancellationToken = default)
        {
            var list = new List<Achievement>(_achievementsCache.Values);
            return await Task.FromResult(AchievementResult<List<Achievement>>.Succeeded(list));
        }

        public async Task ProcessOfflineQueueAsync()
        {
            if (!IsOnline || _offlineQueue.Count == 0)
            {
                return;
            }

            UnityEngine.Debug.Log($"[PFC.Leaderboards] Processing {_offlineQueue.Count} offline scores...");

            var pending = _offlineQueue.GetPendingScores();
            foreach (var score in pending)
            {
#if PFC_UGS && UNITY_LEADERBOARDS
                try
                {
                    await LeaderboardsService.Instance.AddPlayerScoreAsync(score.LeaderboardId, score.Score);
                    _offlineQueue.Remove(score.LeaderboardId);
                    UnityEngine.Debug.Log($"[PFC.Leaderboards] Submitted queued score: {score.LeaderboardId} = {score.Score}");
                    OnScoreSubmitted?.Invoke(score.LeaderboardId, score.Score);
                }
                catch (Exception ex)
                {
                    _offlineQueue.IncrementRetry(score.LeaderboardId);
                    UnityEngine.Debug.LogWarning($"[PFC.Leaderboards] Failed to submit queued score: {ex.Message}");
                }
#else
                _offlineQueue.Remove(score.LeaderboardId);
                OnScoreSubmitted?.Invoke(score.LeaderboardId, score.Score);
#endif
            }

            _offlineQueue.PruneFailedScores();
            OnQueueProcessed?.Invoke();
        }

        public void ClearOfflineQueue()
        {
            _offlineQueue.Clear();
        }
    }
}
