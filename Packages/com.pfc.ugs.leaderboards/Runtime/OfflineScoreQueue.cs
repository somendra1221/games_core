using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PFC.Leaderboards
{
    /// <summary>
    /// Manages offline score submissions for retry when connectivity returns.
    /// </summary>
    public class OfflineScoreQueue
    {
        private readonly string _filePath;
        private List<PendingScore> _pendingScores;

        [Serializable]
        public class PendingScore
        {
            public string LeaderboardId;
            public long Score;
            public long Timestamp;
            public int RetryCount;
        }

        [Serializable]
        private class QueueData
        {
            public List<PendingScore> Scores = new List<PendingScore>();
        }

        public int Count => _pendingScores?.Count ?? 0;

        public OfflineScoreQueue(string fileName = "offline_scores.json")
        {
            _filePath = Path.Combine(Application.persistentDataPath, fileName);
            Load();
        }

        /// <summary>
        /// Add a score to the offline queue.
        /// </summary>
        public void Enqueue(string leaderboardId, long score)
        {
            _pendingScores ??= new List<PendingScore>();

            // Check if we already have a score for this leaderboard
            var existing = _pendingScores.Find(s => s.LeaderboardId == leaderboardId);
            if (existing != null)
            {
                // Only keep the higher score
                if (score > existing.Score)
                {
                    existing.Score = score;
                    existing.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    existing.RetryCount = 0;
                }
            }
            else
            {
                _pendingScores.Add(new PendingScore
                {
                    LeaderboardId = leaderboardId,
                    Score = score,
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    RetryCount = 0
                });
            }

            Save();
            UnityEngine.Debug.Log($"[PFC.Leaderboards] Queued offline score: {leaderboardId} = {score}");
        }

        /// <summary>
        /// Get all pending scores.
        /// </summary>
        public IReadOnlyList<PendingScore> GetPendingScores()
        {
            return _pendingScores ?? new List<PendingScore>();
        }

        /// <summary>
        /// Remove a successfully submitted score.
        /// </summary>
        public void Remove(string leaderboardId)
        {
            _pendingScores?.RemoveAll(s => s.LeaderboardId == leaderboardId);
            Save();
        }

        /// <summary>
        /// Increment retry count for a failed submission.
        /// </summary>
        public void IncrementRetry(string leaderboardId)
        {
            var score = _pendingScores?.Find(s => s.LeaderboardId == leaderboardId);
            if (score != null)
            {
                score.RetryCount++;
                Save();
            }
        }

        /// <summary>
        /// Remove scores that have exceeded max retries.
        /// </summary>
        public void PruneFailedScores(int maxRetries = 5)
        {
            var removed = _pendingScores?.RemoveAll(s => s.RetryCount >= maxRetries) ?? 0;
            if (removed > 0)
            {
                Save();
                UnityEngine.Debug.LogWarning($"[PFC.Leaderboards] Pruned {removed} scores that exceeded max retries.");
            }
        }

        /// <summary>
        /// Clear all pending scores.
        /// </summary>
        public void Clear()
        {
            _pendingScores?.Clear();
            Save();
        }

        private void Load()
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    var json = File.ReadAllText(_filePath);
                    var data = JsonUtility.FromJson<QueueData>(json);
                    _pendingScores = data?.Scores ?? new List<PendingScore>();
                }
                else
                {
                    _pendingScores = new List<PendingScore>();
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.Leaderboards] Failed to load offline queue: {ex.Message}");
                _pendingScores = new List<PendingScore>();
            }
        }

        private void Save()
        {
            try
            {
                var data = new QueueData { Scores = _pendingScores ?? new List<PendingScore>() };
                var json = JsonUtility.ToJson(data, prettyPrint: false);
                File.WriteAllText(_filePath, json);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Leaderboards] Failed to save offline queue: {ex.Message}");
            }
        }
    }
}
