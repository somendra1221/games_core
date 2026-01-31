using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;


namespace PFC.Demo.Editor
{
    /// <summary>
    /// Editor utility to wire up DemoScene button OnClick events to PFCDemoController methods.
    /// </summary>
    public static class DemoSceneButtonWirer
    {
        [MenuItem("PFC/Wire Up Demo Scene Buttons")]
        public static void WireUpButtons()
        {
            // Find PFCDemoController in the scene
            var controller = Object.FindFirstObjectByType<PFCDemoController>();
            if (controller == null)
            {
                UnityEngine.Debug.LogError("[DemoSceneButtonWirer] PFCDemoController not found in the scene!");
                return;
            }

            UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Found PFCDemoController on: {controller.gameObject.name}");

            // Find all buttons in the scene
            var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Found {buttons.Length} buttons in scene:");
            foreach (var btn in buttons)
            {
                UnityEngine.Debug.Log($"  - Button: {btn.gameObject.name}");
            }

            int wiredCount = 0;
            int skippedCount = 0;

            foreach (var button in buttons)
            {
                string buttonName = button.gameObject.name;
                string methodName = GetMethodNameForButton(buttonName);

                if (string.IsNullOrEmpty(methodName))
                {
                    UnityEngine.Debug.LogWarning($"[DemoSceneButtonWirer] No method mapping for button: {buttonName}");
                    skippedCount++;
                    continue;
                }

                // Find the method on PFCDemoController
                var method = typeof(PFCDemoController).GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
                if (method == null)
                {
                    UnityEngine.Debug.LogError($"[DemoSceneButtonWirer] Method not found on PFCDemoController: {methodName}");
                    continue;
                }

                // Clear existing listeners
                button.onClick = new Button.ButtonClickedEvent();

                // Add the listener using UnityEventTools for persistent listener
                var action = System.Delegate.CreateDelegate(typeof(UnityAction), controller, method) as UnityAction;
                if (action == null)
                {
                    UnityEngine.Debug.LogError($"[DemoSceneButtonWirer] Failed to create delegate for: {methodName}");
                    continue;
                }

                UnityEventTools.AddPersistentListener(button.onClick, action);

                // Verify the listener was added
                int listenerCount = button.onClick.GetPersistentEventCount();
                UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Wired: {buttonName} -> {methodName} (listeners: {listenerCount})");
                wiredCount++;
            }

            // Wire up InputFields
            WireUpInputFields(controller);

            // Mark scene as dirty so it can be saved
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

            UnityEngine.Debug.Log($"[DemoSceneButtonWirer] ========== SUMMARY ==========");
            UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Buttons found: {buttons.Length}");
            UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Buttons wired: {wiredCount}");
            UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Buttons skipped (no mapping): {skippedCount}");
            UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Remember to SAVE THE SCENE (Ctrl+S)!");
        }

