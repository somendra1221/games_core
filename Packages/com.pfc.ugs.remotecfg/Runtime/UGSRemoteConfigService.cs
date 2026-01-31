using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

#if PFC_UGS && UNITY_REMOTE_CONFIG
using Unity.Services.RemoteConfig;
#endif

namespace PFC.RemoteConfig
{
    /// <summary>
    /// UGS Remote Config service implementation.
    /// </summary>
    [Preserve]
    [Service(typeof(IRemoteConfigService))]
    public class UGSRemoteConfigService : IRemoteConfigService
    {
        public bool IsInitialized { get; private set; }
        public DateTime LastFetchTime { get; private set; }
        public bool IsFetching { get; private set; }

        public event Action OnConfigFetched;
        public event Action<string> OnConfigFetchFailed;

        private Dictionary<string, object> _cachedConfig;
        private readonly Dictionary<string, object> _defaults;

        public UGSRemoteConfigService()
        {
            _cachedConfig = new Dictionary<string, object>();
            _defaults = new Dictionary<string, object>();
            LoadCachedConfig();
        }

        public async Task<bool> FetchAsync(CancellationToken cancellationToken = default)
        {
            if (IsFetching) return false;

            IsFetching = true;

#if PFC_UGS && UNITY_REMOTE_CONFIG
            try
            {
                // Set up attributes for targeting
                var userAttributes = new UserAttributes();
                var appAttributes = new AppAttributes();

                RemoteConfigService.Instance.FetchCompleted += HandleFetchCompleted;

                await RemoteConfigService.Instance.FetchConfigsAsync(userAttributes, appAttributes);

                IsInitialized = true;
                LastFetchTime = DateTime.UtcNow;
                SaveCachedConfig();

                UnityEngine.Debug.Log("[PFC.RemoteConfig] Config fetched successfully.");
                OnConfigFetched?.Invoke();

                return true;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.RemoteConfig] Fetch failed: {ex.Message}");
                OnConfigFetchFailed?.Invoke(ex.Message);
                return false;
            }
            finally
            {
                IsFetching = false;
                RemoteConfigService.Instance.FetchCompleted -= HandleFetchCompleted;
            }
#else
            // Mock fetch
            await Task.Delay(100, cancellationToken);
            IsInitialized = true;
            LastFetchTime = DateTime.UtcNow;
            IsFetching = false;

            UnityEngine.Debug.Log("[PFC.RemoteConfig] Mock config fetch completed.");
            OnConfigFetched?.Invoke();

            return true;
#endif
        }

#if PFC_UGS && UNITY_REMOTE_CONFIG
        private void HandleFetchCompleted(ConfigResponse response)
        {
            if (response.status == ConfigRequestStatus.Success)
            {
                UnityEngine.Debug.Log($"[PFC.RemoteConfig] Fetch completed. Origin: {response.requestOrigin}");
            }
        }

        // Attribute structs for Remote Config
        private struct UserAttributes { }
        private struct AppAttributes { }
#endif

        public bool GetBool(string key, bool defaultValue = false)
        {
#if PFC_UGS && UNITY_REMOTE_CONFIG
            if (IsInitialized)
            {
                return RemoteConfigService.Instance.appConfig.GetBool(key, defaultValue);
            }
#endif
            if (_cachedConfig.TryGetValue(key, out var value))
            {
                return Convert.ToBoolean(value);
            }
            return defaultValue;
        }

        public int GetInt(string key, int defaultValue = 0)
        {
#if PFC_UGS && UNITY_REMOTE_CONFIG
            if (IsInitialized)
            {
                return RemoteConfigService.Instance.appConfig.GetInt(key, defaultValue);
            }
#endif
            if (_cachedConfig.TryGetValue(key, out var value))
            {
                return Convert.ToInt32(value);
            }
            return defaultValue;
        }

