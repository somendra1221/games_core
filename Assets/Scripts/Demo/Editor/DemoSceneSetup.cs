using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;


namespace PFC.Demo.Editor
{
    /// <summary>
    /// Editor script to create and set up the PFC Demo Scene.
    /// </summary>
    public static class DemoSceneSetup
    {
        [MenuItem("PFC/Create Demo Scene")]
        public static void CreateDemoScene()
        {
            // Create new scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Create Canvas
            var canvasGO = CreateCanvas();

            // Create main layout
            CreateHeaderPanel(canvasGO.transform);
            var scrollView = CreateButtonScrollView(canvasGO.transform);
            var logPanel = CreateLogPanel(canvasGO.transform);

            // Create Demo Controller
            var controllerGO = new GameObject("PFCDemoController");
            var controller = controllerGO.AddComponent<PFCDemoController>();

            // Create sections in scroll view content
            var content = scrollView.transform.Find("Viewport/Content");
            if (content != null)
            {
                CreateAuthSection(content);
                CreateAnalyticsSection(content);
                CreateAdsSection(content);
                CreateLeaderboardsSection(content, controller);
                CreateRemoteConfigSection(content, controller);
                CreateCloudSaveSection(content, controller);
                CreateUserProfileSection(content, controller);
                CreateProfileImageSection(content);
                CreateNativeToastSection(content, controller);
                CreateHapticsSection(content);
                CreateRateLimitSection(content, controller);
                CreateGDPRSection(content);
                CreateConnectivitySection(content);
                CreateNotificationsSection(content);
                CreateReviewSection(content);
                CreateUpdateSection(content);
                CreateDebugSection(content);
                CreateShareSection(content);
                CreateConsentSection(content);
                CreateEngagementSection(content);
                CreateScreenshotSection(content);
            }

            // Add Log Panel component and wire its fields
            var logPanelComponent = logPanel.AddComponent<DemoLogPanel>();
            var logScrollRect = logPanel.GetComponentInChildren<ScrollRect>();
            var logTexts = logPanel.GetComponentsInChildren<Text>();
            var logButtons = logPanel.GetComponentsInChildren<Button>();
            // Find the log content text (the one inside Content, not button text)
            Text logTextComp = null;
            foreach (var t in logTexts)
            {
                if (t.transform.parent != null && t.transform.parent.name == "Content")
                {
                    logTextComp = t;
                    break;
                }
            }
            if (logTextComp != null)
                AssignField(logPanelComponent, "_logText", logTextComp);
            if (logScrollRect != null)
                AssignField(logPanelComponent, "_scrollRect", logScrollRect);
            if (logButtons.Length > 0)
                AssignField(logPanelComponent, "_clearButton", logButtons[0]);
            // _logContent = the Content GO
            var logContentTransform = logPanel.transform.Find("LogScrollView/Viewport/Content");
            if (logContentTransform != null)
                AssignField(logPanelComponent, "_logContent", logContentTransform.gameObject);

            // Mark all components dirty so serialized fields are saved
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(logPanelComponent);
            var profileHandler = Object.FindFirstObjectByType<ProfileImageHandler>();
            if (profileHandler != null)
                EditorUtility.SetDirty(profileHandler);

            // Save scene
            string scenePath = "Assets/Scenes/DemoScene.unity";
            Directory.CreateDirectory(Path.GetDirectoryName(Application.dataPath + "/../" + scenePath));
            EditorSceneManager.SaveScene(scene, scenePath);

            UnityEngine.Debug.Log("[DemoSceneSetup] Demo scene created at: " + scenePath);
        }

        private static GameObject CreateCanvas()
        {
            var canvasGO = new GameObject("Canvas");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGO.AddComponent<GraphicRaycaster>();

            // Create EventSystem
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            return canvasGO;
        }

        private static void CreateHeaderPanel(Transform parent)
        {
            var headerGO = CreateUIElement("Header", parent);
            var headerRect = headerGO.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0, 1);
            headerRect.anchorMax = new Vector2(1, 1);
            headerRect.pivot = new Vector2(0.5f, 1);
            headerRect.sizeDelta = new Vector2(0, 60);
            headerRect.anchoredPosition = Vector2.zero;

