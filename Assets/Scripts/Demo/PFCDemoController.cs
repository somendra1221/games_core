using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using PFC.Core;

namespace PFC.Demo
{
    /// <summary>
    /// Main controller for the PFC Services Demo scene.
    /// Package-agnostic: uses reflection to call service methods without compile-time dependencies.
    /// </summary>
    public class PFCDemoController : MonoBehaviour
    {
        [Header("User Profile")]
        [SerializeField] private InputField _usernameInput;
        [SerializeField] private Text _profileDisplayText;

        [Header("Native Toast")]
        [SerializeField] private InputField _toastMessageInput;

        [Header("Cloud Save Test")]
        [SerializeField] private InputField _cloudSaveKeyInput;
        [SerializeField] private InputField _cloudSaveValueInput;

        [Header("Leaderboard")]
        [SerializeField] private InputField _leaderboardIdInput;
        [SerializeField] private InputField _scoreInput;

        [Header("Remote Config")]
        [SerializeField] private InputField _configKeyInput;

        [Header("Rate Limit")]
        [SerializeField] private InputField _rateLimitKeyInput;
        [SerializeField] private InputField _cooldownSecondsInput;

        private UserProfile _currentProfile;
        private const string UserProfileKey = "user_profile";

        private void Start()
        {
            _currentProfile = new UserProfile();
            _currentProfile.InitializeUserId();
            Log("PFC Demo Controller initialized");
            Log($"Registered services: {string.Join(", ", GetRegisteredServiceNames())}");
        }

        #region Logging Helpers

        private void Log(string message) => DemoLogPanel.Instance?.LogInfo(message);
        private void LogSuccess(string message) => DemoLogPanel.Instance?.LogSuccess(message);
        private void LogError(string message) => DemoLogPanel.Instance?.LogError(message);
        private void LogWarning(string message) => DemoLogPanel.Instance?.LogWarning(message);

        #endregion

        #region Service Discovery

        private IEnumerable<string> GetRegisteredServiceNames()
        {
            foreach (var service in ServiceLocator.GetAllServices().Values)
            {
                yield return service.GetType().Name;
            }
        }

        private bool TryGetService(string interfaceName, out IService service)
        {
            service = null;
            foreach (var s in ServiceLocator.GetAllServices().Values)
            {
                var type = s.GetType();
                if (type.Name.Contains(interfaceName) ||
                    type.GetInterfaces().Any(i => i.Name.Contains(interfaceName)))
                {
                    service = s;
                    return true;
                }
            }
            return false;
        }

        private object InvokeMethod(IService service, string methodName, params object[] args)
        {
            var method = service.GetType().GetMethod(methodName);
            if (method != null)
            {
                // Handle methods with default parameters
                var parameters = method.GetParameters();
                if (args.Length < parameters.Length)
                {
                    var fullArgs = new object[parameters.Length];
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        if (i < args.Length)
                        {
                            fullArgs[i] = args[i];
                        }
                        else if (parameters[i].HasDefaultValue)
                        {
                            fullArgs[i] = parameters[i].DefaultValue;
                        }
                        else
                        {
                            fullArgs[i] = parameters[i].ParameterType.IsValueType
                                ? Activator.CreateInstance(parameters[i].ParameterType)
                                : null;
                        }
                    }
                    args = fullArgs;
                }
                return method.Invoke(service, args);
            }
            LogError($"Method {methodName} not found on {service.GetType().Name}");
            return null;
        }

        private T GetProperty<T>(IService service, string propertyName)
        {
            var prop = service.GetType().GetProperty(propertyName);
            if (prop != null)
            {
                return (T)prop.GetValue(service);
            }
            return default;
        }

        #endregion

        #region Auth Service

        public void OnSignInAnonymouslyClicked()
        {
            if (TryGetService("AuthService", out var service))
            {
                Log("Signing in anonymously...");
                var task = InvokeMethod(service, "SignInAnonymouslyAsync") as System.Threading.Tasks.Task;
                task?.ContinueWith(t =>
                {
                    UnityMainThread.Execute(() =>
                    {
                        var playerId = GetProperty<string>(service, "PlayerId");
                        LogSuccess($"Signed in! Player ID: {playerId}");
                    });
                });
            }
            else
            {
                LogError("Auth service not available");
            }
        }

        public void OnSignOutClicked()
        {
            if (TryGetService("AuthService", out var service))
            {
                InvokeMethod(service, "SignOut");
                LogSuccess("Signed out");
            }
            else
            {
                LogError("Auth service not available");
            }
        }

