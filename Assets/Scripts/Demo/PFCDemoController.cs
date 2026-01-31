using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using PFC.Core;

// Conditional usings based on defineConstraints of each assembly
#if PFC_UGS && UNITY_SERVICES_CORE
using PFC.UGS.Core;
using PFC.Analytics;
using PFC.Leaderboards;
using PFC.RemoteConfig;
#endif

#if PFC_APPODEAL
using AppodealAds.Unity.Api;
using AppodealAds.Unity.Common;
#endif

#if PFC_CLOUDSAVE && UGS_CLOUDSAVE
using PFC.CloudSave;
#endif

using PFC.Haptics;
using PFC.RateLimit;
using PFC.GDPR;
using PFC.Connectivity;

#if PFC_DEBUG
using PFC.Debug;
#endif

#if PFC_NOTIFS && UNITY_NOTIFICATIONS
using PFC.Notifications;
#endif

#if PFC_REVIEW
using PFC.Review;
#endif

#if PFC_UPDATE
using PFC.Update;
#endif

using Sych.ShareAssets.Runtime;
using PFC.Consent;
using PFC.Engagement;
using PFC.Screenshot;

namespace PFC.Demo
{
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
            AutoWireButtons();
            Log("PFC Demo Controller initialized");
        }

        /// <summary>
        /// Auto-wire all buttons in the scene to this controller at runtime.
        /// Serves as fallback if DemoSceneButtonWirer wasn't run or scene wasn't saved.
        /// </summary>
        private void AutoWireButtons()
        {
            var buttons = FindObjectsByType<Button>(FindObjectsSortMode.None);
            int wired = 0;

            foreach (var button in buttons)
            {
                // Skip buttons that already have persistent listeners
                if (button.onClick.GetPersistentEventCount() > 0)
                    continue;

                string normalized = button.gameObject.name.Replace(" ", "").Replace("_", "").Replace("-", "").ToLower();
                System.Action action = GetActionForButton(normalized);

                if (action != null)
                {
                    button.onClick.AddListener(() => action());
                    wired++;
                }
            }

            if (wired > 0)
                DemoLogPanel.Instance?.LogInfo($"[AutoWire] Wired {wired} buttons at runtime");
        }

        private System.Action GetActionForButton(string normalized)
        {
            // Auth
            if (normalized.Contains("signinanonymous")) return OnSignInAnonymouslyClicked;
            if (normalized.Contains("signout")) return OnSignOutClicked;
            if (normalized.Contains("deleteaccount")) return OnDeleteAccountClicked;
            if (normalized.Contains("showplayerid")) return OnShowPlayerIdClicked;

            // Analytics
            if (normalized.Contains("trackcustomevent")) return OnTrackCustomEventClicked;
            if (normalized.Contains("tracklevelstart")) return OnTrackLevelStartClicked;
            if (normalized.Contains("tracklevelcomplete")) return OnTrackLevelCompleteClicked;
            if (normalized.Contains("tracklevelfail")) return OnTrackLevelFailClicked;
            if (normalized.Contains("tracktutorialstart")) return OnTrackTutorialStartClicked;
            if (normalized.Contains("tracktutorialcomplete")) return OnTrackTutorialCompleteClicked;
            if (normalized.Contains("trackscreenview")) return OnTrackScreenViewClicked;
            if (normalized.Contains("flushanalytics") || normalized == "flushbutton") return OnFlushAnalyticsClicked;

            // Ads
            if (normalized.Contains("showrewarded") || normalized.Contains("rewardedad")) return OnShowRewardedAdClicked;
            if (normalized.Contains("showinterstitial") || normalized.Contains("interstitial")) return OnShowInterstitialClicked;
            if (normalized.Contains("showbanner")) return OnShowBannerClicked;
            if (normalized.Contains("hidebanner")) return OnHideBannerClicked;
            if (normalized.Contains("requestatt")) return OnRequestATTClicked;
            if (normalized.Contains("gdpryes") || normalized.Contains("updategdprconsentyes")) return OnUpdateGDPRConsentYesClicked;
            if (normalized.Contains("gdprno") || normalized.Contains("updategdprconsentno")) return OnUpdateGDPRConsentNoClicked;
            if (normalized.Contains("checkadstatus") || normalized.Contains("checkstatusbutton")) return OnCheckAdStatusClicked;

            // Leaderboards
            if (normalized.Contains("submitscore")) return OnSubmitScoreClicked;
            if (normalized.Contains("getmyscore") || normalized.Contains("getplayerscore")) return OnGetPlayerScoreClicked;
            if (normalized.Contains("gettop")) return OnGetTopScoresClicked;
            if (normalized.Contains("unlockachievement")) return OnUnlockAchievementClicked;

            // Remote Config
            if (normalized.Contains("fetchconfig")) return OnFetchConfigClicked;
            if (normalized.Contains("getbool")) return OnGetBoolConfigClicked;
            if (normalized.Contains("getint")) return OnGetIntConfigClicked;
            if (normalized.Contains("getstring")) return OnGetStringConfigClicked;
            if (normalized.Contains("showallkeys")) return OnShowAllKeysClicked;

            // Cloud Save
            if (normalized.Contains("savedata") || normalized.Contains("cloudsave")) return OnCloudSaveDataClicked;
            if (normalized.Contains("loaddata") || normalized.Contains("cloudload")) return OnCloudLoadDataClicked;
            if (normalized.Contains("clouddelete")) return OnCloudDeleteDataClicked;
            if (normalized.Contains("getkeys") || normalized.Contains("cloudgetkeys")) return OnCloudGetKeysClicked;
            if (normalized.Contains("cloudsync") || normalized == "syncbutton") return OnCloudSyncClicked;

            // User Profile
            if (normalized.Contains("saveprofile")) return OnSaveUserProfileClicked;
            if (normalized.Contains("loadprofile")) return OnLoadUserProfileClicked;
            if (normalized.Contains("updateusername") || normalized.Contains("setusername")) return OnUpdateUsernameClicked;
            if (normalized.Contains("addcoins") || normalized.Contains("add100coins")) return OnAddCoinsClicked;
            if (normalized.Contains("addxp") || normalized.Contains("add50xp")) return OnAddXPClicked;
            if (normalized.Contains("showprofile")) return OnShowProfileClicked;

            // Profile Image
            if (normalized.Contains("pickfromgallery")) return OnPickFromGalleryClicked;
            if (normalized.Contains("takephoto")) return OnTakePhotoClicked;
            if (normalized.Contains("cropimage")) return OnCropImageClicked;
            if (normalized.Contains("savetocloud") || normalized.Contains("saveimagetocloud")) return OnSaveImageToCloudClicked;
            if (normalized.Contains("loadfromcloud") || normalized.Contains("loadimagefromcloud")) return OnLoadImageFromCloudClicked;
            if (normalized.Contains("clearimage")) return OnClearImageClicked;

            // Toast
            if (normalized.Contains("shorttoast")) return OnShowShortToastClicked;
            if (normalized.Contains("longtoast")) return OnShowLongToastClicked;
            if (normalized.Contains("customtoast") || normalized.Contains("toastwithmessage")) return OnShowToastWithMessageClicked;

            // Haptics
            if (normalized.Contains("hapticlight") || normalized == "lightbutton") return OnPlayHapticLightClicked;
            if (normalized.Contains("hapticmedium") || normalized == "mediumbutton") return OnPlayHapticMediumClicked;
            if (normalized.Contains("hapticheavy") || normalized == "heavybutton") return OnPlayHapticHeavyClicked;
            if (normalized.Contains("hapticsuccess") || normalized == "successbutton") return OnPlayHapticSuccessClicked;
            if (normalized.Contains("hapticerror") || normalized == "errorbutton") return OnPlayHapticErrorClicked;
            if (normalized.Contains("togglehaptics") || normalized.Contains("toggleon")) return OnToggleHapticsClicked;

            // Rate Limit
            if (normalized.Contains("checkcooldown")) return OnCheckCooldownClicked;
            if (normalized.Contains("startcooldown") || normalized.Contains("start30s")) return OnStartCooldownClicked;
            if (normalized.Contains("resetcooldown")) return OnResetCooldownClicked;
            if (normalized.Contains("showremaining") || normalized.Contains("remainingtime")) return OnShowRemainingTimeClicked;

            // GDPR
            if (normalized.Contains("exportdata") || normalized.Contains("exportuserdata")) return OnExportUserDataClicked;
            if (normalized.Contains("deletedata") || normalized.Contains("deleteuserdata")) return OnDeleteUserDataClicked;
            if (normalized.Contains("consentyes")) return OnSetConsentYesClicked;
            if (normalized.Contains("consentno")) return OnSetConsentNoClicked;
            if (normalized.Contains("privacypolicy")) return OnShowPrivacyPolicyClicked;
            if (normalized.Contains("datasummary")) return OnShowDataSummaryClicked;

            // Connectivity
            if (normalized.Contains("checkconnectivity") || normalized.Contains("connectivitybutton")) return OnCheckConnectivityClicked;
            if (normalized.Contains("showtype") || normalized.Contains("connectiontype")) return OnShowConnectionTypeClicked;

            // Notifications
            if (normalized.Contains("requestpermission") || normalized.Contains("notificationpermission")) return OnRequestNotificationPermissionClicked;
            if (normalized.Contains("schedule5s") || normalized.Contains("schedule(5s)")) return OnScheduleNotification5sClicked;
            if (normalized.Contains("schedule1m") || normalized.Contains("schedule(1min)")) return OnScheduleNotification1mClicked;
            if (normalized.Contains("cancelall")) return OnCancelAllNotificationsClicked;
            if (normalized.Contains("showscheduled")) return OnShowScheduledNotificationsClicked;

            // Review
            if (normalized.Contains("requestreview")) return OnRequestReviewClicked;
            if (normalized.Contains("shouldprompt")) return OnCheckShouldPromptClicked;
            if (normalized.Contains("simulatelevel")) return OnSimulateLevelCompleteClicked;
            if (normalized.Contains("resetreview") || normalized == "resetbutton") return OnResetReviewDataClicked;

            // Update
            if (normalized.Contains("checkupdate") || normalized.Contains("checkforupdate")) return OnCheckForUpdateClicked;
            if (normalized.Contains("immediateupdate")) return OnStartImmediateUpdateClicked;
            if (normalized.Contains("flexibleupdate")) return OnStartFlexibleUpdateClicked;
            if (normalized.Contains("openstore")) return OnOpenStorePageClicked;

            // Debug
            if (normalized.Contains("toggleoverlay") || normalized.Contains("toggledebug") || normalized.Contains("debugoverlay")) return OnToggleDebugOverlayClicked;
            if (normalized.Contains("logtest")) return OnLogTestMessageClicked;
            if (normalized.Contains("clearlog")) return OnClearLogClicked;

            // Share
            if (normalized.Contains("sharetext")) return OnShareTextClicked;
            if (normalized.Contains("shareurl")) return OnShareURLClicked;
            if (normalized.Contains("sharescreenshot2")) return OnShareScreenshotClicked2;
            if (normalized.Contains("sharescreenshot")) return OnShareScreenshotClicked;

            // Consent
            if (normalized.Contains("showconsent")) return OnShowConsentDialogClicked;
            if (normalized.Contains("resetconsent")) return OnResetConsentClicked;

            // Engagement
            if (normalized.Contains("showengagement") || normalized.Contains("engagementdata")) return OnShowEngagementDataClicked;

            // Screenshot
            if (normalized.Contains("capturescreenshot")) return OnCaptureScreenshotClicked;

            return null;
        }

        #region Helpers

        private void Log(string msg) => DemoLogPanel.Instance?.LogInfo(msg);
        private void LogSuccess(string msg) => DemoLogPanel.Instance?.LogSuccess(msg);
        private void LogError(string msg) => DemoLogPanel.Instance?.LogError(msg);
        private void LogWarning(string msg) => DemoLogPanel.Instance?.LogWarning(msg);

        #endregion

        // ======================== AUTH ========================
        #region Auth

