using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

#if GOOGLE_PLAY_APPUPDATE
using Google.Play.AppUpdate;
using Google.Play.Common;
#endif

namespace PFC.Update
{
    /// <summary>
    /// Google Play In-App Update implementation for Android.
    /// Requires com.google.play.appupdate package.
    /// </summary>
    [Preserve]
    [Service(typeof(IUpdateService))]
    public class GooglePlayUpdateService : IUpdateService
    {
        public bool IsInitialized { get; private set; }

#if GOOGLE_PLAY_APPUPDATE
        public bool IsAvailable => true;
#else
        public bool IsAvailable => false;
#endif

        public bool IsUpdateAvailable => _updateInfo != null;
        public UpdateInfo UpdateInfo => _updateInfo;
        public UpdateState State { get; private set; } = UpdateState.Unknown;
        public float DownloadProgress { get; private set; }

        public event Action<UpdateState> OnStateChanged;
        public event Action<float> OnDownloadProgress;

        private UpdateInfo _updateInfo;
        private int _forceUpdateMinVersion;

#if GOOGLE_PLAY_APPUPDATE
        private AppUpdateManager _appUpdateManager;
        private AppUpdateInfo _playUpdateInfo;
#endif

        public GooglePlayUpdateService()
        {
            Initialize();
        }

        private void Initialize()
        {
#if GOOGLE_PLAY_APPUPDATE
            _appUpdateManager = new AppUpdateManager();
#endif

            LoadConfig();
            IsInitialized = true;
        }

        private void LoadConfig()
        {
            _forceUpdateMinVersion = 0;

#if PFC_HAS_CONFIG
            var config = PFC.Config.PFCGameConfig.Instance;
            if (config != null)
            {
                _forceUpdateMinVersion = config.ForceUpdateMinVersion;
            }
#endif

            // Remote config override can be implemented by the consuming project
            // by setting ForceUpdateMinVersion in PFCGameConfig at runtime
        }

        public async Task<UpdateCheckResult> CheckForUpdateAsync(CancellationToken cancellationToken = default)
        {
            if (!IsAvailable)
            {
                return UpdateCheckResult.Failed("Not available on this platform");
            }

#if GOOGLE_PLAY_APPUPDATE
            try
            {
                var infoOperation = _appUpdateManager.GetAppUpdateInfo();

                while (!infoOperation.IsDone)
                {
                    await Task.Yield();
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return UpdateCheckResult.Failed("Cancelled");
                    }
                }

                if (!infoOperation.IsSuccessful)
                {
                    SetState(UpdateState.Failed);
                    return UpdateCheckResult.Failed("Failed to get update info");
                }

                _playUpdateInfo = infoOperation.GetResult();

                if (_playUpdateInfo.UpdateAvailability == UpdateAvailability.UpdateAvailable)
                {
                    _updateInfo = new UpdateInfo
                    {
                        VersionCode = _playUpdateInfo.AvailableVersionCode,
                        Priority = ConvertPriority(_playUpdateInfo.UpdatePriority),
                        StalenessDays = _playUpdateInfo.ClientVersionStalenessDays ?? 0,
                        TotalBytesToDownload = _playUpdateInfo.TotalBytesToDownload,
                        AllowsImmediateUpdate = _playUpdateInfo.IsUpdateTypeAllowed(AppUpdateOptions.ImmediateAppUpdateOptions()),
                        AllowsFlexibleUpdate = _playUpdateInfo.IsUpdateTypeAllowed(AppUpdateOptions.FlexibleAppUpdateOptions()),
                        ShouldForceUpdate = ShouldForceUpdate(_playUpdateInfo.AvailableVersionCode)
                    };

                    SetState(UpdateState.UpdateAvailable);

                    // Track analytics
                    TrackUpdateCheck(true);

                    UnityEngine.Debug.Log($"[PFC.Update] Update available: v{_updateInfo.VersionCode}, priority={_updateInfo.Priority}");
                    return UpdateCheckResult.Available(_updateInfo);
                }

                SetState(UpdateState.NoUpdateAvailable);
                TrackUpdateCheck(false);
                return UpdateCheckResult.NotAvailable();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Update] Check failed: {ex.Message}");
                SetState(UpdateState.Failed);
                return UpdateCheckResult.Failed(ex.Message);
            }
#else
            await Task.CompletedTask;
            return UpdateCheckResult.Failed("Not available on this platform");
#endif
        }

#if GOOGLE_PLAY_APPUPDATE
        private UpdatePriority ConvertPriority(int playPriority)
        {
            return playPriority switch
            {
                >= 5 => UpdatePriority.Immediate,
                4 => UpdatePriority.Critical,
                3 => UpdatePriority.High,
                2 => UpdatePriority.Medium,
                _ => UpdatePriority.Low
            };
        }
#endif

        private bool ShouldForceUpdate(int availableVersion)
        {
            if (_forceUpdateMinVersion <= 0) return false;

            // Get current version code
            int currentVersion = 0;
#if UNITY_ANDROID
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var packageManager = activity.Call<AndroidJavaObject>("getPackageManager");
                var packageName = activity.Call<string>("getPackageName");
                using var packageInfo = packageManager.Call<AndroidJavaObject>("getPackageInfo", packageName, 0);
                currentVersion = packageInfo.Get<int>("versionCode");
            }
            catch
            {
                currentVersion = 0;
            }
