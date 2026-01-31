using System;
using System.Collections.Generic;

namespace PFC.Leaderboards
{
    /// <summary>
    /// An achievement definition and progress.
    /// </summary>
    [Serializable]
    public class Achievement
    {
        public string Id;
        public string Name;
        public string Description;
        public bool IsUnlocked;
        public int CurrentSteps;
        public int TotalSteps;
        public DateTime? UnlockedAt;

        public float Progress => TotalSteps > 0 ? (float)CurrentSteps / TotalSteps : (IsUnlocked ? 1f : 0f);
        public bool IsIncremental => TotalSteps > 1;
    }

    /// <summary>
    /// Result of an achievement operation.
    /// </summary>
    public readonly struct AchievementResult
    {
        public bool Success { get; }
        public bool NewlyUnlocked { get; }
        public string Error { get; }

        public static AchievementResult Succeeded(bool newlyUnlocked = false)
            => new AchievementResult(true, newlyUnlocked, null);

        public static AchievementResult Failed(string error)
            => new AchievementResult(false, false, error);

        private AchievementResult(bool success, bool newlyUnlocked, string error)
        {
            Success = success;
            NewlyUnlocked = newlyUnlocked;
            Error = error;
        }
    }

    /// <summary>
    /// Result of an achievement query with data.
    /// </summary>
    public readonly struct AchievementResult<T>
    {
        public bool Success { get; }
        public T Data { get; }
        public string Error { get; }

        public static AchievementResult<T> Succeeded(T data) => new AchievementResult<T>(true, data, null);
        public static AchievementResult<T> Failed(string error) => new AchievementResult<T>(false, default, error);

        private AchievementResult(bool success, T data, string error)
        {
            Success = success;
            Data = data;
            Error = error;
        }
    }
}
