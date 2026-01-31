using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace PFC.Save
{
    /// <summary>
    /// JSON file-based save provider.
    /// Saves data as JSON files in Application.persistentDataPath.
    /// </summary>
    public class JsonSaveProvider : ISaveProvider
    {
        public bool IsInitialized { get; private set; }
        public int CurrentVersion { get; }

        private readonly string _basePath;
        private readonly string _fileExtension;
        private readonly bool _createBackups;
        private readonly Dictionary<(Type, int, int), Delegate> _migrations;

        /// <summary>
        /// Create a new JSON save provider.
        /// </summary>
        /// <param name="currentVersion">Current save format version.</param>
        /// <param name="subFolder">Subfolder within persistentDataPath (optional).</param>
        /// <param name="fileExtension">File extension for save files.</param>
        /// <param name="createBackups">Create backup files before overwriting.</param>
        public JsonSaveProvider(
            int currentVersion = 1,
            string subFolder = "saves",
            string fileExtension = ".json",
            bool createBackups = true)
        {
            CurrentVersion = currentVersion;
            _fileExtension = fileExtension;
            _createBackups = createBackups;
            _migrations = new Dictionary<(Type, int, int), Delegate>();

            _basePath = string.IsNullOrEmpty(subFolder)
                ? Application.persistentDataPath
                : Path.Combine(Application.persistentDataPath, subFolder);

            EnsureDirectoryExists();
            IsInitialized = true;
        }

        private void EnsureDirectoryExists()
        {
            if (!Directory.Exists(_basePath))
            {
                Directory.CreateDirectory(_basePath);
            }
        }

        private string GetFilePath(string key) => Path.Combine(_basePath, key + _fileExtension);
        private string GetBackupPath(string key) => Path.Combine(_basePath, key + ".backup" + _fileExtension);

        public async Task<SaveResult<T>> LoadAsync<T>(string key, CancellationToken cancellationToken = default) where T : class, new()
        {
            var filePath = GetFilePath(key);

            try
            {
                if (!File.Exists(filePath))
                {
                    // Try backup
                    var backupPath = GetBackupPath(key);
                    if (File.Exists(backupPath))
                    {
                        filePath = backupPath;
                        UnityEngine.Debug.LogWarning($"[PFC.Save] Primary save not found, loading from backup: {key}");
                    }
                    else
                    {
                        return SaveResult<T>.Failed(SaveError.NotFound, $"Save file not found: {key}");
                    }
                }

                var json = await ReadFileAsync(filePath, cancellationToken);
                var wrapper = JsonUtility.FromJson<SaveWrapper<T>>(json);

                if (wrapper == null || wrapper.Data == null)
                {
                    return SaveResult<T>.Failed(SaveError.CorruptedData, "Failed to deserialize save data");
                }

                // Check if migration is needed
                var loadedVersion = wrapper.Version;
                var wasMigrated = false;

                if (wrapper.Version < CurrentVersion)
                {
                    var migrated = MigrateData(wrapper.Data, wrapper.Version, CurrentVersion);
                    if (migrated == null)
                    {
                        return SaveResult<T>.Failed(SaveError.MigrationFailed,
                            $"Failed to migrate from v{wrapper.Version} to v{CurrentVersion}");
                    }
                    wrapper.Data = migrated;
                    wasMigrated = true;
                }

                return SaveResult<T>.Succeeded(wrapper.Data, loadedVersion, wasMigrated);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (IOException ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Save] IO error loading {key}: {ex.Message}");
                return SaveResult<T>.Failed(SaveError.IOError, ex.Message);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Save] Error loading {key}: {ex.Message}");
                return SaveResult<T>.Failed(SaveError.Unknown, ex.Message);
            }
        }

        public async Task<bool> SaveAsync<T>(string key, T data, CancellationToken cancellationToken = default) where T : class
        {
            var filePath = GetFilePath(key);

            try
            {
                // Create backup of existing file
                if (_createBackups && File.Exists(filePath))
                {
                    var backupPath = GetBackupPath(key);
                    File.Copy(filePath, backupPath, overwrite: true);
                }

                var wrapper = new SaveWrapper<T>(data, CurrentVersion);
                var json = JsonUtility.ToJson(wrapper, prettyPrint: true);

                await WriteFileAsync(filePath, json, cancellationToken);
                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (IOException ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Save] IO error saving {key}: {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Save] Error saving {key}: {ex.Message}");
                return false;
            }
        }

        public Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            try
            {
                var filePath = GetFilePath(key);
                var backupPath = GetBackupPath(key);

                if (File.Exists(filePath))
                    File.Delete(filePath);

                if (File.Exists(backupPath))
                    File.Delete(backupPath);

                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Save] Error deleting {key}: {ex.Message}");
                return Task.FromResult(false);
            }
        }

        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        {
            var filePath = GetFilePath(key);
            return Task.FromResult(File.Exists(filePath));
        }

        public Task<string[]> GetAllKeysAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                EnsureDirectoryExists();
                var files = Directory.GetFiles(_basePath, "*" + _fileExtension);
                var keys = new List<string>();

                foreach (var file in files)
                {
                    var fileName = Path.GetFileNameWithoutExtension(file);
                    if (!fileName.EndsWith(".backup"))
                    {
                        keys.Add(fileName);
                    }
                }

                return Task.FromResult(keys.ToArray());
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Save] Error getting keys: {ex.Message}");
                return Task.FromResult(Array.Empty<string>());
            }
        }

        public void RegisterMigration<T>(int fromVersion, int toVersion, Func<T, T> migrator) where T : class
        {
            _migrations[(typeof(T), fromVersion, toVersion)] = migrator;
        }

        public Task FlushAsync(CancellationToken cancellationToken = default)
        {
            // JSON file saves are immediate, no buffering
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
                    if (currentData == null)
                    {
                        return null;
                    }
                    currentVersion++;
                }
                else
                {
                    // No migration registered, assume compatible
                    UnityEngine.Debug.LogWarning($"[PFC.Save] No migration for {typeof(T).Name} from v{currentVersion} to v{currentVersion + 1}");
                    currentVersion++;
                }
            }

            return currentData;
        }

        private async Task<string> ReadFileAsync(string path, CancellationToken ct)
        {
            // Use Task.Run to avoid blocking on file IO
            return await Task.Run(() =>
            {
                ct.ThrowIfCancellationRequested();
                return File.ReadAllText(path);
            }, ct);
        }

        private async Task WriteFileAsync(string path, string content, CancellationToken ct)
        {
            // Write to temp file first, then rename for atomic operation
            var tempPath = path + ".tmp";

            await Task.Run(() =>
            {
                ct.ThrowIfCancellationRequested();
                File.WriteAllText(tempPath, content);
                ct.ThrowIfCancellationRequested();

                if (File.Exists(path))
                    File.Delete(path);

                File.Move(tempPath, path);
            }, ct);
        }
    }
}
