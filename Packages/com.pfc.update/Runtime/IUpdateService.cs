using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.Update
{
    /// <summary>
    /// Interface for in-app update service.
    /// </summary>
    public interface IUpdateService : IService
    {
        /// <summary>Whether update checking is available on this platform.</summary>
        bool IsAvailable { get; }

        /// <summary>Whether an update is currently available.</summary>
        bool IsUpdateAvailable { get; }

        /// <summary>Information about the available update.</summary>
        UpdateInfo UpdateInfo { get; }

        /// <summary>Current update state.</summary>
        UpdateState State { get; }

        /// <summary>Download progress (0-1) when downloading.</summary>
        float DownloadProgress { get; }

        /// <summary>Check for available updates.</summary>
        Task<UpdateCheckResult> CheckForUpdateAsync(CancellationToken cancellationToken = default);

        /// <summary>Start immediate (blocking) update flow.</summary>
        Task<UpdateResult> StartImmediateUpdateAsync(CancellationToken cancellationToken = default);

        /// <summary>Start flexible (background) update flow.</summary>
        Task<UpdateResult> StartFlexibleUpdateAsync(CancellationToken cancellationToken = default);

        /// <summary>Complete flexible update (requires app restart).</summary>
        Task CompleteFlexibleUpdateAsync();

        /// <summary>Open app store page for manual update.</summary>
        void OpenStorePage();

        /// <summary>Fired when update state changes.</summary>
        event Action<UpdateState> OnStateChanged;

        /// <summary>Fired when download progress updates.</summary>
        event Action<float> OnDownloadProgress;
    }

    /// <summary>
    /// Update state.
    /// </summary>
    public enum UpdateState
    {
        Unknown,
        NoUpdateAvailable,
        UpdateAvailable,
        Downloading,
        Downloaded,
        Installing,
        Failed
    }

    /// <summary>
    /// Update priority level.
    /// </summary>
    public enum UpdatePriority
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Critical = 3,
        Immediate = 4
    }

    /// <summary>
    /// Information about an available update.
    /// </summary>
    [Serializable]
    public class UpdateInfo
    {
        /// <summary>New version string.</summary>
        public string Version;

        /// <summary>Version code (Android) or build number.</summary>
        public int VersionCode;

        /// <summary>Update priority level.</summary>
        public UpdatePriority Priority;

        /// <summary>Days since update was available (Android).</summary>
        public int StalenessDays;

        /// <summary>Total bytes to download.</summary>
        public long TotalBytesToDownload;

        /// <summary>Whether immediate update is allowed.</summary>
        public bool AllowsImmediateUpdate;

        /// <summary>Whether flexible update is allowed.</summary>
        public bool AllowsFlexibleUpdate;

        /// <summary>Release notes (if available).</summary>
        public string ReleaseNotes;

        /// <summary>Whether this should force an immediate update based on config.</summary>
        public bool ShouldForceUpdate { get; set; }
    }

    /// <summary>
    /// Result of update check.
    /// </summary>
    public readonly struct UpdateCheckResult
    {
        public bool Success { get; }
        public bool UpdateAvailable { get; }
        public UpdateInfo Info { get; }
        public string Error { get; }

        public static UpdateCheckResult Available(UpdateInfo info)
            => new UpdateCheckResult(true, true, info, null);

        public static UpdateCheckResult NotAvailable()
            => new UpdateCheckResult(true, false, null, null);

        public static UpdateCheckResult Failed(string error)
            => new UpdateCheckResult(false, false, null, error);

        private UpdateCheckResult(bool success, bool updateAvailable, UpdateInfo info, string error)
        {
            Success = success;
            UpdateAvailable = updateAvailable;
            Info = info;
            Error = error;
        }
    }

    /// <summary>
    /// Result of update operation.
    /// </summary>
    public readonly struct UpdateResult
    {
        public bool Success { get; }
        public UpdateResultCode Code { get; }
        public string Error { get; }

        public static UpdateResult Succeeded()
            => new UpdateResult(true, UpdateResultCode.Success, null);

        public static UpdateResult Failed(UpdateResultCode code, string error)
            => new UpdateResult(false, code, error);

        private UpdateResult(bool success, UpdateResultCode code, string error)
        {
            Success = success;
            Code = code;
            Error = error;
        }
    }

    /// <summary>
    /// Update result codes.
    /// </summary>
    public enum UpdateResultCode
    {
        Success,
        Cancelled,
        NotAvailable,
        NotAllowed,
        DownloadFailed,
        InstallFailed,
        Unknown
    }
}