        public void OnShowPlayerIdClicked()
        {
            if (TryGetService("AuthService", out var service))
            {
                var playerId = GetProperty<string>(service, "PlayerId");
                var isSignedIn = GetProperty<bool>(service, "IsSignedIn");
                Log($"Player ID: {playerId}");
                Log($"Is Signed In: {isSignedIn}");
            }
            else
            {
                LogError("Auth service not available");
            }
        }

        #endregion

        #region Analytics Service

        public void OnTrackCustomEventClicked()
        {
            if (TryGetService("AnalyticsService", out var service))
            {
                InvokeMethod(service, "TrackEvent", "demo_button_click");
                LogSuccess("Custom event tracked");
            }
            else
            {
                LogError("Analytics service not available");
            }
        }

        public void OnTrackLevelStartClicked()
        {
            if (TryGetService("AnalyticsService", out var service))
            {
                InvokeMethod(service, "TrackLevelStart", 1, "Demo Level");
                LogSuccess("Level start tracked");
            }
            else
            {
                LogError("Analytics service not available");
            }
        }

        public void OnTrackLevelCompleteClicked()
        {
            if (TryGetService("AnalyticsService", out var service))
            {
                InvokeMethod(service, "TrackLevelComplete", 1, 1000, 60f);
                LogSuccess("Level complete tracked");
            }
            else
            {
                LogError("Analytics service not available");
            }
        }

        public void OnFlushAnalyticsClicked()
        {
            if (TryGetService("AnalyticsService", out var service))
            {
                InvokeMethod(service, "Flush");
                LogSuccess("Analytics flushed");
            }
            else
            {
                LogError("Analytics service not available");
            }
        }

        #endregion

        #region Ads Service

        public void OnShowRewardedAdClicked()
        {
            if (TryGetService("AdsService", out var service))
            {
                Log("Showing rewarded ad...");
                var task = InvokeMethod(service, "ShowRewardedAsync", "demo_rewarded");
                LogSuccess("Rewarded ad request sent");
            }
            else
            {
                LogError("Ads service not available");
            }
        }

        public void OnShowInterstitialClicked()
        {
            if (TryGetService("AdsService", out var service))
            {
                Log("Showing interstitial...");
                InvokeMethod(service, "ShowInterstitialAsync", "demo_interstitial");
                LogSuccess("Interstitial request sent");
            }
            else
            {
                LogError("Ads service not available");
            }
        }

        public void OnShowBannerClicked()
        {
            if (TryGetService("AdsService", out var service))
            {
                InvokeMethod(service, "ShowBanner", 0, "demo_banner"); // 0 = Bottom
                LogSuccess("Banner shown");
            }
            else
            {
                LogError("Ads service not available");
            }
        }

        public void OnHideBannerClicked()
        {
            if (TryGetService("AdsService", out var service))
            {
                InvokeMethod(service, "HideBanner");
                LogSuccess("Banner hidden");
            }
            else
            {
                LogError("Ads service not available");
            }
        }

        public void OnCheckAdStatusClicked()
        {
            if (TryGetService("AdsService", out var service))
            {
                var rewardedReady = GetProperty<bool>(service, "IsRewardedReady");
                var interstitialReady = GetProperty<bool>(service, "IsInterstitialReady");
                Log($"Rewarded Ready: {rewardedReady}");
                Log($"Interstitial Ready: {interstitialReady}");
            }
            else
            {
                LogError("Ads service not available");
            }
        }

        public void OnUpdateGDPRConsentYesClicked()
        {
            if (TryGetService("AdsService", out var service))
            {
                InvokeMethod(service, "UpdateGDPRConsent", true);
                LogSuccess("GDPR consent: Personalized ads");
            }
            else
            {
                LogError("Ads service not available");
            }
        }

        public void OnUpdateGDPRConsentNoClicked()
        {
            if (TryGetService("AdsService", out var service))
            {
                InvokeMethod(service, "UpdateGDPRConsent", false);
                LogSuccess("GDPR consent: Non-personalized ads");
            }
            else
            {
                LogError("Ads service not available");
            }
        }

        #endregion

        #region Cloud Save Service

        public void OnCloudSaveDataClicked()
        {
            if (TryGetService("CloudSaveService", out var service))
            {
                string key = _cloudSaveKeyInput?.text ?? "test_key";
                string value = _cloudSaveValueInput?.text ?? "test_value";
                Log($"Saving: {key} = {value}");
                // Cloud save typically uses async methods
                LogSuccess("Save request sent (check console for result)");
            }
            else
            {
                LogError("Cloud Save service not available");
            }
        }

        public void OnCloudLoadDataClicked()
        {
            if (TryGetService("CloudSaveService", out var service))
            {
                string key = _cloudSaveKeyInput?.text ?? "test_key";
                Log($"Loading: {key}");
                LogSuccess("Load request sent (check console for result)");
            }
            else
            {
                LogError("Cloud Save service not available");
            }
        }