#endif

            return currentVersion < _forceUpdateMinVersion;
        }

        public async Task<UpdateResult> StartImmediateUpdateAsync(CancellationToken cancellationToken = default)
        {
            if (!IsAvailable || !IsUpdateAvailable)
            {
                return UpdateResult.Failed(UpdateResultCode.NotAvailable, "No update available");
            }

#if GOOGLE_PLAY_APPUPDATE
            if (!_updateInfo.AllowsImmediateUpdate)
            {
                return UpdateResult.Failed(UpdateResultCode.NotAllowed, "Immediate update not allowed");
            }

            try
            {
                var options = AppUpdateOptions.ImmediateAppUpdateOptions();
                var startOperation = _appUpdateManager.StartUpdate(_playUpdateInfo, options);

                SetState(UpdateState.Downloading);

                while (!startOperation.IsDone)
                {
                    await Task.Yield();
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return UpdateResult.Failed(UpdateResultCode.Cancelled, "Cancelled");
                    }
                }

                if (!startOperation.IsSuccessful)
                {
                    SetState(UpdateState.Failed);
                    return UpdateResult.Failed(UpdateResultCode.DownloadFailed, "Update failed");
                }

                SetState(UpdateState.Installing);
                TrackUpdateStarted("immediate");

                return UpdateResult.Succeeded();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Update] Immediate update failed: {ex.Message}");
                SetState(UpdateState.Failed);
                return UpdateResult.Failed(UpdateResultCode.Unknown, ex.Message);
            }
#else
            await Task.CompletedTask;
            return UpdateResult.Failed(UpdateResultCode.NotAvailable, "Not available on this platform");
#endif
        }

        public async Task<UpdateResult> StartFlexibleUpdateAsync(CancellationToken cancellationToken = default)
        {
            if (!IsAvailable || !IsUpdateAvailable)
            {
                return UpdateResult.Failed(UpdateResultCode.NotAvailable, "No update available");
            }

#if GOOGLE_PLAY_APPUPDATE
            if (!_updateInfo.AllowsFlexibleUpdate)
            {
                return UpdateResult.Failed(UpdateResultCode.NotAllowed, "Flexible update not allowed");
            }

            try
            {
                var options = AppUpdateOptions.FlexibleAppUpdateOptions();
                var startOperation = _appUpdateManager.StartUpdate(_playUpdateInfo, options);

                SetState(UpdateState.Downloading);

                while (!startOperation.IsDone)
                {
                    // Update progress
                    if (_playUpdateInfo != null)
                    {
                        var bytesDownloaded = _playUpdateInfo.BytesDownloaded;
                        var totalBytes = _playUpdateInfo.TotalBytesToDownload;
                        if (totalBytes > 0)
                        {
                            DownloadProgress = (float)bytesDownloaded / totalBytes;
                            OnDownloadProgress?.Invoke(DownloadProgress);
                        }
                    }

                    await Task.Yield();
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return UpdateResult.Failed(UpdateResultCode.Cancelled, "Cancelled");
                    }
                }

                if (!startOperation.IsSuccessful)
                {
                    SetState(UpdateState.Failed);
                    return UpdateResult.Failed(UpdateResultCode.DownloadFailed, "Update download failed");
                }

                DownloadProgress = 1f;
                OnDownloadProgress?.Invoke(DownloadProgress);
                SetState(UpdateState.Downloaded);
                TrackUpdateStarted("flexible");

                UnityEngine.Debug.Log("[PFC.Update] Flexible update downloaded, ready to install.");
                return UpdateResult.Succeeded();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Update] Flexible update failed: {ex.Message}");
                SetState(UpdateState.Failed);
                return UpdateResult.Failed(UpdateResultCode.Unknown, ex.Message);
            }
#else
            await Task.CompletedTask;
            return UpdateResult.Failed(UpdateResultCode.NotAvailable, "Not available on this platform");
#endif
        }

        public async Task CompleteFlexibleUpdateAsync()
        {
#if GOOGLE_PLAY_APPUPDATE
            if (State != UpdateState.Downloaded)
            {
                UnityEngine.Debug.LogWarning("[PFC.Update] Cannot complete update, not in Downloaded state.");
                return;
            }

            try
            {
                var completeOperation = _appUpdateManager.CompleteUpdate();
                SetState(UpdateState.Installing);

                while (!completeOperation.IsDone)
                {
                    await Task.Yield();
                }

                // App will restart if successful
                UnityEngine.Debug.Log("[PFC.Update] Completing flexible update...");
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Update] Complete update failed: {ex.Message}");
                SetState(UpdateState.Failed);
            }
#else
            await Task.CompletedTask;
#endif
        }

        public void OpenStorePage()
        {
#if UNITY_ANDROID
            Application.OpenURL($"market://details?id={Application.identifier}");
#endif
        }

        private void SetState(UpdateState state)
        {
            if (State != state)
            {
                State = state;
                OnStateChanged?.Invoke(state);
            }
        }

        private void TrackUpdateCheck(bool updateAvailable)
        {
            // Analytics tracking can be implemented by the consuming project
            // by listening to OnStateChanged events
        }

        private void TrackUpdateStarted(string updateType)
        {
            // Analytics tracking can be implemented by the consuming project
            // by listening to OnStateChanged events
        }
    }
}