        public float GetFloat(string key, float defaultValue = 0f)
        {
#if PFC_UGS && UNITY_REMOTE_CONFIG
            if (IsInitialized)
            {
                return RemoteConfigService.Instance.appConfig.GetFloat(key, defaultValue);
            }
#endif
            if (_cachedConfig.TryGetValue(key, out var value))
            {
                return Convert.ToSingle(value);
            }
            return defaultValue;
        }

        public string GetString(string key, string defaultValue = "")
        {
#if PFC_UGS && UNITY_REMOTE_CONFIG
            if (IsInitialized)
            {
                return RemoteConfigService.Instance.appConfig.GetString(key, defaultValue);
            }
#endif
            if (_cachedConfig.TryGetValue(key, out var value))
            {
                return value?.ToString() ?? defaultValue;
            }
            return defaultValue;
        }

        public T GetJson<T>(string key, T defaultValue = default) where T : class
        {
#if PFC_UGS && UNITY_REMOTE_CONFIG
            if (IsInitialized)
            {
                var remoteJson = RemoteConfigService.Instance.appConfig.GetJson(key);
                if (!string.IsNullOrEmpty(remoteJson))
                {
                    try
                    {
                        return JsonUtility.FromJson<T>(remoteJson);
                    }
                    catch
                    {
                        return defaultValue;
                    }
                }
            }
#endif
            if (_cachedConfig.TryGetValue(key, out var value) && value is string cachedJson)
            {
                try
                {
                    return JsonUtility.FromJson<T>(cachedJson);
                }
                catch
                {
                    return defaultValue;
                }
            }
            return defaultValue;
        }

        public bool HasKey(string key)
        {
#if PFC_UGS && UNITY_REMOTE_CONFIG
            if (IsInitialized)
            {
                return RemoteConfigService.Instance.appConfig.HasKey(key);
            }
#endif
            return _cachedConfig.ContainsKey(key);
        }

        public IEnumerable<string> GetAllKeys()
        {
#if PFC_UGS && UNITY_REMOTE_CONFIG
            if (IsInitialized)
            {
                return RemoteConfigService.Instance.appConfig.GetKeys();
            }
#endif
            return _cachedConfig.Keys;
        }

        private void LoadCachedConfig()
        {
            try
            {
                var json = PlayerPrefs.GetString("pfc_remote_config_cache", "");
                if (!string.IsNullOrEmpty(json))
                {
                    _cachedConfig = JsonUtility.FromJson<SerializableDict>(json)?.ToDictionary()
                        ?? new Dictionary<string, object>();
                }
            }
            catch
            {
                _cachedConfig = new Dictionary<string, object>();
            }
        }

        private void SaveCachedConfig()
        {
#if PFC_UGS && UNITY_REMOTE_CONFIG
            try
            {
                var keys = RemoteConfigService.Instance.appConfig.GetKeys();
                _cachedConfig.Clear();

                foreach (var key in keys)
                {
                    _cachedConfig[key] = RemoteConfigService.Instance.appConfig.GetString(key);
                }

                var dict = new SerializableDict(_cachedConfig);
                var json = JsonUtility.ToJson(dict);
                PlayerPrefs.SetString("pfc_remote_config_cache", json);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.RemoteConfig] Failed to cache config: {ex.Message}");
            }
#endif
        }

        [Serializable]
        private class SerializableDict
        {
            public List<string> Keys = new List<string>();
            public List<string> Values = new List<string>();

            public SerializableDict() { }

            public SerializableDict(Dictionary<string, object> dict)
            {
                foreach (var kvp in dict)
                {
                    Keys.Add(kvp.Key);
                    Values.Add(kvp.Value?.ToString() ?? "");
                }
            }

            public Dictionary<string, object> ToDictionary()
            {
                var dict = new Dictionary<string, object>();
                for (int i = 0; i < Keys.Count && i < Values.Count; i++)
                {
                    dict[Keys[i]] = Values[i];
                }
                return dict;
            }
        }
    }
}
