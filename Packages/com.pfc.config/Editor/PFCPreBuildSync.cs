#if UNITY_EDITOR
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

namespace PFC.Config.Editor
{
    /// <summary>
    /// Pre-build callback that syncs PFCGameConfig values to Appodeal settings.
    /// Runs before every build to ensure settings are in sync.
    /// </summary>
    public class PFCPreBuildSync : IPreprocessBuildWithReport
    {
        // Run early, before Appodeal's pre-processor
        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            var config = Resources.Load<PFCGameConfig>("PFCGameConfig");
            if (config == null)
            {
                UnityEngine.Debug.LogWarning("[PFC] PFCGameConfig not found. Skipping pre-build sync.");
                return;
            }

            SyncAdMobIds(config);
            SyncToGoogleMobileAdsSettings(config);
        }

        public static void SyncToGoogleMobileAdsSettings(PFCGameConfig config)
        {
            const string googleAdsSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";

            if (!File.Exists(googleAdsSettingsPath))
            {
                UnityEngine.Debug.Log("[PFC] Google Mobile Ads settings not found. Skipping sync.");
                return;
            }

            var googleSettings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(googleAdsSettingsPath);
            if (googleSettings == null) return;

            var type = googleSettings.GetType();
            bool changed = false;

            // Sync Android AdMob App ID
            if (!string.IsNullOrEmpty(config.AdMobAndroidAppId))
            {
                var androidProp = type.GetProperty("GoogleMobileAdsAndroidAppId");
                if (androidProp != null)
                {
                    var currentValue = androidProp.GetValue(googleSettings) as string;
                    if (currentValue != config.AdMobAndroidAppId)
                    {
                        androidProp.SetValue(googleSettings, config.AdMobAndroidAppId);
                        changed = true;
                        UnityEngine.Debug.Log($"[PFC] Set Google Mobile Ads Android App ID: {config.AdMobAndroidAppId}");
                    }
                }
            }

            // Sync iOS AdMob App ID
            if (!string.IsNullOrEmpty(config.AdMobIOSAppId))
            {
                var iosProp = type.GetProperty("GoogleMobileAdsIOSAppId");
                if (iosProp != null)
                {
                    var currentValue = iosProp.GetValue(googleSettings) as string;
                    if (currentValue != config.AdMobIOSAppId)
                    {
                        iosProp.SetValue(googleSettings, config.AdMobIOSAppId);
                        changed = true;
                        UnityEngine.Debug.Log($"[PFC] Set Google Mobile Ads iOS App ID: {config.AdMobIOSAppId}");
                    }
                }
            }

            if (changed)
            {
                EditorUtility.SetDirty(googleSettings);
                AssetDatabase.SaveAssets();
                UnityEngine.Debug.Log("[PFC] Pre-build: Synced AdMob App IDs to Google Mobile Ads Settings");
            }
        }

        public static void SyncAdMobIds(PFCGameConfig config)
        {
            const string appodealSettingsPath = "Assets/Appodeal/Editor/InternalResources/AppodealSettings.asset";

            if (!File.Exists(appodealSettingsPath))
            {
                UnityEngine.Debug.Log("[PFC] Appodeal settings not found. Skipping AdMob sync.");
                return;
            }

            var appodealSettings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(appodealSettingsPath);
            if (appodealSettings == null) return;

            var type = appodealSettings.GetType();
            bool changed = false;

            // Sync Android AdMob App ID
            if (!string.IsNullOrEmpty(config.AdMobAndroidAppId))
            {
                var androidProp = type.GetProperty("AdMobAndroidAppId");
                if (androidProp != null)
                {
                    var currentValue = androidProp.GetValue(appodealSettings) as string;
                    if (currentValue != config.AdMobAndroidAppId)
                    {
                        androidProp.SetValue(appodealSettings, config.AdMobAndroidAppId);
                        changed = true;
                        UnityEngine.Debug.Log($"[PFC] Set Android AdMob App ID: {config.AdMobAndroidAppId}");
                    }
                }
            }

            // Sync iOS AdMob App ID
            if (!string.IsNullOrEmpty(config.AdMobIOSAppId))
            {
                var iosProp = type.GetProperty("AdMobIosAppId");
                if (iosProp != null)
                {
                    var currentValue = iosProp.GetValue(appodealSettings) as string;
                    if (currentValue != config.AdMobIOSAppId)
                    {
                        iosProp.SetValue(appodealSettings, config.AdMobIOSAppId);
                        changed = true;
                        UnityEngine.Debug.Log($"[PFC] Set iOS AdMob App ID: {config.AdMobIOSAppId}");
                    }
                }
            }

            if (changed)
            {
                EditorUtility.SetDirty(appodealSettings);
                AssetDatabase.SaveAssets();
                UnityEngine.Debug.Log("[PFC] Pre-build: Synced AdMob App IDs to Appodeal Settings");
            }
        }
    }

