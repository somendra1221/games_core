using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Save;
using UnityEngine;

namespace PFC.Migration.Adapters
{
    /// <summary>
    /// Adapter that wraps PlayerPrefs-based saves to ISaveProvider.
    /// Use this when migrating games that stored data in PlayerPrefs.
    /// </summary>
    public class LegacyPlayerPrefsSaveAdapter : ISaveProvider
    {
        public bool IsInitialized => true;
        public int CurrentVersion { get; }

        private readonly string _keyPrefix;
        private readonly Dictionary<(Type, int, int), Delegate> _migrations;

        /// <summary>
        /// Create a new PlayerPrefs save adapter.
        /// </summary>
        /// <param name="currentVersion">Current save format version.</param>
        /// <param name="keyPrefix">Prefix to add to all keys (optional).</param>
        public LegacyPlayerPrefsSaveAdapter(int currentVersion = 1, string keyPrefix = "")
        {
            CurrentVersion = currentVersion;
            _keyPrefix = keyPrefix ?? "";
            _migrations = new Dictionary<(Type, int, int), Delegate>();
        }

        private string GetKey(string key) => _keyPrefix + key;
        private string GetVersionKey(string key) => _keyPrefix + key + "_version";

        public Task<SaveResult<T>> LoadAsync<T>(string key, CancellationToken cancellationToken = default) where T : class, new()
        {
            try
            {
                var fullKey = GetKey(key);
                if (!PlayerPrefs.HasKey(fullKey))
                {
                    return Task.FromResult(SaveResult<T>.Failed(SaveError.NotFound));
                }

                var json = PlayerPrefs.GetString(fullKey);
                var data = JsonUtility.FromJson<T>(json);

                if (data == null)
                {
                    return Task.FromResult(SaveResult<T>.Failed(SaveError.CorruptedData));
                }

                // Get version
                var versionKey = GetVersionKey(key);
                var loadedVersion = PlayerPrefs.HasKey(versionKey) ? PlayerPrefs.GetInt(versionKey) : 1;
                var wasMigrated = false;

                // Migrate if needed
                if (loadedVersion < CurrentVersion)
                {
                    data = MigrateData(data, loadedVersion, CurrentVersion);
                    if (data == null)
                    {
                        return Task.FromResult(SaveResult<T>.Failed(SaveError.MigrationFailed));
                    }
                    wasMigrated = true;
                }

                return Task.FromResult(SaveResult<T>.Succeeded(data, loadedVersion, wasMigrated));
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Migration] Error loading {key}: {ex.Message}");
                return Task.FromResult(SaveResult<T>.Failed(SaveError.Unknown, ex.Message));
            }
        }

        public Task<bool> SaveAsync<T>(string key, T data, CancellationToken cancellationToken = default) where T : class
        {
            try
            {
                var fullKey = GetKey(key);
                var json = JsonUtility.ToJson(data);
                PlayerPrefs.SetString(fullKey, json);
                PlayerPrefs.SetInt(GetVersionKey(key), CurrentVersion);
                PlayerPrefs.Save();
                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Migration] Error saving {key}: {ex.Message}");
                return Task.FromResult(false);
            }
        }

        public Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            PlayerPrefs.DeleteKey(GetKey(key));
            PlayerPrefs.DeleteKey(GetVersionKey(key));
            return Task.FromResult(true);
        }

        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(PlayerPrefs.HasKey(GetKey(key)));
        }

        public Task<string[]> GetAllKeysAsync(CancellationToken cancellationToken = default)
        {
            // PlayerPrefs doesn't have a GetAllKeys method
            // Return empty array - callers should track their own keys
            UnityEngine.Debug.LogWarning("[PFC.Migration] GetAllKeysAsync not supported for PlayerPrefs adapter.");
            return Task.FromResult(Array.Empty<string>());
        }

        public void RegisterMigration<T>(int fromVersion, int toVersion, Func<T, T> migrator) where T : class
        {
            _migrations[(typeof(T), fromVersion, toVersion)] = migrator;
        }

        public Task FlushAsync(CancellationToken cancellationToken = default)
        {
            PlayerPrefs.Save();
            return Task.CompletedTask;
        }

        private T MigrateData<T>(T data, int fromVersion, int toVersion) where T : class
        {
            var currentData = data;
            var currentVersion = fromVersion;

            while (currentVersion < toVersion)
            {
                var key = (typeof(T), currentVersion, currentVersion + 1);
                if (_migrations.TryGetValue(key, out var migrator))
                {
                    currentData = ((Func<T, T>)migrator)(currentData);
                    if (currentData == null) return null;
                }
                currentVersion++;
            }

            return currentData;
        }
    }
}
