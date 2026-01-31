using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.RemoteConfig
{
    /// <summary>
    /// Interface for remote configuration service.
    /// </summary>
    public interface IRemoteConfigService : IService
    {
        /// <summary>When config was last fetched.</summary>
        DateTime LastFetchTime { get; }

        /// <summary>Whether a fetch is in progress.</summary>
        bool IsFetching { get; }

        /// <summary>Fetch latest config from server.</summary>
        Task<bool> FetchAsync(CancellationToken cancellationToken = default);

        // Type-safe getters
        /// <summary>Get a boolean value.</summary>
        bool GetBool(string key, bool defaultValue = false);

        /// <summary>Get an integer value.</summary>
        int GetInt(string key, int defaultValue = 0);

        /// <summary>Get a float value.</summary>
        float GetFloat(string key, float defaultValue = 0f);

        /// <summary>Get a string value.</summary>
        string GetString(string key, string defaultValue = "");

        /// <summary>Get a JSON value deserialized to type T.</summary>
        T GetJson<T>(string key, T defaultValue = default) where T : class;

        /// <summary>Check if a key exists.</summary>
        bool HasKey(string key);

        /// <summary>Get all keys.</summary>
        IEnumerable<string> GetAllKeys();

        // Events
        /// <summary>Fired when config is fetched successfully.</summary>
        event Action OnConfigFetched;

        /// <summary>Fired when config fetch fails.</summary>
        event Action<string> OnConfigFetchFailed;
    }
}
