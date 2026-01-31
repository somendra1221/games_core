using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.CloudSave
{
    /// <summary>
    /// Interface for cloud save service.
    /// </summary>
    public interface ICloudSaveService : IService
    {
        /// <summary>Whether cloud save is available.</summary>
        bool IsAvailable { get; }

        /// <summary>Whether there are pending changes to sync.</summary>
        bool HasPendingChanges { get; }

        /// <summary>Save data to cloud.</summary>
        Task<CloudSaveResult> SaveAsync<T>(string key, T data, CancellationToken cancellationToken = default) where T : class;

        /// <summary>Load data from cloud.</summary>
        Task<CloudSaveResult<T>> LoadAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;

        /// <summary>Delete data from cloud.</summary>
        Task<CloudSaveResult> DeleteAsync(string key, CancellationToken cancellationToken = default);

        /// <summary>Get all saved keys.</summary>
        Task<CloudSaveResult<List<string>>> GetKeysAsync(CancellationToken cancellationToken = default);

        /// <summary>Sync all pending changes with cloud.</summary>
        Task<CloudSaveResult> SyncAsync(CancellationToken cancellationToken = default);

        /// <summary>Fired when a sync conflict is detected.</summary>
        event Action<CloudSaveConflict> OnConflictDetected;

        /// <summary>Fired when sync completes.</summary>
        event Action<bool> OnSyncCompleted;
    }

    /// <summary>
    /// Result of cloud save operation.
    /// </summary>
    public readonly struct CloudSaveResult
    {
        public bool Success { get; }
        public string Error { get; }

        public static CloudSaveResult Succeeded() => new CloudSaveResult(true, null);
        public static CloudSaveResult Failed(string error) => new CloudSaveResult(false, error);

        private CloudSaveResult(bool success, string error)
        {
            Success = success;
            Error = error;
        }
    }

    /// <summary>
    /// Result of cloud save operation with data.
    /// </summary>
    public readonly struct CloudSaveResult<T>
    {
        public bool Success { get; }
        public T Data { get; }
        public string Error { get; }

        public static CloudSaveResult<T> Succeeded(T data) => new CloudSaveResult<T>(true, data, null);
        public static CloudSaveResult<T> Failed(string error) => new CloudSaveResult<T>(false, default, error);

        private CloudSaveResult(bool success, T data, string error)
        {
            Success = success;
            Data = data;
            Error = error;
        }
    }

    /// <summary>
    /// Cloud save conflict information.
    /// </summary>
    public class CloudSaveConflict
    {
        public string Key { get; set; }
        public string LocalData { get; set; }
        public string CloudData { get; set; }
        public DateTime LocalTimestamp { get; set; }
        public DateTime CloudTimestamp { get; set; }
    }

    /// <summary>
    /// Conflict resolution strategy.
    /// </summary>
    public enum ConflictResolution
    {
        /// <summary>Use the most recent version.</summary>
        LastWriteWins,

        /// <summary>Always prefer local data.</summary>
        PreferLocal,

        /// <summary>Always prefer cloud data.</summary>
        PreferCloud
    }
}
