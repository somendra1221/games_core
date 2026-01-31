using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace PFC.Update
{
    /// <summary>
    /// App Store version check implementation for iOS.
    /// Uses iTunes Lookup API to check for updates and redirects to App Store.
    /// </summary>
    [Preserve]
    [Service(typeof(IUpdateService))]
    public class AppStoreUpdateService : IUpdateService
    {
        public bool IsInitialized { get; private set; }

#if UNITY_IOS && PFC_UPDATE
        public bool IsAvailable => true;
#else
        public bool IsAvailable => false;
#endif

        public bool IsUpdateAvailable => _updateInfo != null;
        public UpdateInfo UpdateInfo => _updateInfo;
        public UpdateState State { get; private set; } = UpdateState.Unknown;
        public float DownloadProgress => 0f; // Not applicable for iOS

        public event Action<UpdateState> OnStateChanged;
        public event Action<float> OnDownloadProgress;

        private UpdateInfo _updateInfo;
        private string _appStoreId;
        private int _forceUpdateMinVersion;

        private const string iTunesLookupUrl = "https://itunes.apple.com/lookup?bundleId=";

        public AppStoreUpdateService()
        {
            Initialize();
        }

        private void Initialize()
        {
            LoadConfig();
            IsInitialized = true;
        }

        private void LoadConfig()
        {
            _appStoreId = "";
            _forceUpdateMinVersion = 0;

#if PFC_HAS_CONFIG
            var config = PFC.Config.PFCGameConfig.Instance;
            if (config != null)
            {
                _appStoreId = config.AppStoreId;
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

#if UNITY_IOS && PFC_UPDATE
            try
            {
                var bundleId = Application.identifier;
                var url = iTunesLookupUrl + bundleId;

                using var request = UnityWebRequest.Get(url);
                var operation = request.SendWebRequest();

                while (!operation.isDone)
                {
                    await Task.Yield();
                    if (cancellationToken.IsCancellationRequested)
                    {
                        request.Abort();
                        return UpdateCheckResult.Failed("Cancelled");
                    }
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    SetState(UpdateState.Failed);
                    return UpdateCheckResult.Failed(request.error);
                }

                var response = JsonUtility.FromJson<iTunesLookupResponse>(request.downloadHandler.text);
                if (response == null || response.resultCount == 0)
                {
                    SetState(UpdateState.NoUpdateAvailable);
                    return UpdateCheckResult.NotAvailable();
                }

                var storeVersion = response.results[0].version;
                var currentVersion = Application.version;

                if (IsNewerVersion(storeVersion, currentVersion))
                {
                    _updateInfo = new UpdateInfo
                    {
                        Version = storeVersion,
                        ReleaseNotes = response.results[0].releaseNotes,
                        AllowsImmediateUpdate = false, // iOS doesn't support this
                        AllowsFlexibleUpdate = false,
                        ShouldForceUpdate = ShouldForceUpdate(storeVersion)
                    };

                    // Try to parse build number for priority determination
                    if (!string.IsNullOrEmpty(_appStoreId))
                    {
                        _updateInfo.Priority = DeterminePriority(storeVersion, currentVersion);
                    }

                    SetState(UpdateState.UpdateAvailable);
                    TrackUpdateCheck(true);

                    UnityEngine.Debug.Log($"[PFC.Update] Update available: v{storeVersion} (current: v{currentVersion})");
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

        private bool IsNewerVersion(string storeVersion, string currentVersion)
        {
            if (string.IsNullOrEmpty(storeVersion)) return false;

            try
            {
                var storeParts = storeVersion.Split('.');
                var currentParts = currentVersion.Split('.');

                for (int i = 0; i < Math.Max(storeParts.Length, currentParts.Length); i++)
                {
                    int storeNum = i < storeParts.Length && int.TryParse(storeParts[i], out var s) ? s : 0;
                    int currentNum = i < currentParts.Length && int.TryParse(currentParts[i], out var c) ? c : 0;

                    if (storeNum > currentNum) return true;
                    if (storeNum < currentNum) return false;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private UpdatePriority DeterminePriority(string storeVersion, string currentVersion)
        {
            try
            {
                var storeParts = storeVersion.Split('.');
                var currentParts = currentVersion.Split('.');

                // Major version change = Critical
                if (storeParts.Length > 0 && currentParts.Length > 0)
                {
                    if (int.Parse(storeParts[0]) > int.Parse(currentParts[0]))
                    {
                        return UpdatePriority.Critical;
                    }
                }

                // Minor version change = High
                if (storeParts.Length > 1 && currentParts.Length > 1)
                {
                    if (int.Parse(storeParts[1]) > int.Parse(currentParts[1]))
                    {
                        return UpdatePriority.High;
                    }
                }

                return UpdatePriority.Medium;
            }
            catch
            {
                return UpdatePriority.Low;
            }
        }

        private bool ShouldForceUpdate(string storeVersion)
        {
            if (_forceUpdateMinVersion <= 0) return false;

            // Parse version to build number for comparison
            // This is a simplified approach - in production you might want build numbers
            try
            {
                var parts = Application.version.Split('.');
                int buildNumber = 0;
                if (parts.Length >= 3 && int.TryParse(parts[2], out var patch))
                {
                    buildNumber = int.Parse(parts[0]) * 10000 + int.Parse(parts[1]) * 100 + patch;
                }
                return buildNumber < _forceUpdateMinVersion;
            }
            catch
            {
                return false;
            }
        }

        public Task<UpdateResult> StartImmediateUpdateAsync(CancellationToken cancellationToken = default)
        {
            // iOS doesn't support in-app updates, redirect to store
            OpenStorePage();
            return Task.FromResult(UpdateResult.Failed(UpdateResultCode.NotAllowed, "iOS does not support in-app updates"));
        }

        public Task<UpdateResult> StartFlexibleUpdateAsync(CancellationToken cancellationToken = default)
        {
            // iOS doesn't support in-app updates, redirect to store
            OpenStorePage();
            return Task.FromResult(UpdateResult.Failed(UpdateResultCode.NotAllowed, "iOS does not support in-app updates"));
        }

        public Task CompleteFlexibleUpdateAsync()
        {
            // Not applicable for iOS
            return Task.CompletedTask;
        }

        public void OpenStorePage()
        {
            string url;
            if (!string.IsNullOrEmpty(_appStoreId))
            {
                url = $"itms-apps://itunes.apple.com/app/id{_appStoreId}";
            }
            else
            {
                url = $"itms-apps://itunes.apple.com/app/{Application.identifier}";
            }

            Application.OpenURL(url);
            TrackStoreOpened();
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

        private void TrackStoreOpened()
        {
            // Analytics tracking can be implemented by the consuming project
            // by listening to OnStateChanged events
        }

        [Serializable]
        private class iTunesLookupResponse
        {
            public int resultCount;
            public iTunesResult[] results;
        }

        [Serializable]
        private class iTunesResult
        {
            public string version;
            public string releaseNotes;
            public string trackId;
        }
    }
}
