using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using PFC.Connectivity;
using UnityEngine;

#if UGS_CLOUDSAVE
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
#endif

namespace PFC.CloudSave
{
    /// <summary>
    /// UGS Cloud Save implementation.
    /// </summary>
    [Preserve]
    [Service(typeof(ICloudSaveService))]
    public class UGSCloudSaveService : ICloudSaveService
    {
        public bool IsInitialized { get; private set; }

#if UGS_CLOUDSAVE
        public bool IsAvailable => true;
#else
        public bool IsAvailable => false;
#endif

        public bool HasPendingChanges => _pendingQueue.Count > 0;

        public event Action<CloudSaveConflict> OnConflictDetected;
        public event Action<bool> OnSyncCompleted;

        private readonly Dictionary<string, PendingSave> _pendingQueue = new Dictionary<string, PendingSave>();
        private ConflictResolution _conflictResolution = ConflictResolution.LastWriteWins;
        private IConnectivityService _connectivity;

        public UGSCloudSaveService()
        {
            ServiceLocator.TryGet(out _connectivity);

            if (_connectivity != null)
            {
                _connectivity.OnConnectivityChanged += OnConnectivityChanged;
            }

            IsInitialized = true;
        }

        private async void OnConnectivityChanged(bool isOnline)
        {
            if (isOnline && HasPendingChanges)
            {
                UnityEngine.Debug.Log("[PFC.CloudSave] Connectivity restored, syncing pending changes...");
                await SyncAsync();
            }
        }

        public async Task<CloudSaveResult> SaveAsync<T>(string key, T data, CancellationToken cancellationToken = default) where T : class
        {
            if (!IsAvailable)
            {
                return CloudSaveResult.Failed("Cloud save not available");
            }

#if UGS_CLOUDSAVE
            try
            {
                var json = JsonUtility.ToJson(data);
                var saveData = new Dictionary<string, object>
                {
                    { key, json },
                    { $"{key}_timestamp", DateTime.UtcNow.Ticks }
                };

                // Check connectivity
                if (_connectivity != null && !_connectivity.IsOnline)
                {
                    // Queue for later sync
                    _pendingQueue[key] = new PendingSave
                    {
                        Key = key,
                        Data = json,
                        Timestamp = DateTime.UtcNow
                    };
                    UnityEngine.Debug.Log($"[PFC.CloudSave] Offline - queued save for key: {key}");
                    return CloudSaveResult.Succeeded();
                }

                await CloudSaveService.Instance.Data.Player.SaveAsync(saveData);
                UnityEngine.Debug.Log($"[PFC.CloudSave] Saved key: {key}");
                return CloudSaveResult.Succeeded();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.CloudSave] Save failed for key {key}: {ex.Message}");
                return CloudSaveResult.Failed(ex.Message);
            }
#else
            await Task.CompletedTask;
            return CloudSaveResult.Failed("UGS Cloud Save not installed");
#endif
        }

        public async Task<CloudSaveResult<T>> LoadAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
        {
            if (!IsAvailable)
            {
                return CloudSaveResult<T>.Failed("Cloud save not available");
            }

#if UGS_CLOUDSAVE
            try
            {
                var keys = new HashSet<string> { key };
                var result = await CloudSaveService.Instance.Data.Player.LoadAsync(keys);

                if (result.TryGetValue(key, out var item))
                {
                    var json = item.Value.GetAsString();
                    var data = JsonUtility.FromJson<T>(json);
                    UnityEngine.Debug.Log($"[PFC.CloudSave] Loaded key: {key}");
                    return CloudSaveResult<T>.Succeeded(data);
                }

                return CloudSaveResult<T>.Failed("Key not found");
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.CloudSave] Load failed for key {key}: {ex.Message}");
                return CloudSaveResult<T>.Failed(ex.Message);
            }
#else
            await Task.CompletedTask;
            return CloudSaveResult<T>.Failed("UGS Cloud Save not installed");
#endif
        }

        public async Task<CloudSaveResult> DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            if (!IsAvailable)
            {
                return CloudSaveResult.Failed("Cloud save not available");
            }

#if UGS_CLOUDSAVE
            try
            {
                await CloudSaveService.Instance.Data.Player.DeleteAsync(key);
                _pendingQueue.Remove(key);
                UnityEngine.Debug.Log($"[PFC.CloudSave] Deleted key: {key}");
                return CloudSaveResult.Succeeded();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.CloudSave] Delete failed for key {key}: {ex.Message}");
                return CloudSaveResult.Failed(ex.Message);
            }
#else
            await Task.CompletedTask;
            return CloudSaveResult.Failed("UGS Cloud Save not installed");
#endif
        }

        public async Task<CloudSaveResult<List<string>>> GetKeysAsync(CancellationToken cancellationToken = default)
        {
            if (!IsAvailable)
            {
                return CloudSaveResult<List<string>>.Failed("Cloud save not available");
            }

#if UGS_CLOUDSAVE
            try
            {
                var keys = await CloudSaveService.Instance.Data.Player.ListAllKeysAsync();
                var keyList = new List<string>();
                foreach (var key in keys)
                {
                    keyList.Add(key.Key);
                }
                return CloudSaveResult<List<string>>.Succeeded(keyList);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.CloudSave] GetKeys failed: {ex.Message}");
                return CloudSaveResult<List<string>>.Failed(ex.Message);
            }
#else
            await Task.CompletedTask;
            return CloudSaveResult<List<string>>.Failed("UGS Cloud Save not installed");
#endif
        }

        public async Task<CloudSaveResult> SyncAsync(CancellationToken cancellationToken = default)
        {
            if (!IsAvailable || !HasPendingChanges)
            {
                OnSyncCompleted?.Invoke(true);
                return CloudSaveResult.Succeeded();
            }

#if UGS_CLOUDSAVE
            try
            {
                var pending = new Dictionary<string, PendingSave>(_pendingQueue);
                var allSuccess = true;

                foreach (var kvp in pending)
                {
                    var saveData = new Dictionary<string, object>
                    {
                        { kvp.Key, kvp.Value.Data },
                        { $"{kvp.Key}_timestamp", kvp.Value.Timestamp.Ticks }
                    };

                    try
                    {
                        await CloudSaveService.Instance.Data.Player.SaveAsync(saveData);
                        _pendingQueue.Remove(kvp.Key);
                        UnityEngine.Debug.Log($"[PFC.CloudSave] Synced pending key: {kvp.Key}");
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.LogError($"[PFC.CloudSave] Failed to sync key {kvp.Key}: {ex.Message}");
                        allSuccess = false;
                    }
                }

                OnSyncCompleted?.Invoke(allSuccess);
                return allSuccess ? CloudSaveResult.Succeeded() : CloudSaveResult.Failed("Some items failed to sync");
            }
            catch (Exception ex)
            {
                OnSyncCompleted?.Invoke(false);
                return CloudSaveResult.Failed(ex.Message);
            }
#else
            await Task.CompletedTask;
            OnSyncCompleted?.Invoke(false);
            return CloudSaveResult.Failed("UGS Cloud Save not installed");
#endif
        }

        private class PendingSave
        {
            public string Key;
            public string Data;
            public DateTime Timestamp;
        }
    }
}