#if PFC_UGS && UNITY_SERVICES_CORE
        public async void OnSignInAnonymouslyClicked()
        {
            var s = ServiceLocator.Get<IAuthService>();
            if (s == null) { LogWarning("Auth service not available"); return; }
            Log("Signing in anonymously...");
            try
            {
                var result = await s.SignInAnonymouslyAsync();
                if (result.Success) LogSuccess($"Signed in! Player ID: {result.PlayerId}");
                else LogError($"Sign in failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Sign in error: {ex.Message}"); }
        }

        public void OnSignOutClicked()
        {
            var s = ServiceLocator.Get<IAuthService>();
            if (s == null) { LogWarning("Auth service not available"); return; }
            s.SignOut();
            LogSuccess("Signed out");
        }

        public async void OnDeleteAccountClicked()
        {
            var s = ServiceLocator.Get<IAuthService>();
            if (s == null) { LogWarning("Auth service not available"); return; }
            Log("Deleting account...");
            try
            {
                var success = await s.DeleteAccountAsync();
                if (success) LogSuccess("Account deleted");
                else LogError("Account deletion failed");
            }
            catch (Exception ex) { LogError($"Delete error: {ex.Message}"); }
        }

        public void OnShowPlayerIdClicked()
        {
            var s = ServiceLocator.Get<IAuthService>();
            if (s == null) { LogWarning("Auth service not available"); return; }
            Log($"Player ID: {s.PlayerId}");
            Log($"Is Signed In: {s.IsSignedIn}");
        }