            var headerBg = headerGO.AddComponent<Image>();
            headerBg.color = new Color(0.2f, 0.2f, 0.3f, 1f);

            var titleGO = CreateUIElement("Title", headerGO.transform);
            var titleText = titleGO.AddComponent<Text>();
            titleText.text = "PFC Services Demo";
            titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleText.fontSize = 24;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = Color.white;
            var titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = Vector2.zero;
            titleRect.anchorMax = Vector2.one;
            titleRect.sizeDelta = Vector2.zero;
        }

        private static GameObject CreateButtonScrollView(Transform parent)
        {
            var scrollViewGO = CreateUIElement("ButtonScrollView", parent);
            var scrollRect = scrollViewGO.AddComponent<ScrollRect>();
            var scrollViewRect = scrollViewGO.GetComponent<RectTransform>();
            scrollViewRect.anchorMin = new Vector2(0, 0.25f);
            scrollViewRect.anchorMax = new Vector2(1, 1);
            scrollViewRect.offsetMin = new Vector2(10, 0);
            scrollViewRect.offsetMax = new Vector2(-10, -70);

            var viewportGO = CreateUIElement("Viewport", scrollViewGO.transform);
            var viewport = viewportGO.AddComponent<RectMask2D>();
            var viewportRect = viewportGO.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.sizeDelta = Vector2.zero;
            viewportGO.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.15f, 1f);