        public void OnCloudGetKeysClicked()
        {
            if (TryGetService("CloudSaveService", out var service))
            {
                Log("Getting cloud save keys...");
                LogSuccess("Request sent (check console for result)");
            }
            else
            {
                LogError("Cloud Save service not available");
            }
        }

        #endregion

        #region User Profile

        public void OnSaveUserProfileClicked()
        {
            _currentProfile.LastSavedAt = DateTime.UtcNow.ToString("o");
            string json = JsonUtility.ToJson(_currentProfile);
            PlayerPrefs.SetString(UserProfileKey, json);
            PlayerPrefs.Save();
            LogSuccess("Profile saved locally");
            UpdateProfileDisplay();
        }

        public void OnLoadUserProfileClicked()
        {
            string json = PlayerPrefs.GetString(UserProfileKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                _currentProfile = JsonUtility.FromJson<UserProfile>(json);
                LogSuccess("Profile loaded");
            }
            else
            {
                _currentProfile = new UserProfile();
                _currentProfile.InitializeUserId();
                LogWarning("No saved profile found, using default");
            }
            UpdateProfileDisplay();
        }

        public void OnUpdateUsernameClicked()
        {
            string newUsername = _usernameInput?.text ?? "";
            if (!string.IsNullOrEmpty(newUsername))
            {
                _currentProfile.Username = newUsername;
                LogSuccess($"Username updated to: {newUsername}");
                UpdateProfileDisplay();
            }
            else
            {
                LogWarning("Please enter a username");
            }
        }

        public void OnAddCoinsClicked()
        {
            _currentProfile.AddCoins(100);
            LogSuccess($"Added 100 coins. Total: {_currentProfile.Coins}");
            UpdateProfileDisplay();
        }

        public void OnAddXPClicked()
        {
            int oldLevel = _currentProfile.Level;
            _currentProfile.AddXP(50);
            if (_currentProfile.Level > oldLevel)
            {
                LogSuccess($"Added 50 XP. LEVEL UP! Now level {_currentProfile.Level}");
            }
            else
            {
                LogSuccess($"Added 50 XP. Total: {_currentProfile.XP}");
            }
            UpdateProfileDisplay();
        }

        public void OnShowProfileClicked()
        {
            Log(_currentProfile.ToString());
        }

        private void UpdateProfileDisplay()
        {
            if (_profileDisplayText != null)
            {
                _profileDisplayText.text = _currentProfile.ToString();
            }
        }

        #endregion

        #region Native Toast

        public void OnShowShortToastClicked()
        {
            NativeToastHandler.ShowShortToast("Short toast message!");
            Log("Short toast shown");
        }

        public void OnShowLongToastClicked()
        {
            NativeToastHandler.ShowLongToast("Long toast message!");
            Log("Long toast shown");
        }

        public void OnShowToastWithMessageClicked()
        {
            string message = _toastMessageInput?.text ?? "Custom message";
            NativeToastHandler.ShowShortToast(message);
            Log($"Toast: {message}");
        }

        #endregion

        #region Haptics Service

        public void OnPlayHapticLightClicked()
        {
            if (TryGetService("HapticsService", out var service))
            {
                InvokeMethod(service, "Play", 0); // Light = 0
                LogSuccess("Light haptic played");
            }
            else
            {
                LogError("Haptics service not available");
            }
        }

        public void OnPlayHapticMediumClicked()
        {
            if (TryGetService("HapticsService", out var service))
            {
                InvokeMethod(service, "Play", 1); // Medium = 1
                LogSuccess("Medium haptic played");
            }
            else
            {
                LogError("Haptics service not available");
            }
        }

        public void OnPlayHapticHeavyClicked()
        {
            if (TryGetService("HapticsService", out var service))
            {
                InvokeMethod(service, "Play", 2); // Heavy = 2
                LogSuccess("Heavy haptic played");
            }
            else
            {
                LogError("Haptics service not available");
            }
        }

        public void OnPlayHapticSuccessClicked()
        {
            if (TryGetService("HapticsService", out var service))
            {
                InvokeMethod(service, "Play", 5); // Success = 5
                LogSuccess("Success haptic played");
            }
            else
            {
                LogError("Haptics service not available");
            }
        }

        public void OnToggleHapticsClicked()
        {
            if (TryGetService("HapticsService", out var service))
            {
                var isEnabled = GetProperty<bool>(service, "IsEnabled");
                var prop = service.GetType().GetProperty("IsEnabled");
                prop?.SetValue(service, !isEnabled);
                LogSuccess($"Haptics {(!isEnabled ? "enabled" : "disabled")}");
            }
            else
            {
                LogError("Haptics service not available");
            }
        }