        private static void WireUpInputFields(PFCDemoController controller)
        {
            var controllerType = typeof(PFCDemoController);
            var inputFields = Object.FindObjectsByType<InputField>(FindObjectsSortMode.None);

            UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Found {inputFields.Length} input fields:");
            foreach (var inf in inputFields)
            {
                UnityEngine.Debug.Log($"  - {inf.gameObject.name}");
            }

            // Each field can have multiple name patterns to match against
            var fieldMappings = new (string fieldName, string[] patterns)[]
            {
                ("_usernameInput", new[] { "UsernameInput", "Username", "UserName" }),
                ("_toastMessageInput", new[] { "ToastMessageInput", "ToastMessage", "Toast" }),
                ("_cloudSaveKeyInput", new[] { "CloudSaveKeyInput", "CloudSaveKey", "CloudKey", "SaveKey", "KeyInput" }),
                ("_cloudSaveValueInput", new[] { "CloudSaveValueInput", "CloudSaveValue", "CloudValue", "SaveValue", "ValueInput" }),
                ("_leaderboardIdInput", new[] { "LeaderboardIdInput", "LeaderboardId", "Leaderboard" }),
                ("_scoreInput", new[] { "ScoreInput", "Score" }),
                ("_configKeyInput", new[] { "ConfigKeyInput", "ConfigKey", "Config" }),
                ("_rateLimitKeyInput", new[] { "RateLimitKeyInput", "RateLimitKey", "RateLimit" }),
                ("_cooldownSecondsInput", new[] { "CooldownSecondsInput", "CooldownSeconds", "Cooldown" }),
            };

            foreach (var (fieldName, patterns) in fieldMappings)
            {
                var field = controllerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null)
                {
                    UnityEngine.Debug.LogWarning($"[DemoSceneButtonWirer] Field not found: {fieldName}");
                    continue;
                }

                bool found = false;
                foreach (var inputField in inputFields)
                {
                    string normalizedName = inputField.gameObject.name.Replace(" ", "").Replace("_", "").Replace("-", "").ToLower();

                    foreach (var pattern in patterns)
                    {
                        string normalizedPattern = pattern.ToLower();
                        if (normalizedName.Contains(normalizedPattern))
                        {
                            field.SetValue(controller, inputField);
                            UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Assigned InputField: {fieldName} = {inputField.gameObject.name} (matched: {pattern})");
                            found = true;
                            break;
                        }
                    }
                    if (found) break;
                }

                if (!found)
                {
                    UnityEngine.Debug.LogWarning($"[DemoSceneButtonWirer] No InputField found for: {fieldName}");
                }
            }

            // Wire up profile display text
            var textField = controllerType.GetField("_profileDisplayText", BindingFlags.Instance | BindingFlags.NonPublic);
            if (textField != null)
            {
                var texts = Object.FindObjectsByType<Text>(FindObjectsSortMode.None);
                UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Found {texts.Length} Text components");

                foreach (var text in texts)
                {
                    string normalizedName = text.gameObject.name.Replace(" ", "").Replace("_", "").ToLower();
                    if (normalizedName.Contains("profiledisplay") ||
                        normalizedName.Contains("profiletext") ||
                        normalizedName.Contains("displaytext"))
                    {
                        textField.SetValue(controller, text);
                        UnityEngine.Debug.Log($"[DemoSceneButtonWirer] Assigned Text: _profileDisplayText = {text.gameObject.name}");
                        break;
                    }
                }
            }
        }

