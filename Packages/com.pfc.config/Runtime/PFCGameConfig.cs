using UnityEngine;

namespace PFC.Config
{
    /// <summary>
    /// Central configuration ScriptableObject for PFC games.
    /// Create one per game and place in Resources folder.
    /// </summary>
    [CreateAssetMenu(fileName = "PFCGameConfig", menuName = "PFC/Game Configuration")]
    public class PFCGameConfig : ScriptableObject
    {
        [Header("Game Identity")]
        [Tooltip("Unique identifier for this game (e.g., com.yourcompany.gamename).")]
        public string GameId = "com.pfcgames.mygame";

        [Tooltip("Human-readable game name.")]
        public string GameName = "My Game";

        [Tooltip("Current game version.")]
        public string GameVersion = "1.0.0";

        [Header("Unity Gaming Services")]
        [Tooltip("UGS Environment: Production, Staging, or Development.")]
        public UGSEnvironment UGSEnvironment = UGSEnvironment.Development;

        [Tooltip("UGS Project ID from Unity Dashboard (leave empty to use linked project).")]
        public string UGSProjectId = "";

        [Header("Appodeal Configuration")]
        [Tooltip("Android Appodeal App Key.")]
        public string AppodealAndroidKey = "";

        [Tooltip("iOS Appodeal App Key.")]
        public string AppodealIOSKey = "";

        [Tooltip("Enable test ads during development.")]
        public bool AppodealTestMode = true;

        [Tooltip("Enable COPPA compliance (child-directed treatment).")]
        public bool ChildDirectedTreatment = false;

        [Header("AdMob Configuration (Required for Appodeal)")]
        [Tooltip("Android AdMob App ID (format: ca-app-pub-XXXXXXXXXXXXXXXX~XXXXXXXXXX)")]
        public string AdMobAndroidAppId = "";

        [Tooltip("iOS AdMob App ID (format: ca-app-pub-XXXXXXXXXXXXXXXX~XXXXXXXXXX)")]
        public string AdMobIOSAppId = "";

        [Header("Android Permissions (Auto-added to AndroidManifest.xml)")]
        [Tooltip("Add AD_ID permission for Google Advertising ID (required for personalized ads)")]
        public bool AndroidPermissionAdId = true;

        [Tooltip("Add VIBRATE permission for haptic feedback")]
        public bool AndroidPermissionVibrate = true;

        [Tooltip("Add ACCESS_FINE_LOCATION for location-based ads (optional, increases ad revenue)")]
        public bool AndroidPermissionFineLocation = false;

        [Tooltip("Add ACCESS_COARSE_LOCATION for approximate location (optional)")]
        public bool AndroidPermissionCoarseLocation = false;

        [Header("Privacy & Consent")]
        [Tooltip("Default to non-personalized ads if user consent is unknown.")]
        public bool DefaultToNonPersonalized = true;

        [Tooltip("Privacy policy URL (shown in consent dialogs).")]
        public string PrivacyPolicyUrl = "";

        [Header("Feature Toggles")]
        public FeatureToggles Features = new FeatureToggles();

        [Header("Ad Placements")]
        public AdPlacementConfig AdPlacements = new AdPlacementConfig();

        [Header("Save Configuration")]
        [Tooltip("Encrypt save files for security.")]
        public bool EncryptSaves = false;

        [Tooltip("Encryption key (auto-generated if empty).")]
        public string EncryptionKey = "";

        [Tooltip("Current save format version for migrations.")]
        public int SaveFormatVersion = 1;

        [Header("Review Configuration")]
        [Tooltip("Prompt for review after completing this level.")]
        public int ReviewPromptLevel = 10;

        [Tooltip("Prompt for review after this many sessions.")]
        public int ReviewPromptSessionCount = 5;

        [Tooltip("Minimum days between review prompts.")]
        public int ReviewCooldownDays = 30;

        [Header("Update Configuration")]
        [Tooltip("App Store ID for iOS (numeric ID from App Store Connect).")]
        public string AppStoreId = "";

        [Tooltip("Minimum version code that users must update to. Set to 0 to disable force update.")]
        public int ForceUpdateMinVersion = 0;

        [Tooltip("Automatically check for updates on app launch.")]
        public bool AutoCheckForUpdates = true;

        // Singleton accessor
        private static PFCGameConfig _instance;

        /// <summary>
        /// Get the game configuration instance from Resources.
        /// </summary>
        public static PFCGameConfig Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<PFCGameConfig>("PFCGameConfig");
                    if (_instance == null)
                    {
                        UnityEngine.Debug.LogError("[PFC] PFCGameConfig not found in Resources folder! " +
                            "Create one via Assets > Create > PFC > Game Configuration");
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// Get the correct Appodeal key for the current platform.
        /// </summary>
        public string AppodealKey
        {
            get
            {
#if UNITY_ANDROID
                return AppodealAndroidKey;
#elif UNITY_IOS
                return AppodealIOSKey;
#else
                return AppodealAndroidKey; // Default to Android for editor
#endif
            }
        }

        /// <summary>
        /// Check if any Appodeal key is configured.
        /// </summary>
        public bool HasAppodealKey => !string.IsNullOrEmpty(AppodealKey);

        /// <summary>
        /// Get UGS environment name string.
        /// </summary>
        public string UGSEnvironmentName => UGSEnvironment.ToString().ToLower();

        private void OnValidate()
        {
            // Auto-generate encryption key if needed
            if (EncryptSaves && string.IsNullOrEmpty(EncryptionKey))
            {
                EncryptionKey = System.Guid.NewGuid().ToString("N");
            }
        }
    }

    /// <summary>
    /// Unity Gaming Services environment.
    /// </summary>
    public enum UGSEnvironment
    {
        Development,
        Staging,
        Production
    }
}
