using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using PFC.Save;
using UnityEngine;

namespace PFC.Migration.Adapters
{
    /// <summary>
    /// Adapter that wraps existing JSON file saves to ISaveProvider.
    /// Use when migrating games with custom JSON file saving.
    /// </summary>
    public class LegacyJsonFileSaveAdapter : ISaveProvider
    {
        public bool IsInitialized => true;
        public int CurrentVersion { get; }

        private readonly string _basePath;
        private readonly string _fileExtension;
        private readonly Func<string, string> _keyToFileNameMapper;
        private readonly Dictionary<(Type, int, int), Delegate> _migrations;

        /// <summary>
        /// Create a new JSON file save adapter.
        /// </summary>
        /// <param name="currentVersion">Current save format version.</param>
        /// <param name="basePath">Base path for save files (default: persistentDataPath).</param>
        /// <param name="fileExtension">File extension (default: .json).</param>
        /// <param name="keyToFileNameMapper">Custom key to filename mapping (optional).</param>
        public LegacyJsonFileSaveAdapter(
            int currentVersion = 1,
            string basePath = null,
            string fileExtension = ".json",
            Func<string, string> keyToFileNameMapper = null)
        {
            CurrentVersion = currentVersion;
            _basePath = basePath ?? Application.persistentDataPath;
            _fileExtension = fileExtension;
            _keyToFileNameMapper = keyToFileNameMapper ?? (k => k);
            _migrations = new Dictionary<(Type, int, int), Delegate>();
        }

        private string GetFilePath(string key)
        {
            var fileName = _keyToFileNameMapper(key) + _fileExtension;
            return Path.Combine(_basePath, fileName);
        }

        public Task<SaveResult<T>> LoadAsync<T>(string key, CancellationToken cancellationToken = default) where T : class, new()
        {
            try
            {
                var path = GetFilePath(key);
                if (!File.Exists(path))
                {
                    return Task.FromResult(SaveResult<T>.Failed(SaveError.NotFound));
                }

                var json = File.ReadAllText(path);
                var data = JsonUtility.FromJson<T>(json);

                if (data == null)
                {
                    return Task.FromResult(SaveResult<T>.Failed(SaveError.CorruptedData));
                }

                // Try to read version from metadata file
                var versionPath = path + ".version";
                var loadedVersion = File.Exists(versionPath) ? int.Parse(File.ReadAllText(versionPath)) : 1;
                var wasMigrated = false;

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
                var path = GetFilePath(key);

                // Ensure directory exists
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(path, json);
                File.WriteAllText(path + ".version", CurrentVersion.ToString());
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
            try
            {
                var path = GetFilePath(key);
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".version")) File.Delete(path + ".version");
                return Task.FromResult(true);
            }
            catch
            {
                return Task.FromResult(false);
            }
        }

        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(File.Exists(GetFilePath(key)));
        }

        public Task<string[]> GetAllKeysAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (!Directory.Exists(_basePath))
                {
                    return Task.FromResult(Array.Empty<string>());
                }

                var files = Directory.GetFiles(_basePath, "*" + _fileExtension);
                var keys = new List<string>();

                foreach (var file in files)
                {
                    if (!file.EndsWith(".version"))
                    {
                        keys.Add(Path.GetFileNameWithoutExtension(file));
                    }
                }

                return Task.FromResult(keys.ToArray());
            }
            catch
            {
                return Task.FromResult(Array.Empty<string>());
            }
        }

        public void RegisterMigration<T>(int fromVersion, int toVersion, Func<T, T> migrator) where T : class
        {
            _migrations[(typeof(T), fromVersion, toVersion)] = migrator;
        }

        public Task FlushAsync(CancellationToken cancellationToken = default)
        {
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
