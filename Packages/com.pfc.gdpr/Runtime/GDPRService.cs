using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

namespace PFC.GDPR
{
    /// <summary>
    /// GDPR compliance service.
    /// Provides core GDPR functionality: consent management, data export, data deletion, privacy policy.
    /// </summary>
    [Preserve]
    [Service(typeof(IGDPRService))]
    public class GDPRService : IGDPRService
    {
        public bool IsInitialized { get; private set; }

        public bool HasConsentedToDataCollection
        {
            get => PlayerPrefs.GetInt(ConsentKey, 0) == 1;
        }

        private const string ConsentKey = "pfc_gdpr_consent";
        private string _privacyPolicyUrl = "";

        public GDPRService()
        {
            LoadConfig();
            IsInitialized = true;
        }

        private void LoadConfig()
        {
#if PFC_HAS_CONFIG
            var config = PFC.Config.PFCGameConfig.Instance;
            if (config != null)
            {
                _privacyPolicyUrl = config.PrivacyPolicyUrl;
            }
#endif
        }

        public void SetDataCollectionConsent(bool consent)
        {
            PlayerPrefs.SetInt(ConsentKey, consent ? 1 : 0);
            PlayerPrefs.Save();

            UnityEngine.Debug.Log($"[PFC.GDPR] Data collection consent set to: {consent}");
        }

        public async Task<GDPRResult<string>> ExportUserDataAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var exportData = new Dictionary<string, object>
                {
                    { "ExportDate", DateTime.UtcNow.ToString("o") },
                    { "DeviceId", SystemInfo.deviceUniqueIdentifier },
                    { "Platform", Application.platform.ToString() },
                    { "AppVersion", Application.version }
                };

                // Export PlayerPrefs keys we manage
                var pfcKeys = new List<string>();
                var prefKeys = new[] { ConsentKey, "pfc_ads_consent", "pfc_ads_ccpa", "pfc_haptics_enabled", "pfc_ratelimit_data" };
                foreach (var key in prefKeys)
                {
                    if (PlayerPrefs.HasKey(key))
                    {
                        pfcKeys.Add(key);
                    }
                }
                exportData["PlayerPrefsKeys"] = pfcKeys;

                // Export consent status
                exportData["ConsentStatus"] = new Dictionary<string, object>
                {
                    { "DataCollection", HasConsentedToDataCollection }
                };

                // Note: For full data export including saves, analytics, cloud data,
                // projects should extend this service or implement their own export logic
                exportData["Note"] = "Additional game data may be stored in local saves or cloud. Contact support for full data export.";

                var json = JsonUtility.ToJson(new SerializableDict(exportData), true);
                UnityEngine.Debug.Log($"[PFC.GDPR] User data exported ({json.Length} bytes)");

                return GDPRResult<string>.Succeeded(json);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.GDPR] Export failed: {ex.Message}");
                return GDPRResult<string>.Failed(ex.Message);
            }
        }

        public async Task<GDPRResult> DeleteUserDataAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                UnityEngine.Debug.Log("[PFC.GDPR] Starting user data deletion...");

                // Delete local save files in persistent data path
                var savePath = Application.persistentDataPath;
                if (System.IO.Directory.Exists(savePath))
                {
                    var jsonFiles = System.IO.Directory.GetFiles(savePath, "*.json");
                    foreach (var file in jsonFiles)
                    {
                        try
                        {
                            System.IO.File.Delete(file);
                        }
                        catch (Exception e)
                        {
                            UnityEngine.Debug.LogWarning($"[PFC.GDPR] Could not delete file {file}: {e.Message}");
                        }
                    }
                    UnityEngine.Debug.Log($"[PFC.GDPR] Deleted {jsonFiles.Length} local save files");
                }

                // Delete PFC-managed PlayerPrefs
                var pfcKeys = new[] { ConsentKey, "pfc_ads_consent", "pfc_ads_ccpa", "pfc_haptics_enabled",
                                      "pfc_ratelimit_data", "pfc_review_data" };
                foreach (var key in pfcKeys)
                {
                    PlayerPrefs.DeleteKey(key);
                }
                PlayerPrefs.Save();
                UnityEngine.Debug.Log("[PFC.GDPR] PlayerPrefs deleted");

                // Note: Cloud save deletion should be handled separately by projects
                // that use cloud save functionality

                UnityEngine.Debug.Log("[PFC.GDPR] User data deletion completed");
                return GDPRResult.Succeeded();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.GDPR] Deletion failed: {ex.Message}");
                return GDPRResult.Failed(ex.Message);
            }
        }

        public void ShowPrivacyPolicy()
        {
            if (!string.IsNullOrEmpty(_privacyPolicyUrl))
            {
                Application.OpenURL(_privacyPolicyUrl);
            }
            else
            {
                UnityEngine.Debug.LogWarning("[PFC.GDPR] Privacy policy URL not configured");
            }
        }

        public DataCollectionSummary GetDataCollectionSummary()
        {
            return new DataCollectionSummary
            {
                CollectsAnalytics = false, // Depends on project configuration
                CollectsDeviceInfo = true, // Device ID for analytics
                CollectsGameProgress = true, // Most games save progress
                CollectsPurchaseHistory = false, // Handled by platform
                UsesCloudSave = false, // Depends on project configuration
                UsesAdvertisingId = false, // Only if ads enabled and consented
                DataCategories = new[]
                {
                    "Game Progress",
                    "Device Information",
                    "Preferences"
                },
                PrivacyPolicyUrl = _privacyPolicyUrl
            };
        }

        /// <summary>
        /// Helper class for JSON serialization.
        /// </summary>
        [Serializable]
        private class SerializableDict
        {
            public string ExportDate;
            public string DeviceId;
            public string Platform;
            public string AppVersion;
            public string[] PlayerPrefsKeys;
            public bool DataCollectionConsent;
            public string Note;

            public SerializableDict(Dictionary<string, object> data)
            {
                ExportDate = data.ContainsKey("ExportDate") ? data["ExportDate"].ToString() : "";
                DeviceId = data.ContainsKey("DeviceId") ? data["DeviceId"].ToString() : "";
                Platform = data.ContainsKey("Platform") ? data["Platform"].ToString() : "";
                AppVersion = data.ContainsKey("AppVersion") ? data["AppVersion"].ToString() : "";
                Note = data.ContainsKey("Note") ? data["Note"].ToString() : "";

                if (data.ContainsKey("PlayerPrefsKeys") && data["PlayerPrefsKeys"] is List<string> keys)
                {
                    PlayerPrefsKeys = keys.ToArray();
                }
                else
                {
                    PlayerPrefsKeys = Array.Empty<string>();
                }

                if (data.ContainsKey("ConsentStatus") && data["ConsentStatus"] is Dictionary<string, object> consent)
                {
                    DataCollectionConsent = consent.ContainsKey("DataCollection") && (bool)consent["DataCollection"];
                }
            }
        }
    }
}
