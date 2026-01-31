using System;
using System.Collections.Generic;

namespace PFC.Leaderboards
{
    /// <summary>
    /// A single leaderboard entry.
    /// </summary>
    [Serializable]
    public class LeaderboardEntry
    {
        public string PlayerId;
        public string PlayerName;
        public long Score;
        public int Rank;
        public DateTime UpdatedAt;
        public Dictionary<string, string> Metadata;
    }

    /// <summary>
    /// A page of leaderboard entries.
    /// </summary>
    public class LeaderboardPage
    {
        public List<LeaderboardEntry> Entries;
        public int TotalCount;
        public int Offset;
        public bool HasMore;

        public LeaderboardPage()
        {
            Entries = new List<LeaderboardEntry>();
        }
    }

    /// <summary>
    /// Result of a leaderboard operation.
    /// </summary>
    public readonly struct LeaderboardResult
    {
        public bool Success { get; }
        public string Error { get; }
        public bool WasQueued { get; }

        public static LeaderboardResult Succeeded() => new LeaderboardResult(true, null, false);
        public static LeaderboardResult Queued() => new LeaderboardResult(true, null, true);
        public static LeaderboardResult Failed(string error) => new LeaderboardResult(false, error, false);

        private LeaderboardResult(bool success, string error, bool queued)
        {
            Success = success;
            Error = error;
            WasQueued = queued;
        }
    }

    /// <summary>
    /// Result of a leaderboard query with data.
    /// </summary>
    public readonly struct LeaderboardResult<T>
    {
        public bool Success { get; }
        public T Data { get; }
        public string Error { get; }

        public static LeaderboardResult<T> Succeeded(T data) => new LeaderboardResult<T>(true, data, null);
        public static LeaderboardResult<T> Failed(string error) => new LeaderboardResult<T>(false, default, error);

        private LeaderboardResult(bool success, T data, string error)
        {
            Success = success;
            Data = data;
            Error = error;
        }
    }
}
