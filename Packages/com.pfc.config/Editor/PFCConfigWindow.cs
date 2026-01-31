#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

namespace PFC.Config.Editor
{
    /// <summary>
    /// Editor window for managing PFC game configuration.
    /// </summary>
    public class PFCConfigWindow : EditorWindow
    {
        private PFCGameConfig _config;
        private Vector2 _scrollPosition;
        private UnityEditor.Editor _configEditor;

        [MenuItem("PFC/Game Configuration")]
        public static void ShowWindow()
        {
            var window = GetWindow<PFCConfigWindow>("PFC Config");
            window.minSize = new Vector2(400, 500);
        }

        private void OnEnable()
        {
            LoadOrCreateConfig();
        }

        private void OnDisable()
        {
            if (_configEditor != null)
            {
                DestroyImmediate(_configEditor);
            }
        }

        private void LoadOrCreateConfig()
        {
            _config = Resources.Load<PFCGameConfig>("PFCGameConfig");

            if (_configEditor != null)
            {
                DestroyImmediate(_configEditor);
            }

            if (_config != null)
            {
                _configEditor = UnityEditor.Editor.CreateEditor(_config);
            }
        }

        private void OnGUI()
        {
            DrawHeader();

            if (_config == null)
            {
                DrawNoConfigView();
                return;
            }

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            DrawScriptingDefinesStatus();
            EditorGUILayout.Space(10);
            DrawConfigInspector();

            EditorGUILayout.EndScrollView();

            DrawFooter();
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("PFC Game Configuration", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);
        }

        private void DrawNoConfigView()
        {
            EditorGUILayout.HelpBox(
                "No PFCGameConfig found in Resources folder.\n" +
                "Click the button below to create one.",
                MessageType.Warning);

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Create Game Configuration", GUILayout.Height(30)))
            {
                CreateConfig();
            }
        }

        private void CreateConfig()
        {
            // Ensure Resources folder exists
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }

            // Create config
            _config = ScriptableObject.CreateInstance<PFCGameConfig>();
            AssetDatabase.CreateAsset(_config, "Assets/Resources/PFCGameConfig.asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            _configEditor = UnityEditor.Editor.CreateEditor(_config);

            EditorUtility.FocusProjectWindow();
            Selection.activeObject = _config;

            UnityEngine.Debug.Log("[PFC] Created PFCGameConfig at Assets/Resources/PFCGameConfig.asset");
        }