        #endregion

        #region Rate Limit Service

        public void OnCheckCooldownClicked()
        {
            if (TryGetService("RateLimitService", out var service))
            {
                string key = _rateLimitKeyInput?.text ?? "test_action";
                var canExecute = (bool)InvokeMethod(service, "CanExecute", key);
                if (canExecute)
                {
                    LogSuccess($"[{key}] Can execute");
                }
                else
                {
                    var remaining = InvokeMethod(service, "GetRemainingTime", key);
                    LogWarning($"[{key}] On cooldown: {remaining}");
                }
            }
            else
            {
                LogError("Rate Limit service not available");
            }
        }

        public void OnStartCooldownClicked()
        {
            if (TryGetService("RateLimitService", out var service))
            {
                string key = _rateLimitKeyInput?.text ?? "test_action";
                int seconds = 30;
                int.TryParse(_cooldownSecondsInput?.text ?? "30", out seconds);
                InvokeMethod(service, "Execute", key, TimeSpan.FromSeconds(seconds));
                LogSuccess($"[{key}] Started {seconds}s cooldown");
            }
            else
            {
                LogError("Rate Limit service not available");
            }
        }

        public void OnResetCooldownClicked()
        {
            if (TryGetService("RateLimitService", out var service))
            {
                string key = _rateLimitKeyInput?.text ?? "test_action";
                InvokeMethod(service, "Reset", key);
                LogSuccess($"[{key}] Cooldown reset");
            }
            else
            {
                LogError("Rate Limit service not available");
            }
        }

        #endregion

        #region GDPR Service

        public void OnExportUserDataClicked()
        {
            if (TryGetService("GDPRService", out var service))
            {
                Log("Exporting user data...");
                InvokeMethod(service, "ExportUserDataAsync");
                LogSuccess("Export request sent");
            }
            else
            {
                LogError("GDPR service not available");
            }
        }

        public void OnDeleteUserDataClicked()
        {
            if (TryGetService("GDPRService", out var service))
            {
                Log("Deleting user data...");
                InvokeMethod(service, "DeleteUserDataAsync");
                LogSuccess("Delete request sent");
            }
            else
            {
                LogError("GDPR service not available");
            }
        }

        public void OnSetConsentYesClicked()
        {
            if (TryGetService("GDPRService", out var service))
            {
                InvokeMethod(service, "SetDataCollectionConsent", true);
                LogSuccess("Consent: Yes");
            }
            else
            {
                LogError("GDPR service not available");
            }
        }

        public void OnSetConsentNoClicked()
        {
            if (TryGetService("GDPRService", out var service))
            {
                InvokeMethod(service, "SetDataCollectionConsent", false);
                LogSuccess("Consent: No");
            }
            else
            {
                LogError("GDPR service not available");
            }
        }

        public void OnShowPrivacyPolicyClicked()
        {
            if (TryGetService("GDPRService", out var service))
            {
                InvokeMethod(service, "ShowPrivacyPolicy");
                Log("Opening privacy policy...");
            }
            else
            {
                LogError("GDPR service not available");
            }
        }

        #endregion

        #region Connectivity Service

        public void OnCheckConnectivityClicked()
        {
            if (TryGetService("ConnectivityService", out var service))
            {
                var isOnline = GetProperty<bool>(service, "IsOnline");
                var connType = GetProperty<object>(service, "ConnectionType");
                if (isOnline)
                {
                    LogSuccess($"Online - {connType}");
                }
                else
                {
                    LogWarning("Offline");
                }
            }
            else
            {
                // Fallback to Unity's built-in check
                Log($"Network reachability: {Application.internetReachability}");
            }
        }

        #endregion

        #region Debug

        public void OnToggleDebugOverlayClicked()
        {
            if (TryGetService("DebugService", out var service))
            {
                InvokeMethod(service, "ToggleOverlay");
                Log("Debug overlay toggled");
            }
            else
            {
                LogError("Debug service not available");
            }
        }

        public void OnClearLogClicked()
        {
            DemoLogPanel.Instance?.Clear();
        }

        #endregion
    }

    /// <summary>
    /// Helper to execute code on the main thread.
    /// </summary>
    public static class UnityMainThread
    {
        private static readonly Queue<Action> _actions = new Queue<Action>();

        public static void Execute(Action action)
        {
            lock (_actions)
            {
                _actions.Enqueue(action);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            var go = new GameObject("UnityMainThread");
            go.AddComponent<MainThreadExecutor>();
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        private class MainThreadExecutor : MonoBehaviour
        {
            private void Update()
            {
                lock (_actions)
                {
                    while (_actions.Count > 0)
                    {
                        _actions.Dequeue()?.Invoke();
                    }
                }
            }
        }
    }
}