            var contentGO = CreateUIElement("Content", viewportGO.transform);
            var contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0.5f, 1);
            contentRect.sizeDelta = new Vector2(0, 3000); // Will be adjusted by ContentSizeFitter

            var verticalLayout = contentGO.AddComponent<VerticalLayoutGroup>();
            verticalLayout.padding = new RectOffset(10, 10, 10, 10);
            verticalLayout.spacing = 10;
            verticalLayout.childControlWidth = true;
            verticalLayout.childControlHeight = false;
            verticalLayout.childForceExpandWidth = true;
            verticalLayout.childForceExpandHeight = false;

            var contentSizeFitter = contentGO.AddComponent<ContentSizeFitter>();
            contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = contentRect;
            scrollRect.viewport = viewportRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;

            return scrollViewGO;
        }

        private static GameObject CreateLogPanel(Transform parent)
        {
            var logPanelGO = CreateUIElement("LogPanel", parent);
            var logRect = logPanelGO.GetComponent<RectTransform>();
            logRect.anchorMin = new Vector2(0, 0);
            logRect.anchorMax = new Vector2(1, 0.25f);
            logRect.offsetMin = new Vector2(10, 10);
            logRect.offsetMax = new Vector2(-10, -5);

            var logBg = logPanelGO.AddComponent<Image>();
            logBg.color = new Color(0.05f, 0.05f, 0.1f, 0.95f);

            // Create scroll view for log
            var logScrollGO = CreateUIElement("LogScrollView", logPanelGO.transform);
            var logScrollRect = logScrollGO.AddComponent<ScrollRect>();
            var logScrollRectT = logScrollGO.GetComponent<RectTransform>();
            logScrollRectT.anchorMin = Vector2.zero;
            logScrollRectT.anchorMax = Vector2.one;
            logScrollRectT.offsetMin = new Vector2(5, 30);
            logScrollRectT.offsetMax = new Vector2(-5, -5);

            var logViewportGO = CreateUIElement("Viewport", logScrollGO.transform);
            logViewportGO.AddComponent<RectMask2D>();
            var logViewportRect = logViewportGO.GetComponent<RectTransform>();
            logViewportRect.anchorMin = Vector2.zero;
            logViewportRect.anchorMax = Vector2.one;
            logViewportRect.sizeDelta = Vector2.zero;

            var logContentGO = CreateUIElement("Content", logViewportGO.transform);
            var logContentRect = logContentGO.GetComponent<RectTransform>();
            logContentRect.anchorMin = new Vector2(0, 1);
            logContentRect.anchorMax = new Vector2(1, 1);
            logContentRect.pivot = new Vector2(0, 1);
            logContentRect.sizeDelta = new Vector2(0, 500);

            var logText = logContentGO.AddComponent<Text>();
            logText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            logText.fontSize = 12;
            logText.color = Color.white;
            logText.supportRichText = true;

            var logContentSizeFitter = logContentGO.AddComponent<ContentSizeFitter>();
            logContentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            logScrollRect.content = logContentRect;
            logScrollRect.viewport = logViewportRect;
            logScrollRect.horizontal = false;
            logScrollRect.vertical = true;

            // Create clear button
            var clearBtnGO = CreateButton("Clear", logPanelGO.transform);
            var clearBtnRect = clearBtnGO.GetComponent<RectTransform>();
            clearBtnRect.anchorMin = new Vector2(1, 0);
            clearBtnRect.anchorMax = new Vector2(1, 0);
            clearBtnRect.pivot = new Vector2(1, 0);
            clearBtnRect.sizeDelta = new Vector2(60, 25);
            clearBtnRect.anchoredPosition = new Vector2(-5, 5);

            return logPanelGO;
        }

        private static void CreateAuthSection(Transform content)
        {
            var section = CreateSection("Authentication", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Sign In Anonymous", buttons, "OnSignInAnonymouslyClicked");
            CreateButton("Sign Out", buttons, "OnSignOutClicked");
            CreateButton("Delete Account", buttons, "OnDeleteAccountClicked");
            CreateButton("Show Player ID", buttons, "OnShowPlayerIdClicked");
        }

        private static void CreateAnalyticsSection(Transform content)
        {
            var section = CreateSection("Analytics", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Track Custom Event", buttons, "OnTrackCustomEventClicked");
            CreateButton("Track Level Start", buttons, "OnTrackLevelStartClicked");
            CreateButton("Track Level Complete", buttons, "OnTrackLevelCompleteClicked");
            CreateButton("Track Level Fail", buttons, "OnTrackLevelFailClicked");
            CreateButton("Track Tutorial Start", buttons, "OnTrackTutorialStartClicked");
            CreateButton("Track Tutorial Complete", buttons, "OnTrackTutorialCompleteClicked");
            CreateButton("Track Screen View", buttons, "OnTrackScreenViewClicked");
            CreateButton("Flush Analytics", buttons, "OnFlushAnalyticsClicked");
        }

        private static void CreateAdsSection(Transform content)
        {
            var section = CreateSection("Ads (Appodeal)", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Show Rewarded", buttons, "OnShowRewardedAdClicked");
            CreateButton("Show Interstitial", buttons, "OnShowInterstitialClicked");
            CreateButton("Show Banner", buttons, "OnShowBannerClicked");
            CreateButton("Hide Banner", buttons, "OnHideBannerClicked");
            CreateButton("Request ATT", buttons, "OnRequestATTClicked");
            CreateButton("GDPR: Yes", buttons, "OnUpdateGDPRConsentYesClicked");
            CreateButton("GDPR: No", buttons, "OnUpdateGDPRConsentNoClicked");
            CreateButton("Check Status", buttons, "OnCheckAdStatusClicked");
        }

        private static void CreateLeaderboardsSection(Transform content, PFCDemoController controller)
        {
            var section = CreateSection("Leaderboards", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Submit Score", buttons, "OnSubmitScoreClicked");
            CreateButton("Get My Score", buttons, "OnGetPlayerScoreClicked");
            CreateButton("Get Top 10", buttons, "OnGetTopScoresClicked");
            CreateButton("Unlock Achievement", buttons, "OnUnlockAchievementClicked");

            // Input fields
            var leaderboardIdInput = CreateInputField("Leaderboard ID", section.transform);
            var scoreInput = CreateInputField("Score", section.transform);
            AssignField(controller, "_leaderboardIdInput", leaderboardIdInput.GetComponent<InputField>());
            AssignField(controller, "_scoreInput", scoreInput.GetComponent<InputField>());
        }

        private static void CreateRemoteConfigSection(Transform content, PFCDemoController controller)
        {
            var section = CreateSection("Remote Config", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Fetch Config", buttons, "OnFetchConfigClicked");
            CreateButton("Get Bool", buttons, "OnGetBoolConfigClicked");
            CreateButton("Get Int", buttons, "OnGetIntConfigClicked");
            CreateButton("Get String", buttons, "OnGetStringConfigClicked");
            CreateButton("Show All Keys", buttons, "OnShowAllKeysClicked");

            // Input field
            var configKeyInput = CreateInputField("Config Key", section.transform);
            AssignField(controller, "_configKeyInput", configKeyInput.GetComponent<InputField>());
        }

        private static void CreateCloudSaveSection(Transform content, PFCDemoController controller)
        {
            var section = CreateSection("Cloud Save", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Save Data", buttons, "OnCloudSaveDataClicked");
            CreateButton("Load Data", buttons, "OnCloudLoadDataClicked");
            CreateButton("Cloud Delete", buttons, "OnCloudDeleteDataClicked");
            CreateButton("Get Keys", buttons, "OnCloudGetKeysClicked");
            CreateButton("Sync", buttons, "OnCloudSyncClicked");

            // Input fields
            var keyInput = CreateInputField("Cloud Save Key", section.transform);
            var valueInput = CreateInputField("Cloud Save Value", section.transform);
            AssignField(controller, "_cloudSaveKeyInput", keyInput.GetComponent<InputField>());
            AssignField(controller, "_cloudSaveValueInput", valueInput.GetComponent<InputField>());
        }

        private static void CreateUserProfileSection(Transform content, PFCDemoController controller)
        {
            var section = CreateSection("User Profile", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Save Profile", buttons, "OnSaveUserProfileClicked");
            CreateButton("Load Profile", buttons, "OnLoadUserProfileClicked");
            CreateButton("Update Username", buttons, "OnUpdateUsernameClicked");
            CreateButton("Add 100 Coins", buttons, "OnAddCoinsClicked");
            CreateButton("Add 50 XP", buttons, "OnAddXPClicked");
            CreateButton("Show Profile", buttons, "OnShowProfileClicked");

            // Input field and display
            var inputGO = CreateInputField("Username", section.transform);
            var displayGO = CreateText("ProfileDisplay", section.transform);
            displayGO.GetComponent<Text>().text = "Profile not loaded";
            AssignField(controller, "_usernameInput", inputGO.GetComponent<InputField>());
            AssignField(controller, "_profileDisplayText", displayGO.GetComponent<Text>());
        }

        private static void CreateProfileImageSection(Transform content)
        {
            var section = CreateSection("Profile Image", content);
            var buttons = section.transform.Find("Buttons");

            // Add ProfileImageHandler component
            var handler = section.AddComponent<ProfileImageHandler>();

            var pickBtn = CreateButton("Pick from Gallery", buttons, "OnPickFromGalleryClicked");
            var takeBtn = CreateButton("Take Photo", buttons, "OnTakePhotoClicked");
            var cropBtn = CreateButton("Crop Image", buttons, "OnCropImageClicked");
            var saveBtn = CreateButton("Save to Cloud", buttons, "OnSaveImageToCloudClicked");
            var loadBtn = CreateButton("Load from Cloud", buttons, "OnLoadImageFromCloudClicked");
            var clearBtn = CreateButton("Clear Image", buttons, "OnClearImageClicked");

            // Add image preview
            var imagePreviewGO = CreateUIElement("ImagePreview", section.transform);
            var imagePreviewRect = imagePreviewGO.GetComponent<RectTransform>();
            imagePreviewRect.sizeDelta = new Vector2(100, 100);
            var rawImage = imagePreviewGO.AddComponent<RawImage>();
            rawImage.color = Color.gray;

            // Add status text
            var statusGO = CreateText("Status", section.transform);
            statusGO.GetComponent<Text>().text = "No image selected";

            // Assign serialized fields on ProfileImageHandler
            AssignField(handler, "_profileImagePreview", rawImage);
            AssignField(handler, "_statusText", statusGO.GetComponent<Text>());
            AssignField(handler, "_pickFromGalleryButton", pickBtn.GetComponent<Button>());
            AssignField(handler, "_takePhotoButton", takeBtn.GetComponent<Button>());
            AssignField(handler, "_cropImageButton", cropBtn.GetComponent<Button>());
            AssignField(handler, "_saveToCloudButton", saveBtn.GetComponent<Button>());
            AssignField(handler, "_loadFromCloudButton", loadBtn.GetComponent<Button>());
            AssignField(handler, "_clearImageButton", clearBtn.GetComponent<Button>());
        }

        private static void CreateNativeToastSection(Transform content, PFCDemoController controller)
        {
            var section = CreateSection("Native Toast (Android)", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Short Toast", buttons, "OnShowShortToastClicked");
            CreateButton("Long Toast", buttons, "OnShowLongToastClicked");
            CreateButton("Custom Toast", buttons, "OnShowToastWithMessageClicked");

            // Input field
            var inputGO = CreateInputField("Toast Message", section.transform);
            AssignField(controller, "_toastMessageInput", inputGO.GetComponent<InputField>());
        }

        private static void CreateHapticsSection(Transform content)
        {
            var section = CreateSection("Haptics", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Light", buttons, "OnPlayHapticLightClicked");
            CreateButton("Medium", buttons, "OnPlayHapticMediumClicked");
            CreateButton("Heavy", buttons, "OnPlayHapticHeavyClicked");
            CreateButton("Success", buttons, "OnPlayHapticSuccessClicked");
            CreateButton("Error", buttons, "OnPlayHapticErrorClicked");
            CreateButton("Toggle On/Off", buttons, "OnToggleHapticsClicked");
        }

        private static void CreateRateLimitSection(Transform content, PFCDemoController controller)
        {
            var section = CreateSection("Rate Limit", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Check Cooldown", buttons, "OnCheckCooldownClicked");
            CreateButton("Start 30s Cooldown", buttons, "OnStartCooldownClicked");
            CreateButton("Reset Cooldown", buttons, "OnResetCooldownClicked");
            CreateButton("Show Remaining", buttons, "OnShowRemainingTimeClicked");

            // Input fields
            var keyInput = CreateInputField("Rate Limit Key", section.transform);
            var cooldownInput = CreateInputField("Cooldown Seconds", section.transform);
            AssignField(controller, "_rateLimitKeyInput", keyInput.GetComponent<InputField>());
            AssignField(controller, "_cooldownSecondsInput", cooldownInput.GetComponent<InputField>());
        }

        private static void CreateGDPRSection(Transform content)
        {
            var section = CreateSection("GDPR", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Export Data", buttons, "OnExportUserDataClicked");
            CreateButton("Delete Data", buttons, "OnDeleteUserDataClicked");
            CreateButton("Consent: Yes", buttons, "OnSetConsentYesClicked");
            CreateButton("Consent: No", buttons, "OnSetConsentNoClicked");
            CreateButton("Privacy Policy", buttons, "OnShowPrivacyPolicyClicked");
            CreateButton("Data Summary", buttons, "OnShowDataSummaryClicked");
        }

        private static void CreateConnectivitySection(Transform content)
        {
            var section = CreateSection("Connectivity", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Check Status", buttons, "OnCheckConnectivityClicked");
            CreateButton("Show Type", buttons, "OnShowConnectionTypeClicked");
        }

        private static void CreateNotificationsSection(Transform content)
        {
            var section = CreateSection("Notifications", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Request Permission", buttons, "OnRequestNotificationPermissionClicked");
            CreateButton("Schedule (5s)", buttons, "OnScheduleNotification5sClicked");
            CreateButton("Schedule (1min)", buttons, "OnScheduleNotification1mClicked");
            CreateButton("Cancel All", buttons, "OnCancelAllNotificationsClicked");
            CreateButton("Show Scheduled", buttons, "OnShowScheduledNotificationsClicked");
        }

        private static void CreateReviewSection(Transform content)
        {
            var section = CreateSection("Review", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Request Review", buttons, "OnRequestReviewClicked");
            CreateButton("Should Prompt?", buttons, "OnCheckShouldPromptClicked");
            CreateButton("Simulate Level", buttons, "OnSimulateLevelCompleteClicked");
            CreateButton("Reset", buttons, "OnResetReviewDataClicked");
        }

        private static void CreateUpdateSection(Transform content)
        {
            var section = CreateSection("Update", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Check Update", buttons, "OnCheckForUpdateClicked");
            CreateButton("Immediate Update", buttons, "OnStartImmediateUpdateClicked");
            CreateButton("Flexible Update", buttons, "OnStartFlexibleUpdateClicked");
            CreateButton("Open Store", buttons, "OnOpenStorePageClicked");
        }

        private static void CreateDebugSection(Transform content)
        {
            var section = CreateSection("Debug", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Toggle Overlay", buttons, "OnToggleDebugOverlayClicked");
            CreateButton("Log Test", buttons, "OnLogTestMessageClicked");
            CreateButton("Clear Log", buttons, "OnClearLogClicked");
        }

        private static void CreateShareSection(Transform content)
        {
            var section = CreateSection("Share", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Share Text", buttons, "OnShareTextClicked");
            CreateButton("Share URL", buttons, "OnShareURLClicked");
            CreateButton("Share Screenshot", buttons, "OnShareScreenshotClicked");
        }

        private static void CreateConsentSection(Transform content)
        {
            var section = CreateSection("Consent", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Show Consent Dialog", buttons, "OnShowConsentDialogClicked");
            CreateButton("Reset Consent", buttons, "OnResetConsentClicked");
        }

        private static void CreateEngagementSection(Transform content)
        {
            var section = CreateSection("Engagement", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Show Engagement Data", buttons, "OnShowEngagementDataClicked");
        }

        private static void CreateScreenshotSection(Transform content)
        {
            var section = CreateSection("Screenshot", content);
            var buttons = section.transform.Find("Buttons");
            CreateButton("Capture Screenshot", buttons, "OnCaptureScreenshotClicked");
            CreateButton("Share Screenshot2", buttons, "OnShareScreenshotClicked2");
        }

        #region Helpers

        /// <summary>
        /// Assign a value to a serialized private field on a MonoBehaviour using SerializedObject.
        /// </summary>
        private static void AssignField(MonoBehaviour target, string fieldName, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                UnityEngine.Debug.LogWarning($"[DemoSceneSetup] Field not found: {fieldName}");
            }
        }

        private static GameObject CreateUIElement(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        private static GameObject CreateSection(string title, Transform parent)
        {
            var sectionGO = CreateUIElement(title + "Section", parent);
            var sectionRect = sectionGO.GetComponent<RectTransform>();
            sectionRect.sizeDelta = new Vector2(0, 150);

            var verticalLayout = sectionGO.AddComponent<VerticalLayoutGroup>();
            verticalLayout.padding = new RectOffset(5, 5, 5, 5);
            verticalLayout.spacing = 5;
            verticalLayout.childControlWidth = true;
            verticalLayout.childControlHeight = false;
            verticalLayout.childForceExpandWidth = true;
            verticalLayout.childForceExpandHeight = false;

            var contentSizeFitter = sectionGO.AddComponent<ContentSizeFitter>();
            contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Background
            var bg = sectionGO.AddComponent<Image>();
            bg.color = new Color(0.15f, 0.15f, 0.2f, 1f);

            // Header
            var headerGO = CreateUIElement("Header", sectionGO.transform);
            var headerRect = headerGO.GetComponent<RectTransform>();
            headerRect.sizeDelta = new Vector2(0, 30);
            var headerBg = headerGO.AddComponent<Image>();
            headerBg.color = new Color(0.25f, 0.25f, 0.35f, 1f);

            var titleGO = CreateUIElement("Title", headerGO.transform);
            var titleText = titleGO.AddComponent<Text>();
            titleText.text = title;
            titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleText.fontSize = 16;
            titleText.fontStyle = FontStyle.Bold;
            titleText.color = Color.white;
            titleText.alignment = TextAnchor.MiddleLeft;
            var titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = Vector2.zero;
            titleRect.anchorMax = Vector2.one;
            titleRect.offsetMin = new Vector2(10, 0);
            titleRect.offsetMax = Vector2.zero;

            // Buttons container
            var buttonsGO = CreateUIElement("Buttons", sectionGO.transform);
            var buttonsRect = buttonsGO.GetComponent<RectTransform>();
            buttonsRect.sizeDelta = new Vector2(0, 40);
            var gridLayout = buttonsGO.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(120, 35);
            gridLayout.spacing = new Vector2(5, 5);
            gridLayout.padding = new RectOffset(5, 5, 5, 5);
            gridLayout.childAlignment = TextAnchor.UpperLeft;

            var buttonsFitter = buttonsGO.AddComponent<ContentSizeFitter>();
            buttonsFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            return sectionGO;
        }

        private static GameObject CreateButton(string text, Transform parent, string methodName = null)
        {
            var buttonGO = CreateUIElement(text.Replace(" ", "") + "Button", parent);

            var bg = buttonGO.AddComponent<Image>();
            bg.color = new Color(0.3f, 0.5f, 0.7f, 1f);

            var button = buttonGO.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(0.4f, 0.6f, 0.8f, 1f);
            colors.pressedColor = new Color(0.2f, 0.4f, 0.6f, 1f);
            button.colors = colors;

            var textGO = CreateUIElement("Text", buttonGO.transform);
            var textComp = textGO.AddComponent<Text>();
            textComp.text = text;
            textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            textComp.fontSize = 12;
            textComp.color = Color.white;
            textComp.alignment = TextAnchor.MiddleCenter;
            var textRect = textGO.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;

            return buttonGO;
        }

        private static GameObject CreateInputField(string placeholder, Transform parent)
        {
            var inputGO = CreateUIElement(placeholder.Replace(" ", "") + "Input", parent);
            var inputRect = inputGO.GetComponent<RectTransform>();
            inputRect.sizeDelta = new Vector2(0, 35);

            var bg = inputGO.AddComponent<Image>();
            bg.color = new Color(0.2f, 0.2f, 0.25f, 1f);

            var inputField = inputGO.AddComponent<InputField>();

            var textGO = CreateUIElement("Text", inputGO.transform);
            var text = textGO.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 14;
            text.color = Color.white;
            text.supportRichText = false;
            var textRect = textGO.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(10, 0);
            textRect.offsetMax = new Vector2(-10, 0);

            var placeholderGO = CreateUIElement("Placeholder", inputGO.transform);
            var placeholderText = placeholderGO.AddComponent<Text>();
            placeholderText.text = placeholder + "...";
            placeholderText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            placeholderText.fontSize = 14;
            placeholderText.fontStyle = FontStyle.Italic;
            placeholderText.color = new Color(0.5f, 0.5f, 0.5f, 1f);
            var placeholderRect = placeholderGO.GetComponent<RectTransform>();
            placeholderRect.anchorMin = Vector2.zero;
            placeholderRect.anchorMax = Vector2.one;
            placeholderRect.offsetMin = new Vector2(10, 0);
            placeholderRect.offsetMax = new Vector2(-10, 0);

            inputField.textComponent = text;
            inputField.placeholder = placeholderText;

            return inputGO;
        }

        private static GameObject CreateText(string name, Transform parent)
        {
            var textGO = CreateUIElement(name, parent);
            var textRect = textGO.GetComponent<RectTransform>();
            textRect.sizeDelta = new Vector2(0, 60);

            var text = textGO.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 12;
            text.color = Color.white;
            text.alignment = TextAnchor.UpperLeft;

            return textGO;
        }

        #endregion
    }
}