#else
        public void OnSignInAnonymouslyClicked() => LogWarning("Auth requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnSignOutClicked() => LogWarning("Auth requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnDeleteAccountClicked() => LogWarning("Auth requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnShowPlayerIdClicked() => LogWarning("Auth requires PFC_UGS + UNITY_SERVICES_CORE defines");
#endif

        #endregion

        // ======================== ANALYTICS ========================
        #region Analytics

#if PFC_UGS && UNITY_SERVICES_CORE
        public void OnTrackCustomEventClicked()
        {
            var s = ServiceLocator.Get<IAnalyticsService>();
            if (s == null) { LogWarning("Analytics service not available"); return; }
            s.TrackEvent("demo_button_click");
            LogSuccess("Custom event tracked");
        }

        public void OnTrackLevelStartClicked()
        {
            var s = ServiceLocator.Get<IAnalyticsService>();
            if (s == null) { LogWarning("Analytics service not available"); return; }
            s.TrackLevelStart(1, "Demo Level");
            LogSuccess("Level start tracked");
        }

        public void OnTrackLevelCompleteClicked()
        {
            var s = ServiceLocator.Get<IAnalyticsService>();
            if (s == null) { LogWarning("Analytics service not available"); return; }
            s.TrackLevelComplete(1, 1000, 60f);
            LogSuccess("Level complete tracked");
        }

        public void OnTrackLevelFailClicked()
        {
            var s = ServiceLocator.Get<IAnalyticsService>();
            if (s == null) { LogWarning("Analytics service not available"); return; }
            s.TrackLevelFail(1, "demo_fail");
            LogSuccess("Level fail tracked");
        }

        public void OnTrackTutorialStartClicked()
        {
            var s = ServiceLocator.Get<IAnalyticsService>();
            if (s == null) { LogWarning("Analytics service not available"); return; }
            s.TrackTutorialStart();
            LogSuccess("Tutorial start tracked");
        }

        public void OnTrackTutorialCompleteClicked()
        {
            var s = ServiceLocator.Get<IAnalyticsService>();
            if (s == null) { LogWarning("Analytics service not available"); return; }
            s.TrackTutorialComplete();
            LogSuccess("Tutorial complete tracked");
        }

        public void OnTrackScreenViewClicked()
        {
            var s = ServiceLocator.Get<IAnalyticsService>();
            if (s == null) { LogWarning("Analytics service not available"); return; }
            s.TrackScreenView("DemoScreen");
            LogSuccess("Screen view tracked");
        }

        public void OnFlushAnalyticsClicked()
        {
            var s = ServiceLocator.Get<IAnalyticsService>();
            if (s == null) { LogWarning("Analytics service not available"); return; }
            s.Flush();
            LogSuccess("Analytics flushed");
        }
#else
        public void OnTrackCustomEventClicked() => LogWarning("Analytics requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnTrackLevelStartClicked() => LogWarning("Analytics requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnTrackLevelCompleteClicked() => LogWarning("Analytics requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnTrackLevelFailClicked() => LogWarning("Analytics requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnTrackTutorialStartClicked() => LogWarning("Analytics requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnTrackTutorialCompleteClicked() => LogWarning("Analytics requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnTrackScreenViewClicked() => LogWarning("Analytics requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnFlushAnalyticsClicked() => LogWarning("Analytics requires PFC_UGS + UNITY_SERVICES_CORE defines");
#endif

        #endregion

        // ======================== ADS ========================
        #region Ads

#if PFC_APPODEAL
        public void OnShowRewardedAdClicked()
        {
            if (!Appodeal.isLoaded(Appodeal.REWARDED_VIDEO))
            { LogWarning("Rewarded ad not loaded"); return; }
            Log("Showing rewarded ad...");
            Appodeal.show(Appodeal.REWARDED_VIDEO);
            LogSuccess("Rewarded ad shown");
        }

        public void OnShowInterstitialClicked()
        {
            if (!Appodeal.isLoaded(Appodeal.INTERSTITIAL))
            { LogWarning("Interstitial not loaded"); return; }
            Log("Showing interstitial...");
            Appodeal.show(Appodeal.INTERSTITIAL);
            LogSuccess("Interstitial shown");
        }

        public void OnShowBannerClicked()
        {
            Appodeal.show(Appodeal.BANNER_BOTTOM);
            LogSuccess("Banner shown");
        }

        public void OnHideBannerClicked()
        {
            Appodeal.hide(Appodeal.BANNER);
            LogSuccess("Banner hidden");
        }

        public void OnRequestATTClicked()
        {
            LogWarning("ATT is iOS only — use on device");
        }

        public void OnCheckAdStatusClicked()
        {
            Log($"Rewarded Ready: {Appodeal.isLoaded(Appodeal.REWARDED_VIDEO)}");
            Log($"Interstitial Ready: {Appodeal.isLoaded(Appodeal.INTERSTITIAL)}");
            Log($"Banner Ready: {Appodeal.isLoaded(Appodeal.BANNER)}");
        }

        public void OnUpdateGDPRConsentYesClicked()
        {
            LogSuccess("GDPR consent: Personalized (saved locally)");
        }

        public void OnUpdateGDPRConsentNoClicked()
        {
            LogSuccess("GDPR consent: Non-personalized (saved locally)");
        }
#else
        public void OnShowRewardedAdClicked() => LogWarning("Ads requires PFC_APPODEAL define");
        public void OnShowInterstitialClicked() => LogWarning("Ads requires PFC_APPODEAL define");
        public void OnShowBannerClicked() => LogWarning("Ads requires PFC_APPODEAL define");
        public void OnHideBannerClicked() => LogWarning("Ads requires PFC_APPODEAL define");
        public void OnRequestATTClicked() => LogWarning("Ads requires PFC_APPODEAL define");
        public void OnCheckAdStatusClicked() => LogWarning("Ads requires PFC_APPODEAL define");
        public void OnUpdateGDPRConsentYesClicked() => LogWarning("Ads requires PFC_APPODEAL define");
        public void OnUpdateGDPRConsentNoClicked() => LogWarning("Ads requires PFC_APPODEAL define");
#endif

        #endregion

        // ======================== LEADERBOARDS ========================
        #region Leaderboards

#if PFC_UGS && UNITY_SERVICES_CORE
        public async void OnSubmitScoreClicked()
        {
            var s = ServiceLocator.Get<ILeaderboardsService>();
            if (s == null) { LogWarning("Leaderboard service not available"); return; }
            string id = _leaderboardIdInput?.text ?? "default";
            long score = 100;
            long.TryParse(_scoreInput?.text ?? "100", out score);
            Log($"Submitting score {score} to {id}...");
            try
            {
                var result = await s.SubmitScoreAsync(id, score);
                if (result.Success) LogSuccess("Score submitted!");
                else LogError($"Submit failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Submit error: {ex.Message}"); }
        }

        public async void OnGetPlayerScoreClicked()
        {
            var s = ServiceLocator.Get<ILeaderboardsService>();
            if (s == null) { LogWarning("Leaderboard service not available"); return; }
            string id = _leaderboardIdInput?.text ?? "default";
            Log($"Getting player score from {id}...");
            try
            {
                var result = await s.GetPlayerScoreAsync(id);
                if (result.Success) LogSuccess($"Your score: {result.Data?.Score}");
                else LogError($"Get score failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Get score error: {ex.Message}"); }
        }

        public async void OnGetTopScoresClicked()
        {
            var s = ServiceLocator.Get<ILeaderboardsService>();
            if (s == null) { LogWarning("Leaderboard service not available"); return; }
            string id = _leaderboardIdInput?.text ?? "default";
            Log($"Getting top 10 from {id}...");
            try
            {
                var result = await s.GetScoresAsync(id, 0, 10);
                if (result.Success && result.Data?.Entries != null)
                {
                    LogSuccess($"Got {result.Data.Entries.Count} entries");
                    foreach (var entry in result.Data.Entries)
                        Log($"  #{entry.Rank}: {entry.PlayerId} - {entry.Score}");
                }
                else LogError($"Get scores failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Get scores error: {ex.Message}"); }
        }

        public async void OnUnlockAchievementClicked()
        {
            var s = ServiceLocator.Get<ILeaderboardsService>();
            if (s == null) { LogWarning("Leaderboard service not available"); return; }
            Log("Unlocking demo achievement...");
            try
            {
                var result = await s.UnlockAchievementAsync("demo_achievement");
                if (result.Success) LogSuccess("Achievement unlocked!");
                else LogError($"Unlock failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Unlock error: {ex.Message}"); }
        }
#else
        public void OnSubmitScoreClicked() => LogWarning("Leaderboards requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnGetPlayerScoreClicked() => LogWarning("Leaderboards requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnGetTopScoresClicked() => LogWarning("Leaderboards requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnUnlockAchievementClicked() => LogWarning("Leaderboards requires PFC_UGS + UNITY_SERVICES_CORE defines");
#endif

        #endregion

        // ======================== REMOTE CONFIG ========================
        #region Remote Config

#if PFC_UGS && UNITY_SERVICES_CORE
        public async void OnFetchConfigClicked()
        {
            var s = ServiceLocator.Get<IRemoteConfigService>();
            if (s == null) { LogWarning("Remote Config service not available"); return; }
            Log("Fetching remote config...");
            try
            {
                var success = await s.FetchAsync();
                if (success) LogSuccess("Config fetched!");
                else LogError("Config fetch failed");
            }
            catch (Exception ex) { LogError($"Fetch error: {ex.Message}"); }
        }

        public void OnGetBoolConfigClicked()
        {
            var s = ServiceLocator.Get<IRemoteConfigService>();
            if (s == null) { LogWarning("Remote Config service not available"); return; }
            string key = _configKeyInput?.text ?? "test_bool";
            Log($"Config [{key}] = {s.GetBool(key, false)} (bool)");
        }

        public void OnGetIntConfigClicked()
        {
            var s = ServiceLocator.Get<IRemoteConfigService>();
            if (s == null) { LogWarning("Remote Config service not available"); return; }
            string key = _configKeyInput?.text ?? "test_int";
            Log($"Config [{key}] = {s.GetInt(key, 0)} (int)");
        }

        public void OnGetStringConfigClicked()
        {
            var s = ServiceLocator.Get<IRemoteConfigService>();
            if (s == null) { LogWarning("Remote Config service not available"); return; }
            string key = _configKeyInput?.text ?? "test_string";
            Log($"Config [{key}] = \"{s.GetString(key, "")}\" (string)");
        }

        public void OnShowAllKeysClicked()
        {
            var s = ServiceLocator.Get<IRemoteConfigService>();
            if (s == null) { LogWarning("Remote Config service not available"); return; }
            Log($"Remote Config keys: {string.Join(", ", s.GetAllKeys())}");
        }
#else
        public void OnFetchConfigClicked() => LogWarning("Remote Config requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnGetBoolConfigClicked() => LogWarning("Remote Config requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnGetIntConfigClicked() => LogWarning("Remote Config requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnGetStringConfigClicked() => LogWarning("Remote Config requires PFC_UGS + UNITY_SERVICES_CORE defines");
        public void OnShowAllKeysClicked() => LogWarning("Remote Config requires PFC_UGS + UNITY_SERVICES_CORE defines");
#endif

        #endregion

        // ======================== CLOUD SAVE ========================
        #region Cloud Save

#if PFC_CLOUDSAVE && UGS_CLOUDSAVE
        public async void OnCloudSaveDataClicked()
        {
            var s = ServiceLocator.Get<ICloudSaveService>();
            if (s == null) { LogWarning("Cloud Save service not available"); return; }
            string key = _cloudSaveKeyInput?.text ?? "test_key";
            string value = _cloudSaveValueInput?.text ?? "test_value";
            Log($"Saving: {key} = {value}");
            try
            {
                var result = await s.SaveAsync(key, value);
                if (result.Success) LogSuccess("Saved to cloud!");
                else LogError($"Save failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Save error: {ex.Message}"); }
        }

        public async void OnCloudLoadDataClicked()
        {
            var s = ServiceLocator.Get<ICloudSaveService>();
            if (s == null) { LogWarning("Cloud Save service not available"); return; }
            string key = _cloudSaveKeyInput?.text ?? "test_key";
            Log($"Loading: {key}");
            try
            {
                var result = await s.LoadAsync<string>(key);
                if (result.Success) LogSuccess($"Loaded: {result.Data}");
                else LogError($"Load failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Load error: {ex.Message}"); }
        }

        public async void OnCloudDeleteDataClicked()
        {
            var s = ServiceLocator.Get<ICloudSaveService>();
            if (s == null) { LogWarning("Cloud Save service not available"); return; }
            string key = _cloudSaveKeyInput?.text ?? "test_key";
            Log($"Deleting: {key}");
            try
            {
                var result = await s.DeleteAsync(key);
                if (result.Success) LogSuccess("Deleted!");
                else LogError($"Delete failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Delete error: {ex.Message}"); }
        }

        public async void OnCloudGetKeysClicked()
        {
            var s = ServiceLocator.Get<ICloudSaveService>();
            if (s == null) { LogWarning("Cloud Save service not available"); return; }
            Log("Getting cloud save keys...");
            try
            {
                var result = await s.GetKeysAsync();
                if (result.Success) LogSuccess($"Keys: {string.Join(", ", result.Data)}");
                else LogError($"Get keys failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Get keys error: {ex.Message}"); }
        }

        public async void OnCloudSyncClicked()
        {
            var s = ServiceLocator.Get<ICloudSaveService>();
            if (s == null) { LogWarning("Cloud Save service not available"); return; }
            Log("Syncing...");
            try
            {
                var result = await s.SyncAsync();
                if (result.Success) LogSuccess("Synced!");
                else LogError($"Sync failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Sync error: {ex.Message}"); }
        }
#else
        public void OnCloudSaveDataClicked() => LogWarning("Cloud Save requires PFC_CLOUDSAVE + UGS_CLOUDSAVE defines");
        public void OnCloudLoadDataClicked() => LogWarning("Cloud Save requires PFC_CLOUDSAVE + UGS_CLOUDSAVE defines");
        public void OnCloudDeleteDataClicked() => LogWarning("Cloud Save requires PFC_CLOUDSAVE + UGS_CLOUDSAVE defines");
        public void OnCloudGetKeysClicked() => LogWarning("Cloud Save requires PFC_CLOUDSAVE + UGS_CLOUDSAVE defines");
        public void OnCloudSyncClicked() => LogWarning("Cloud Save requires PFC_CLOUDSAVE + UGS_CLOUDSAVE defines");
#endif

        #endregion

        // ======================== USER PROFILE ========================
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
            string name = _usernameInput?.text ?? "";
            if (!string.IsNullOrEmpty(name))
            {
                _currentProfile.Username = name;
                LogSuccess($"Username updated to: {name}");
                UpdateProfileDisplay();
            }
            else LogWarning("Please enter a username");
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
                LogSuccess($"Added 50 XP. LEVEL UP! Now level {_currentProfile.Level}");
            else
                LogSuccess($"Added 50 XP. Total: {_currentProfile.XP}");
            UpdateProfileDisplay();
        }

        public void OnShowProfileClicked() => Log(_currentProfile.ToString());

        private void UpdateProfileDisplay()
        {
            if (_profileDisplayText != null)
                _profileDisplayText.text = _currentProfile.ToString();
        }

        #endregion

        // ======================== PROFILE IMAGE ========================
        #region Profile Image

        private ProfileImageHandler _profileImageHandler;

        private ProfileImageHandler GetProfileImageHandler()
        {
            if (_profileImageHandler == null)
                _profileImageHandler = ProfileImageHandler.Instance;
            if (_profileImageHandler == null)
                _profileImageHandler = FindFirstObjectByType<ProfileImageHandler>();
            if (_profileImageHandler == null)
            {
                // Auto-create if missing from scene
                var go = new GameObject("ProfileImageHandler");
                _profileImageHandler = go.AddComponent<ProfileImageHandler>();
                Log("Auto-created ProfileImageHandler (was missing from scene)");
            }
            return _profileImageHandler;
        }

        public void OnPickFromGalleryClicked()
        {
            var handler = GetProfileImageHandler();
            if (handler != null) handler.PickImageFromGallery();
        }

        public void OnTakePhotoClicked()
        {
            var handler = GetProfileImageHandler();
            if (handler != null) handler.TakePhotoWithCamera();
        }

        public void OnCropImageClicked()
        {
            var handler = GetProfileImageHandler();
            if (handler != null) handler.CropImage();
        }

        public void OnSaveImageToCloudClicked()
        {
            var handler = GetProfileImageHandler();
            if (handler != null) handler.SaveProfileImageToCloud();
        }

        public void OnLoadImageFromCloudClicked()
        {
            var handler = GetProfileImageHandler();
            if (handler != null) handler.LoadProfileImageFromCloud();
        }

        public void OnClearImageClicked()
        {
            var handler = GetProfileImageHandler();
            if (handler != null) handler.ClearImage();
        }

        #endregion

        // ======================== NATIVE TOAST ========================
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

        // ======================== HAPTICS ========================
        #region Haptics

        public void OnPlayHapticLightClicked()
        {
            var s = ServiceLocator.Get<IHapticsService>();
            if (s == null) { LogWarning("Haptics service not available"); return; }
            s.Play(HapticType.Light);
            LogSuccess("Light haptic played");
        }

        public void OnPlayHapticMediumClicked()
        {
            var s = ServiceLocator.Get<IHapticsService>();
            if (s == null) { LogWarning("Haptics service not available"); return; }
            s.Play(HapticType.Medium);
            LogSuccess("Medium haptic played");
        }

        public void OnPlayHapticHeavyClicked()
        {
            var s = ServiceLocator.Get<IHapticsService>();
            if (s == null) { LogWarning("Haptics service not available"); return; }
            s.Play(HapticType.Heavy);
            LogSuccess("Heavy haptic played");
        }

        public void OnPlayHapticSuccessClicked()
        {
            var s = ServiceLocator.Get<IHapticsService>();
            if (s == null) { LogWarning("Haptics service not available"); return; }
            s.Play(HapticType.Success);
            LogSuccess("Success haptic played");
        }

        public void OnPlayHapticErrorClicked()
        {
            var s = ServiceLocator.Get<IHapticsService>();
            if (s == null) { LogWarning("Haptics service not available"); return; }
            s.Play(HapticType.Error);
            LogSuccess("Error haptic played");
        }

        public void OnToggleHapticsClicked()
        {
            var s = ServiceLocator.Get<IHapticsService>();
            if (s == null) { LogWarning("Haptics service not available"); return; }
            s.IsEnabled = !s.IsEnabled;
            LogSuccess($"Haptics {(s.IsEnabled ? "enabled" : "disabled")}");
        }

        #endregion

        // ======================== RATE LIMIT ========================
        #region Rate Limit

        public void OnCheckCooldownClicked()
        {
            var s = ServiceLocator.Get<IRateLimitService>();
            if (s == null) { LogWarning("Rate Limit service not available"); return; }
            string key = _rateLimitKeyInput?.text ?? "test_action";
            if (s.CanExecute(key))
                LogSuccess($"[{key}] Can execute");
            else
                LogWarning($"[{key}] On cooldown: {s.GetRemainingTime(key)}");
        }

        public void OnStartCooldownClicked()
        {
            var s = ServiceLocator.Get<IRateLimitService>();
            if (s == null) { LogWarning("Rate Limit service not available"); return; }
            string key = _rateLimitKeyInput?.text ?? "test_action";
            int seconds = 30;
            int.TryParse(_cooldownSecondsInput?.text ?? "30", out seconds);
            s.Execute(key, TimeSpan.FromSeconds(seconds));
            LogSuccess($"[{key}] Started {seconds}s cooldown");
        }

        public void OnResetCooldownClicked()
        {
            var s = ServiceLocator.Get<IRateLimitService>();
            if (s == null) { LogWarning("Rate Limit service not available"); return; }
            string key = _rateLimitKeyInput?.text ?? "test_action";
            s.Reset(key);
            LogSuccess($"[{key}] Cooldown reset");
        }

        public void OnShowRemainingTimeClicked()
        {
            var s = ServiceLocator.Get<IRateLimitService>();
            if (s == null) { LogWarning("Rate Limit service not available"); return; }
            string key = _rateLimitKeyInput?.text ?? "test_action";
            Log($"[{key}] Remaining: {s.GetRemainingTime(key).TotalSeconds:F1}s");
        }

        #endregion

        // ======================== GDPR ========================
        #region GDPR

        public async void OnExportUserDataClicked()
        {
            var s = ServiceLocator.Get<IGDPRService>();
            if (s == null) { LogWarning("GDPR service not available"); return; }
            Log("Exporting user data...");
            try
            {
                var result = await s.ExportUserDataAsync();
                if (result.Success) LogSuccess("Data exported!");
                else LogError($"Export failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Export error: {ex.Message}"); }
        }

        public async void OnDeleteUserDataClicked()
        {
            var s = ServiceLocator.Get<IGDPRService>();
            if (s == null) { LogWarning("GDPR service not available"); return; }
            Log("Deleting user data...");
            try
            {
                var result = await s.DeleteUserDataAsync();
                if (result.Success) LogSuccess("Data deleted!");
                else LogError($"Delete failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Delete error: {ex.Message}"); }
        }

        public void OnSetConsentYesClicked()
        {
            var s = ServiceLocator.Get<IGDPRService>();
            if (s == null) { LogWarning("GDPR service not available"); return; }
            s.SetDataCollectionConsent(true);
            LogSuccess("Consent: Yes");
        }

        public void OnSetConsentNoClicked()
        {
            var s = ServiceLocator.Get<IGDPRService>();
            if (s == null) { LogWarning("GDPR service not available"); return; }
            s.SetDataCollectionConsent(false);
            LogSuccess("Consent: No");
        }

        public void OnShowPrivacyPolicyClicked()
        {
            var s = ServiceLocator.Get<IGDPRService>();
            if (s == null) { LogWarning("GDPR service not available"); return; }
            s.ShowPrivacyPolicy();
            Log("Opening privacy policy...");
        }

        public void OnShowDataSummaryClicked()
        {
            var s = ServiceLocator.Get<IGDPRService>();
            if (s == null) { LogWarning("GDPR service not available"); return; }
            var summary = s.GetDataCollectionSummary();
            Log($"Analytics: {summary.CollectsAnalytics}, Device: {summary.CollectsDeviceInfo}, Progress: {summary.CollectsGameProgress}");
        }

        #endregion

        // ======================== CONNECTIVITY ========================
        #region Connectivity

        public void OnCheckConnectivityClicked()
        {
            var s = ServiceLocator.Get<IConnectivityService>();
            if (s != null)
            {
                if (s.IsOnline) LogSuccess($"Online - {s.ConnectionType}");
                else LogWarning("Offline");
            }
            else
                Log($"Network reachability: {Application.internetReachability}");
        }

        public void OnShowConnectionTypeClicked()
        {
            var s = ServiceLocator.Get<IConnectivityService>();
            if (s == null) { LogWarning("Connectivity service not available"); return; }
            Log($"Connection type: {s.ConnectionType}, Online: {s.IsOnline}");
        }

        #endregion

        // ======================== NOTIFICATIONS ========================
        #region Notifications

#if PFC_NOTIFS && UNITY_NOTIFICATIONS
        public async void OnRequestNotificationPermissionClicked()
        {
            var s = ServiceLocator.Get<INotificationService>();
            if (s == null) { LogWarning("Notification service not available"); return; }
            Log("Requesting notification permission...");
            try
            {
                var granted = await s.RequestPermissionAsync();
                if (granted) LogSuccess("Permission granted!");
                else LogWarning("Permission denied");
            }
            catch (Exception ex) { LogError($"Permission error: {ex.Message}"); }
        }

        public void OnScheduleNotification5sClicked()
        {
            var s = ServiceLocator.Get<INotificationService>();
            if (s == null) { LogWarning("Notification service not available"); return; }
            var data = NotificationData.Create("PFC Demo", "This is a test notification!", TimeSpan.FromSeconds(5));
            var id = s.Schedule(data);
            LogSuccess($"Notification scheduled (5s), id: {id}");
        }

        public void OnScheduleNotification1mClicked()
        {
            var s = ServiceLocator.Get<INotificationService>();
            if (s == null) { LogWarning("Notification service not available"); return; }
            var data = NotificationData.Create("PFC Demo", "1 minute notification!", TimeSpan.FromMinutes(1));
            var id = s.Schedule(data);
            LogSuccess($"Notification scheduled (1min), id: {id}");
        }

        public void OnCancelAllNotificationsClicked()
        {
            var s = ServiceLocator.Get<INotificationService>();
            if (s == null) { LogWarning("Notification service not available"); return; }
            s.CancelAll();
            LogSuccess("All notifications cancelled");
        }

        public void OnShowScheduledNotificationsClicked()
        {
            var s = ServiceLocator.Get<INotificationService>();
            if (s == null) { LogWarning("Notification service not available"); return; }
            Log($"Has permission: {s.HasPermission}, Available: {s.IsAvailable}");
        }
#else
        public void OnRequestNotificationPermissionClicked() => LogWarning("Notifications requires PFC_NOTIFS + UNITY_NOTIFICATIONS defines");
        public void OnScheduleNotification5sClicked() => LogWarning("Notifications requires PFC_NOTIFS + UNITY_NOTIFICATIONS defines");
        public void OnScheduleNotification1mClicked() => LogWarning("Notifications requires PFC_NOTIFS + UNITY_NOTIFICATIONS defines");
        public void OnCancelAllNotificationsClicked() => LogWarning("Notifications requires PFC_NOTIFS + UNITY_NOTIFICATIONS defines");
        public void OnShowScheduledNotificationsClicked() => LogWarning("Notifications requires PFC_NOTIFS + UNITY_NOTIFICATIONS defines");
#endif

        #endregion

        // ======================== REVIEW ========================
        #region Review

#if PFC_REVIEW
        public async void OnRequestReviewClicked()
        {
            var s = ServiceLocator.Get<IReviewService>();
            if (s == null) { LogWarning("Review service not available"); return; }
            Log("Requesting review...");
            try
            {
                var result = await s.RequestReviewAsync();
                if (result.Success) LogSuccess($"Review requested! Was shown: {result.WasShown}");
                else LogError($"Review failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Review error: {ex.Message}"); }
        }

        public void OnCheckShouldPromptClicked()
        {
            var s = ServiceLocator.Get<IReviewService>();
            if (s == null) { LogWarning("Review service not available"); return; }
            Log($"Should prompt: {s.ShouldPromptReview()}, Sessions: {s.SessionCount}, Highest level: {s.HighestLevelCompleted}");
        }

        public void OnSimulateLevelCompleteClicked()
        {
            var s = ServiceLocator.Get<IReviewService>();
            if (s == null) { LogWarning("Review service not available"); return; }
            s.OnLevelComplete(1);
            LogSuccess("Level complete recorded for review tracking");
        }

        public void OnResetReviewDataClicked()
        {
            var s = ServiceLocator.Get<IReviewService>();
            if (s == null) { LogWarning("Review service not available"); return; }
            s.Reset();
            LogSuccess("Review data reset");
        }
#else
        public void OnRequestReviewClicked() => LogWarning("Review requires PFC_REVIEW define");
        public void OnCheckShouldPromptClicked() => LogWarning("Review requires PFC_REVIEW define");
        public void OnSimulateLevelCompleteClicked() => LogWarning("Review requires PFC_REVIEW define");
        public void OnResetReviewDataClicked() => LogWarning("Review requires PFC_REVIEW define");
#endif

        #endregion

        // ======================== UPDATE ========================
        #region Update

#if PFC_UPDATE
        public async void OnCheckForUpdateClicked()
        {
            var s = ServiceLocator.Get<IUpdateService>();
            if (s == null) { LogWarning("Update service not available"); return; }
            Log("Checking for update...");
            try
            {
                var result = await s.CheckForUpdateAsync();
                if (result.UpdateAvailable) LogSuccess($"Update available! v{result.Info?.Version}");
                else Log("No update available");
            }
            catch (Exception ex) { LogError($"Update check error: {ex.Message}"); }
        }

        public async void OnStartImmediateUpdateClicked()
        {
            var s = ServiceLocator.Get<IUpdateService>();
            if (s == null) { LogWarning("Update service not available"); return; }
            Log("Starting immediate update...");
            try
            {
                var result = await s.StartImmediateUpdateAsync();
                if (result.Success) LogSuccess("Update started!");
                else LogError($"Update failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Update error: {ex.Message}"); }
        }

        public async void OnStartFlexibleUpdateClicked()
        {
            var s = ServiceLocator.Get<IUpdateService>();
            if (s == null) { LogWarning("Update service not available"); return; }
            Log("Starting flexible update...");
            try
            {
                var result = await s.StartFlexibleUpdateAsync();
                if (result.Success) LogSuccess("Flexible update started!");
                else LogError($"Update failed: {result.Error}");
            }
            catch (Exception ex) { LogError($"Update error: {ex.Message}"); }
        }

        public void OnOpenStorePageClicked()
        {
            var s = ServiceLocator.Get<IUpdateService>();
            if (s == null) { LogWarning("Update service not available"); return; }
            s.OpenStorePage();
            Log("Opening store page...");
        }
#else
        public void OnCheckForUpdateClicked() => LogWarning("Update requires PFC_UPDATE define");
        public void OnStartImmediateUpdateClicked() => LogWarning("Update requires PFC_UPDATE define");
        public void OnStartFlexibleUpdateClicked() => LogWarning("Update requires PFC_UPDATE define");
        public void OnOpenStorePageClicked() => LogWarning("Update requires PFC_UPDATE define");
#endif

        #endregion

        // ======================== DEBUG ========================
        #region Debug

#if PFC_DEBUG
        public void OnToggleDebugOverlayClicked()
        {
            var s = ServiceLocator.Get<IDebugService>();
            if (s == null) { LogWarning("Debug service not available"); return; }
            s.ToggleOverlay();
            Log("Debug overlay toggled");
        }
#else
        public void OnToggleDebugOverlayClicked() => LogWarning("Debug requires PFC_DEBUG define");
#endif

        public void OnLogTestMessageClicked()
        {
            Log("Test log message");
            LogSuccess("Success test");
            LogWarning("Warning test");
            LogError("Error test");
        }

        public void OnClearLogClicked() => DemoLogPanel.Instance?.Clear();

        #endregion

        // ======================== SHARE ========================
        #region Share

        public async void OnShareTextClicked()
        {
            if (!Share.IsPlatformSupported) { LogWarning("Share not supported on this platform"); return; }
            Log("Sharing text...");
            try
            {
                var success = await Share.ItemAsync("Hello from PFC Demo! 🎮");
                if (success) LogSuccess("Shared!");
                else LogWarning("Share cancelled or failed");
            }
            catch (Exception ex) { LogError($"Share error: {ex.Message}"); }
        }

        public async void OnShareURLClicked()
        {
            if (!Share.IsPlatformSupported) { LogWarning("Share not supported on this platform"); return; }
            Log("Sharing URL...");
            try
            {
                var success = await Share.ItemAsync("https://play.google.com/store");
                if (success) LogSuccess("Shared!");
                else LogWarning("Share cancelled or failed");
            }
            catch (Exception ex) { LogError($"Share error: {ex.Message}"); }
        }

        public void OnShareScreenshotClicked()
        {
            StartCoroutine(CaptureAndShareScreenshot());
        }

        private IEnumerator CaptureAndShareScreenshot()
        {
            Log("Capturing screenshot...");
            yield return new WaitForEndOfFrame();

            // Capture via ReadPixels (reliable on all platforms)
            Texture2D tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();

            string path = Path.Combine(Application.persistentDataPath, $"share_{DateTime.Now:yyyyMMdd_HHmmss}.png");
            byte[] bytes = tex.EncodeToPNG();
            Destroy(tex);

            if (bytes != null && bytes.Length > 0)
            {
                File.WriteAllBytes(path, bytes);
                Log($"Screenshot saved ({bytes.Length / 1024}KB). Sharing...");

                if (Share.IsPlatformSupported)
                {
                    Share.Item(path, success =>
                    {
                        if (success) LogSuccess("Screenshot shared!");
                        else LogWarning("Share cancelled or failed");
                    });
                }
                else
                {
                    LogSuccess($"Screenshot saved to: {path}");
                }
            }
            else
            {
                LogError("Screenshot capture failed");
            }
        }

        #endregion

        // ======================== CONSENT ========================
        #region Consent

        public void OnShowConsentDialogClicked()
        {
            ConsentManager.ShowIfNeeded((accepted) =>
            {
                if (accepted) LogSuccess("User accepted consent");
                else LogWarning("User declined consent");
            });
        }

        public void OnResetConsentClicked()
        {
            ConsentManager.Reset();
            Log("Consent reset");
        }

        #endregion

        // ======================== ENGAGEMENT ========================
        #region Engagement

        public void OnShowEngagementDataClicked()
        {
            var s = ServiceLocator.Get<IEngagementService>();
            if (s == null) { LogWarning("Engagement service not available"); return; }
            Log($"Sessions: {s.SessionCount} | Consecutive: {s.ConsecutiveDays}d | Total Play: {s.TotalPlayTime / 3600:F1}h | Current: {s.CurrentSessionDuration:F0}s | Since Install: {s.DaysSinceInstall}d | First: {s.IsFirstSession}");
        }

        #endregion

        // ======================== SCREENSHOT CAPTURE ========================
        #region Screenshot Capture

        public void OnCaptureScreenshotClicked()
        {
            var s = ServiceLocator.Get<IScreenshotService>();
            if (s == null) { LogWarning("Screenshot service not available"); return; }
            DoCaptureScreenshotAsync(s);
        }

        private async void DoCaptureScreenshotAsync(IScreenshotService s)
        {
            try
            {
                var path = await s.CaptureAndSaveAsync();
                LogSuccess($"Screenshot saved: {path}");
            }
            catch (Exception ex) { LogError($"Screenshot error: {ex.Message}"); }
        }

        public void OnShareScreenshotClicked2()
        {
            var s = ServiceLocator.Get<IScreenshotService>();
            if (s == null) { LogWarning("Screenshot service not available"); return; }
            DoShareScreenshotAsync(s);
        }

        private async void DoShareScreenshotAsync(IScreenshotService s)
        {
            try
            {
                var path = await s.CaptureAndShareAsync("Check this out!");
                LogSuccess($"Screenshot shared: {path}");
            }
            catch (Exception ex) { LogError($"Share error: {ex.Message}"); }
        }

        #endregion
    }

    public static class UnityMainThread
    {
        private static readonly Queue<Action> _actions = new Queue<Action>();

        public static void Execute(Action action)
        {
            lock (_actions) { _actions.Enqueue(action); }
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
                        _actions.Dequeue()?.Invoke();
                }
            }
        }
    }
}