        private void DrawScriptingDefinesStatus()
        {
            EditorGUILayout.LabelField("Scripting Defines Status", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Toggles apply to ALL platforms (Standalone, Android, iOS, WebGL)", MessageType.Info);

            // PFC Feature Defines
            EditorGUILayout.LabelField("PFC Features", EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginVertical("box");

            DrawDefineToggle("PFC_UGS", "Unity Gaming Services (Auth, Analytics, Leaderboards, Remote Config)");
            DrawDefineToggle("PFC_CLOUDSAVE", "Cloud Save");
            DrawDefineToggle("PFC_APPODEAL", "Appodeal Ads");
            DrawDefineToggle("PFC_IAP", "In-App Purchases");
            DrawDefineToggle("PFC_REVIEW", "App Review");
            DrawDefineToggle("PFC_NOTIFS", "Notifications");
            DrawDefineToggle("PFC_UPDATE", "In-App Updates");
            DrawDefineToggle("PFC_DEBUG", "Debug Tools");

            EditorGUILayout.EndVertical();

            // Plugin Defines
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Plugin Defines", EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginVertical("box");

            DrawDefineToggle("NATIVE_GALLERY", "Native Gallery (Image Picker)");
            DrawDefineToggle("NATIVE_CAMERA", "Native Camera (Photo Capture)");
            DrawDefineToggle("IMAGE_CROPPER", "Image Cropper");

            EditorGUILayout.EndVertical();

            // SDK Defines (read-only status)
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("SDK Defines (auto-managed)", EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginVertical("box");

            DrawDefineStatus("UNITY_SERVICES_CORE", "Unity Services Core");
            DrawDefineStatus("UGS_CLOUDSAVE", "UGS Cloud Save SDK");
            DrawDefineStatus("UNITY_NOTIFICATIONS", "Unity Notifications");
            DrawDefineStatus("UNITY_PURCHASING", "Unity Purchasing (IAP)");

            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(5);
            if (GUILayout.Button("Enable All PFC Defines"))
            {
                EnableAllDefines();
            }

            // AdMob Sync Section
            EditorGUILayout.Space(10);
            DrawAdMobSyncStatus();
        }

        private void DrawDefineStatus(string define, string label)
        {
            EditorGUILayout.BeginHorizontal();

            bool isDefined = IsSymbolDefined(define);

            // Draw a non-interactive indicator
            var oldColor = GUI.color;
            GUI.color = isDefined ? new Color(0.4f, 0.8f, 0.4f) : new Color(0.6f, 0.6f, 0.6f);
            EditorGUILayout.LabelField(isDefined ? "  ●" : "  ○", GUILayout.Width(20));
            GUI.color = oldColor;

            EditorGUILayout.LabelField(label, GUILayout.Width(200));

            GUI.color = isDefined ? new Color(0.4f, 0.8f, 0.4f) : Color.gray;
            EditorGUILayout.LabelField(isDefined ? "DETECTED" : "NOT FOUND", EditorStyles.miniLabel);
            GUI.color = oldColor;

            EditorGUILayout.EndHorizontal();
        }

        private void DrawAdMobSyncStatus()
        {
            EditorGUILayout.LabelField("AdMob App ID Sync", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("box");

            if (_config == null)
            {
                EditorGUILayout.HelpBox("Create a config first to set AdMob App IDs.", MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }

            // Show current values
            bool hasAndroid = !string.IsNullOrEmpty(_config.AdMobAndroidAppId);
            bool hasIOS = !string.IsNullOrEmpty(_config.AdMobIOSAppId);

            EditorGUILayout.BeginHorizontal();
            var oldColor = GUI.color;
            GUI.color = hasAndroid ? new Color(0.4f, 0.8f, 0.4f) : new Color(0.8f, 0.4f, 0.4f);
            EditorGUILayout.LabelField(hasAndroid ? "✓ Android AdMob ID Set" : "✗ Android AdMob ID Missing", EditorStyles.miniLabel);
            GUI.color = oldColor;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUI.color = hasIOS ? new Color(0.4f, 0.8f, 0.4f) : new Color(0.8f, 0.4f, 0.4f);
            EditorGUILayout.LabelField(hasIOS ? "✓ iOS AdMob ID Set" : "✗ iOS AdMob ID Missing", EditorStyles.miniLabel);
            GUI.color = oldColor;
            EditorGUILayout.EndHorizontal();

            if (!hasAndroid || !hasIOS)
            {
                EditorGUILayout.HelpBox(
                    "Set AdMob App IDs in the Configuration section below.\n" +
                    "Format: ca-app-pub-XXXXXXXXXXXXXXXX~XXXXXXXXXX\n" +
                    "Get your IDs from AdMob Dashboard → Apps → App settings",
                    MessageType.Warning);
            }

            // Show sync targets
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Syncs to:", EditorStyles.miniBoldLabel);

            bool hasAppodeal = File.Exists("Assets/Appodeal/Editor/InternalResources/AppodealSettings.asset");
            bool hasGoogleAds = File.Exists("Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset");

            GUI.color = hasAppodeal ? new Color(0.4f, 0.8f, 0.4f) : Color.gray;
            EditorGUILayout.LabelField(hasAppodeal ? "  ✓ Appodeal Settings" : "  ✗ Appodeal Settings (not installed)", EditorStyles.miniLabel);

            GUI.color = hasGoogleAds ? new Color(0.4f, 0.8f, 0.4f) : Color.gray;
            EditorGUILayout.LabelField(hasGoogleAds ? "  ✓ Google Mobile Ads Settings" : "  ✗ Google Mobile Ads (not installed)", EditorStyles.miniLabel);
            GUI.color = oldColor;

            EditorGUILayout.Space(5);
            if (GUILayout.Button("Sync AdMob IDs Now"))
            {
                SyncAdMobIdsToAppodeal();
                EditorUtility.DisplayDialog("PFC Config", "AdMob App IDs synced to all ad SDKs!", "OK");
            }

            EditorGUILayout.EndVertical();

            // Android Permissions Section
            EditorGUILayout.Space(10);
            DrawAndroidPermissionsStatus();
        }

        private void DrawAndroidPermissionsStatus()
        {
            EditorGUILayout.LabelField("Android Permissions (Auto-added on Build)", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("box");

            if (_config == null)
            {
                EditorGUILayout.HelpBox("Create a config first to configure Android permissions.", MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }

            // Always added
            EditorGUILayout.LabelField("Always Added:", EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField("  ✓ INTERNET", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("  ✓ ACCESS_NETWORK_STATE", EditorStyles.miniLabel);

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Configurable (set in Configuration below):", EditorStyles.miniBoldLabel);

            DrawPermissionStatus("AD_ID", _config.AndroidPermissionAdId, "Required for personalized ads");
            DrawPermissionStatus("VIBRATE", _config.AndroidPermissionVibrate, "Haptic feedback");
            DrawPermissionStatus("ACCESS_FINE_LOCATION", _config.AndroidPermissionFineLocation, "Location-based ads");
            DrawPermissionStatus("ACCESS_COARSE_LOCATION", _config.AndroidPermissionCoarseLocation, "Approximate location");

            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox("Permissions are automatically added to AndroidManifest.xml during build.", MessageType.Info);

            EditorGUILayout.EndVertical();
        }

        private void DrawPermissionStatus(string permission, bool enabled, string description)
        {
            EditorGUILayout.BeginHorizontal();
            var oldColor = GUI.color;
            GUI.color = enabled ? new Color(0.4f, 0.8f, 0.4f) : Color.gray;
            EditorGUILayout.LabelField(enabled ? $"  ✓ {permission}" : $"  ✗ {permission}", EditorStyles.miniLabel, GUILayout.Width(200));
            GUI.color = Color.gray;
            EditorGUILayout.LabelField($"({description})", EditorStyles.miniLabel);
            GUI.color = oldColor;
            EditorGUILayout.EndHorizontal();
        }

        private void EnableAllDefines()
        {
            string[] allDefines = { "PFC_UGS", "PFC_CLOUDSAVE", "PFC_APPODEAL", "PFC_IAP", "PFC_REVIEW", "PFC_NOTIFS", "PFC_UPDATE", "PFC_DEBUG" };
            foreach (var define in allDefines)
            {
                SetSymbolDefined(define, true);
            }
            UnityEngine.Debug.Log("[PFC] All PFC defines enabled on all platforms");
        }

        private void DrawDefineToggle(string define, string label)
        {
            EditorGUILayout.BeginHorizontal();

            bool isDefined = IsSymbolDefined(define);
            bool newValue = EditorGUILayout.Toggle(isDefined, GUILayout.Width(20));

            if (newValue != isDefined)
            {
                SetSymbolDefined(define, newValue);
            }

            EditorGUILayout.LabelField(label, GUILayout.Width(150));

            var oldColor = GUI.color;
            GUI.color = isDefined ? new Color(0.4f, 0.8f, 0.4f) : Color.gray;
            EditorGUILayout.LabelField(isDefined ? "ENABLED" : "DISABLED", EditorStyles.miniLabel);
            GUI.color = oldColor;

            EditorGUILayout.EndHorizontal();
        }

        private void DrawConfigInspector()
        {
            EditorGUILayout.LabelField("Configuration", EditorStyles.boldLabel);

            if (_configEditor != null)
            {
                EditorGUI.BeginChangeCheck();
                _configEditor.OnInspectorGUI();

                if (EditorGUI.EndChangeCheck() || GUI.changed)
                {
                    EditorUtility.SetDirty(_config);
                    SyncAdMobIdsToAppodeal();
                }
            }
        }

        private void SyncAdMobIdsToAppodeal()
        {
            if (_config == null) return;

            bool anyChanged = false;

            // Sync to Appodeal Settings
            anyChanged |= SyncToAppodealSettings();

            // Sync to Google Mobile Ads Settings
            anyChanged |= SyncToGoogleMobileAdsSettings();

            if (anyChanged)
            {
                AssetDatabase.SaveAssets();
            }
        }

        private bool SyncToAppodealSettings()
        {
            const string appodealSettingsPath = "Assets/Appodeal/Editor/InternalResources/AppodealSettings.asset";
            if (!File.Exists(appodealSettingsPath)) return false;

            var appodealSettings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(appodealSettingsPath);
            if (appodealSettings == null) return false;

            var type = appodealSettings.GetType();
            bool changed = false;

            // Sync Android AdMob App ID
            if (!string.IsNullOrEmpty(_config.AdMobAndroidAppId))
            {
                var androidProp = type.GetProperty("AdMobAndroidAppId");
                if (androidProp != null)
                {
                    var currentValue = androidProp.GetValue(appodealSettings) as string;
                    if (currentValue != _config.AdMobAndroidAppId)
                    {
                        androidProp.SetValue(appodealSettings, _config.AdMobAndroidAppId);
                        changed = true;
                    }
                }
            }

            // Sync iOS AdMob App ID
            if (!string.IsNullOrEmpty(_config.AdMobIOSAppId))
            {
                var iosProp = type.GetProperty("AdMobIosAppId");
                if (iosProp != null)
                {
                    var currentValue = iosProp.GetValue(appodealSettings) as string;
                    if (currentValue != _config.AdMobIOSAppId)
                    {
                        iosProp.SetValue(appodealSettings, _config.AdMobIOSAppId);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                EditorUtility.SetDirty(appodealSettings);
                UnityEngine.Debug.Log("[PFC] Synced AdMob App IDs to Appodeal Settings");
            }

            return changed;
        }

        private bool SyncToGoogleMobileAdsSettings()
        {
            const string googleAdsSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
            if (!File.Exists(googleAdsSettingsPath)) return false;

            var googleSettings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(googleAdsSettingsPath);
            if (googleSettings == null) return false;

            var type = googleSettings.GetType();
            bool changed = false;

            // Sync Android AdMob App ID
            if (!string.IsNullOrEmpty(_config.AdMobAndroidAppId))
            {
                var androidProp = type.GetProperty("GoogleMobileAdsAndroidAppId");
                if (androidProp != null)
                {
                    var currentValue = androidProp.GetValue(googleSettings) as string;
                    if (currentValue != _config.AdMobAndroidAppId)
                    {
                        androidProp.SetValue(googleSettings, _config.AdMobAndroidAppId);
                        changed = true;
                    }
                }
            }

            // Sync iOS AdMob App ID
            if (!string.IsNullOrEmpty(_config.AdMobIOSAppId))
            {
                var iosProp = type.GetProperty("GoogleMobileAdsIOSAppId");
                if (iosProp != null)
                {
                    var currentValue = iosProp.GetValue(googleSettings) as string;
                    if (currentValue != _config.AdMobIOSAppId)
                    {
                        iosProp.SetValue(googleSettings, _config.AdMobIOSAppId);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                EditorUtility.SetDirty(googleSettings);
                UnityEngine.Debug.Log("[PFC] Synced AdMob App IDs to Google Mobile Ads Settings");
            }

            return changed;
        }

        private void DrawFooter()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Select Config Asset"))
            {
                Selection.activeObject = _config;
                EditorGUIUtility.PingObject(_config);
            }

            if (GUILayout.Button("Refresh"))
            {
                LoadOrCreateConfig();
            }

            EditorGUILayout.EndHorizontal();
        }

        // All platforms we want to sync defines across
        private static readonly BuildTargetGroup[] AllPlatforms = new[]
        {
            BuildTargetGroup.Standalone,
            BuildTargetGroup.Android,
            BuildTargetGroup.iOS,
            BuildTargetGroup.WebGL
        };

        private bool IsSymbolDefined(string symbol)
        {
            // Check current platform for display purposes
            var target = EditorUserBuildSettings.selectedBuildTargetGroup;
            var defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(target);
            return defines.Contains(symbol);
        }

        private void SetSymbolDefined(string symbol, bool defined)
        {
            // Apply to ALL platforms
            foreach (var target in AllPlatforms)
            {
                var defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(target);

                if (defined && !defines.Contains(symbol))
                {
                    defines = string.IsNullOrEmpty(defines) ? symbol : defines + ";" + symbol;
                    PlayerSettings.SetScriptingDefineSymbolsForGroup(target, defines);
                }
                else if (!defined && defines.Contains(symbol))
                {
                    defines = defines.Replace(symbol + ";", "").Replace(";" + symbol, "").Replace(symbol, "");
                    PlayerSettings.SetScriptingDefineSymbolsForGroup(target, defines);
                }
            }

            UnityEngine.Debug.Log($"[PFC] {(defined ? "Added" : "Removed")} scripting define '{symbol}' on all platforms");
        }
    }
}
#endif