        private static string GetMethodNameForButton(string buttonName)
        {
            // Normalize button name (remove spaces, underscores, etc.)
            string normalized = buttonName.Replace(" ", "").Replace("_", "").Replace("-", "").ToLower();

            // Button name to method name mapping
            var mappings = new (string pattern, string method)[]
            {
                // Auth
                ("signinanonymous", "OnSignInAnonymouslyClicked"),
                ("signout", "OnSignOutClicked"),
                ("deleteaccount", "OnDeleteAccountClicked"),
                ("showplayerid", "OnShowPlayerIdClicked"),

                // Analytics
                ("trackcustomevent", "OnTrackCustomEventClicked"),
                ("tracklevelstart", "OnTrackLevelStartClicked"),
                ("tracklevelcomplete", "OnTrackLevelCompleteClicked"),
                ("tracklevelfail", "OnTrackLevelFailClicked"),
                ("tracktutorialstart", "OnTrackTutorialStartClicked"),
                ("tracktutorialcomplete", "OnTrackTutorialCompleteClicked"),
                ("trackscreenview", "OnTrackScreenViewClicked"),
                ("flushanalytics", "OnFlushAnalyticsClicked"),
                ("flush", "OnFlushAnalyticsClicked"),

                // Ads
                ("showrewarded", "OnShowRewardedAdClicked"),
                ("rewardedad", "OnShowRewardedAdClicked"),
                ("showinterstitial", "OnShowInterstitialClicked"),
                ("interstitial", "OnShowInterstitialClicked"),
                ("showbanner", "OnShowBannerClicked"),
                ("hidebanner", "OnHideBannerClicked"),
                ("requestatt", "OnRequestATTClicked"),
                ("checkstatus", "OnCheckAdStatusClicked"),
                ("checkadstatus", "OnCheckAdStatusClicked"),
                ("gdpryes", "OnUpdateGDPRConsentYesClicked"),
                ("gdprno", "OnUpdateGDPRConsentNoClicked"),
                ("adsgdpryes", "OnUpdateGDPRConsentYesClicked"),
                ("adsgdprno", "OnUpdateGDPRConsentNoClicked"),

                // Leaderboards
                ("submitscore", "OnSubmitScoreClicked"),
                ("getmyscore", "OnGetPlayerScoreClicked"),
                ("getplayerscore", "OnGetPlayerScoreClicked"),
                ("gettop10", "OnGetTopScoresClicked"),
                ("gettopscores", "OnGetTopScoresClicked"),
                ("unlockachievement", "OnUnlockAchievementClicked"),

                // Remote Config
                ("fetchconfig", "OnFetchConfigClicked"),
                ("getbool", "OnGetBoolConfigClicked"),
                ("getint", "OnGetIntConfigClicked"),
                ("getstring", "OnGetStringConfigClicked"),
                ("showallkeys", "OnShowAllKeysClicked"),

                // Cloud Save
                ("cloudsave", "OnCloudSaveDataClicked"),
                ("savedata", "OnCloudSaveDataClicked"),
                ("cloudload", "OnCloudLoadDataClicked"),
                ("loaddata", "OnCloudLoadDataClicked"),
                ("clouddelete", "OnCloudDeleteDataClicked"),
                ("cloudgetkeys", "OnCloudGetKeysClicked"),
                ("getkeys", "OnCloudGetKeysClicked"),
                ("sync", "OnCloudSyncClicked"),

                // User Profile
                ("saveprofile", "OnSaveUserProfileClicked"),
                ("loadprofile", "OnLoadUserProfileClicked"),
                ("updateusername", "OnUpdateUsernameClicked"),
                ("setusername", "OnUpdateUsernameClicked"),
                ("addcoins", "OnAddCoinsClicked"),
                ("add100coins", "OnAddCoinsClicked"),
                ("addxp", "OnAddXPClicked"),
                ("add50xp", "OnAddXPClicked"),
                ("showprofile", "OnShowProfileClicked"),

                // Toast
                ("shorttoast", "OnShowShortToastClicked"),
                ("longtoast", "OnShowLongToastClicked"),
                ("customtoast", "OnShowToastWithMessageClicked"),
                ("showcustomtoast", "OnShowToastWithMessageClicked"),

                // Haptics (button names: "LightButton", "MediumButton", etc.)
                ("lightbutton", "OnPlayHapticLightClicked"),
                ("hapticlight", "OnPlayHapticLightClicked"),
                ("lighthaptic", "OnPlayHapticLightClicked"),
                ("mediumbutton", "OnPlayHapticMediumClicked"),
                ("hapticmedium", "OnPlayHapticMediumClicked"),
                ("mediumhaptic", "OnPlayHapticMediumClicked"),
                ("heavybutton", "OnPlayHapticHeavyClicked"),
                ("hapticheavy", "OnPlayHapticHeavyClicked"),
                ("heavyhaptic", "OnPlayHapticHeavyClicked"),
                ("successbutton", "OnPlayHapticSuccessClicked"),
                ("hapticsuccess", "OnPlayHapticSuccessClicked"),
                ("successhaptic", "OnPlayHapticSuccessClicked"),
                ("errorbutton", "OnPlayHapticErrorClicked"),
                ("hapticerror", "OnPlayHapticErrorClicked"),
                ("errorhaptic", "OnPlayHapticErrorClicked"),
                ("toggleon/off", "OnToggleHapticsClicked"),
                ("togglehaptics", "OnToggleHapticsClicked"),

                // Rate Limit
                ("checkcooldown", "OnCheckCooldownClicked"),
                ("startcooldown", "OnStartCooldownClicked"),
                ("resetcooldown", "OnResetCooldownClicked"),
                ("showremaining", "OnShowRemainingTimeClicked"),
                ("remainingtime", "OnShowRemainingTimeClicked"),

                // GDPR
                ("exportdata", "OnExportUserDataClicked"),
                ("exportuserdata", "OnExportUserDataClicked"),
                ("deletedata", "OnDeleteUserDataClicked"),
                ("deleteuserdata", "OnDeleteUserDataClicked"),
                ("consentyes", "OnSetConsentYesClicked"),
                ("consentno", "OnSetConsentNoClicked"),
                ("privacypolicy", "OnShowPrivacyPolicyClicked"),
                ("showprivacypolicy", "OnShowPrivacyPolicyClicked"),
                ("datasummary", "OnShowDataSummaryClicked"),

                // Connectivity
                ("checkconnectivity", "OnCheckConnectivityClicked"),
                ("connectivity", "OnCheckConnectivityClicked"),
                ("showtype", "OnShowConnectionTypeClicked"),
                ("connectiontype", "OnShowConnectionTypeClicked"),

                // Notifications
                ("requestpermission", "OnRequestNotificationPermissionClicked"),
                ("schedule(5s)", "OnScheduleNotification5sClicked"),
                ("schedule5s", "OnScheduleNotification5sClicked"),
                ("schedule(1min)", "OnScheduleNotification1mClicked"),
                ("schedule1m", "OnScheduleNotification1mClicked"),
                ("cancelall", "OnCancelAllNotificationsClicked"),
                ("showscheduled", "OnShowScheduledNotificationsClicked"),

                // Review (Note: "Reset" button → "ResetButton" → "resetbutton")
                ("requestreview", "OnRequestReviewClicked"),
                ("shouldprompt", "OnCheckShouldPromptClicked"),
                ("simulatelevel", "OnSimulateLevelCompleteClicked"),
                ("resetbutton", "OnResetReviewDataClicked"),
                ("resetreview", "OnResetReviewDataClicked"),

                // Update
                ("checkupdate", "OnCheckForUpdateClicked"),
                ("immediateupdate", "OnStartImmediateUpdateClicked"),
                ("flexibleupdate", "OnStartFlexibleUpdateClicked"),
                ("openstore", "OnOpenStorePageClicked"),

                // Debug
                ("toggledebug", "OnToggleDebugOverlayClicked"),
                ("debugoverlay", "OnToggleDebugOverlayClicked"),
                ("toggleoverlay", "OnToggleDebugOverlayClicked"),
                ("logtest", "OnLogTestMessageClicked"),
                ("clearlog", "OnClearLogClicked"),

                // Profile Image
                ("pickfromgallery", "OnPickFromGalleryClicked"),
                ("takephoto", "OnTakePhotoClicked"),
                ("cropimage", "OnCropImageClicked"),
                ("savetocloud", "OnSaveImageToCloudClicked"),
                ("loadfromcloud", "OnLoadImageFromCloudClicked"),
                ("clearimage", "OnClearImageClicked"),

                // Share
                ("sharetext", "OnShareTextClicked"),
                ("shareurl", "OnShareURLClicked"),
                ("sharescreenshot2", "OnShareScreenshotClicked2"),
                ("sharescreenshot", "OnShareScreenshotClicked"),

                // Consent
                ("showconsent", "OnShowConsentDialogClicked"),
                ("resetconsent", "OnResetConsentClicked"),

                // Engagement
                ("showengagement", "OnShowEngagementDataClicked"),
                ("engagementdata", "OnShowEngagementDataClicked"),

                // Screenshot Capture
                ("capturescreenshot", "OnCaptureScreenshotClicked"),
            };

            foreach (var (pattern, method) in mappings)
            {
                if (normalized.Contains(pattern))
                {
                    return method;
                }
            }

            return null;
        }
    }
}