#if UNITY_ANDROID
    /// <summary>
    /// Post-process callback for Android builds to add required permissions to AndroidManifest.xml
    /// </summary>
    public class PFCAndroidManifestProcessor : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 1;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var config = Resources.Load<PFCGameConfig>("PFCGameConfig");

            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                UnityEngine.Debug.LogWarning($"[PFC] AndroidManifest.xml not found at: {manifestPath}");
                return;
            }

            var doc = new XmlDocument();
            doc.Load(manifestPath);

            var manifestNode = doc.SelectSingleNode("/manifest");
            if (manifestNode == null)
            {
                UnityEngine.Debug.LogError("[PFC] Could not find manifest node in AndroidManifest.xml");
                return;
            }

            string androidNamespace = "http://schemas.android.com/apk/res/android";
            var nsMgr = new XmlNamespaceManager(doc.NameTable);
            nsMgr.AddNamespace("android", androidNamespace);

            bool modified = false;

            // Always add required permissions for network access
            string[] alwaysRequiredPermissions = new[]
            {
                "android.permission.INTERNET",
                "android.permission.ACCESS_NETWORK_STATE"
            };

            foreach (var permission in alwaysRequiredPermissions)
            {
                if (!HasPermission(doc, nsMgr, permission))
                {
                    AddPermission(doc, manifestNode, androidNamespace, permission);
                    modified = true;
                    UnityEngine.Debug.Log($"[PFC] Added Android permission: {permission}");
                }
            }

            // Add configurable permissions based on PFCGameConfig
            if (config != null)
            {
                // AD_ID permission (required for personalized ads)
                if (config.AndroidPermissionAdId)
                {
                    if (!HasPermission(doc, nsMgr, "com.google.android.gms.permission.AD_ID"))
                    {
                        AddPermission(doc, manifestNode, androidNamespace, "com.google.android.gms.permission.AD_ID");
                        modified = true;
                        UnityEngine.Debug.Log("[PFC] Added Android permission: com.google.android.gms.permission.AD_ID");
                    }
                }

                // VIBRATE permission (for haptics)
                if (config.AndroidPermissionVibrate)
                {
                    if (!HasPermission(doc, nsMgr, "android.permission.VIBRATE"))
                    {
                        AddPermission(doc, manifestNode, androidNamespace, "android.permission.VIBRATE");
                        modified = true;
                        UnityEngine.Debug.Log("[PFC] Added Android permission: android.permission.VIBRATE");
                    }
                }

                // Fine location permission (optional, for location-based ads)
                if (config.AndroidPermissionFineLocation)
                {
                    if (!HasPermission(doc, nsMgr, "android.permission.ACCESS_FINE_LOCATION"))
                    {
                        AddPermission(doc, manifestNode, androidNamespace, "android.permission.ACCESS_FINE_LOCATION");
                        modified = true;
                        UnityEngine.Debug.Log("[PFC] Added Android permission: android.permission.ACCESS_FINE_LOCATION");
                    }
                }

                // Coarse location permission (optional)
                if (config.AndroidPermissionCoarseLocation)
                {
                    if (!HasPermission(doc, nsMgr, "android.permission.ACCESS_COARSE_LOCATION"))
                    {
                        AddPermission(doc, manifestNode, androidNamespace, "android.permission.ACCESS_COARSE_LOCATION");
                        modified = true;
                        UnityEngine.Debug.Log("[PFC] Added Android permission: android.permission.ACCESS_COARSE_LOCATION");
                    }
                }
            }
            else
            {
                // No config found, add AD_ID by default
                if (!HasPermission(doc, nsMgr, "com.google.android.gms.permission.AD_ID"))
                {
                    AddPermission(doc, manifestNode, androidNamespace, "com.google.android.gms.permission.AD_ID");
                    modified = true;
                    UnityEngine.Debug.Log("[PFC] Added Android permission: com.google.android.gms.permission.AD_ID (default)");
                }
            }

            if (modified)
            {
                doc.Save(manifestPath);
                UnityEngine.Debug.Log("[PFC] Updated AndroidManifest.xml with required permissions");
            }
        }

        private bool HasPermission(XmlDocument doc, XmlNamespaceManager nsMgr, string permission)
        {
            var existingNode = doc.SelectSingleNode(
                $"/manifest/uses-permission[@android:name='{permission}']", nsMgr);
            return existingNode != null;
        }

        private void AddPermission(XmlDocument doc, XmlNode manifestNode, string androidNs, string permission)
        {
            var permissionNode = doc.CreateElement("uses-permission");
            var nameAttr = doc.CreateAttribute("android", "name", androidNs);
            nameAttr.Value = permission;
            permissionNode.Attributes.Append(nameAttr);

            // Insert after manifest attributes but before application
            var applicationNode = manifestNode.SelectSingleNode("application");
            if (applicationNode != null)
            {
                manifestNode.InsertBefore(permissionNode, applicationNode);
            }
            else
            {
                manifestNode.AppendChild(permissionNode);
            }
        }
    }
#endif
}
#endif
