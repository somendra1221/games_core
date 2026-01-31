using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using PFC.Core;
using UnityEngine;

namespace PFC.RateLimit
{
    /// <summary>
    /// Rate limiting and cooldown service with persistence.
    /// </summary>
    [Preserve]
    [Service(typeof(IRateLimitService))]
    public class RateLimitService : IRateLimitService
    {
        public bool IsInitialized { get; private set; }

        public event Action<string> OnCooldownExpired;
        public event Action<string, TimeSpan> OnCooldownStarted;

        private readonly Dictionary<string, CooldownData> _cooldowns = new Dictionary<string, CooldownData>();
        private RateLimitMonitor _monitor;

        private const string SaveKey = "pfc_ratelimit_data";

        public RateLimitService()
        {
            LoadCooldowns();
            StartMonitoring();
            IsInitialized = true;
        }

        private void StartMonitoring()
        {
            var go = new GameObject("[PFC RateLimit Monitor]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _monitor = go.AddComponent<RateLimitMonitor>();
            _monitor.Initialize(this);
        }

        public bool CanExecute(string key)
        {
            if (!_cooldowns.TryGetValue(key, out var data))
            {
                return true;
            }

            return DateTime.UtcNow >= data.ExpirationTime;
        }

        public void Execute(string key, TimeSpan cooldown)
        {
            var now = DateTime.UtcNow;
            var expiration = now + cooldown;

            _cooldowns[key] = new CooldownData
            {
                Key = key,
                StartTime = now,
                ExpirationTime = expiration,
                Duration = cooldown
            };

            SaveCooldowns();
            OnCooldownStarted?.Invoke(key, cooldown);
            UnityEngine.Debug.Log($"[PFC.RateLimit] Started cooldown for '{key}': {cooldown.TotalSeconds}s");
        }

        public TimeSpan GetRemainingTime(string key)
        {
            if (!_cooldowns.TryGetValue(key, out var data))
            {
                return TimeSpan.Zero;
            }

            var remaining = data.ExpirationTime - DateTime.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        public DateTime GetExpirationTime(string key)
        {
            if (_cooldowns.TryGetValue(key, out var data))
            {
                return data.ExpirationTime;
            }
            return DateTime.MinValue;
        }

        public void Reset(string key)
        {
            if (_cooldowns.Remove(key))
            {
                SaveCooldowns();
                UnityEngine.Debug.Log($"[PFC.RateLimit] Reset cooldown for '{key}'");
            }
        }

        public void ResetAll()
        {
            _cooldowns.Clear();
            SaveCooldowns();
            UnityEngine.Debug.Log("[PFC.RateLimit] Reset all cooldowns");
        }

        public bool HasCooldown(string key)
        {
            return _cooldowns.ContainsKey(key);
        }

        public TimeSpan GetTotalDuration(string key)
        {
            if (_cooldowns.TryGetValue(key, out var data))
            {
                return data.Duration;
            }
            return TimeSpan.Zero;
        }

        internal void CheckExpiredCooldowns()
        {
            var now = DateTime.UtcNow;
            var expired = new List<string>();

            foreach (var kvp in _cooldowns)
            {
                if (now >= kvp.Value.ExpirationTime && !kvp.Value.FiredExpired)
                {
                    kvp.Value.FiredExpired = true;
                    expired.Add(kvp.Key);
                }
            }

            foreach (var key in expired)
            {
                OnCooldownExpired?.Invoke(key);
                UnityEngine.Debug.Log($"[PFC.RateLimit] Cooldown expired for '{key}'");
            }
        }

        private void LoadCooldowns()
        {
            var json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                var saveData = JsonUtility.FromJson<CooldownSaveData>(json);
                if (saveData?.Cooldowns == null) return;

                foreach (var data in saveData.Cooldowns)
                {
                    // Skip expired cooldowns
                    if (DateTime.UtcNow < data.ExpirationTime)
                    {
                        _cooldowns[data.Key] = data;
                    }
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.RateLimit] Failed to load cooldowns: {ex.Message}");
            }
        }

        private void SaveCooldowns()
        {
            var saveData = new CooldownSaveData
            {
                Cooldowns = new List<CooldownData>(_cooldowns.Values)
            };

            var json = JsonUtility.ToJson(saveData);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }

        [Serializable]
        private class CooldownData
        {
            public string Key;
            public long StartTimeTicks;
            public long ExpirationTimeTicks;
            public long DurationTicks;
            [NonSerialized] public bool FiredExpired;

            public DateTime StartTime
            {
                get => new DateTime(StartTimeTicks, DateTimeKind.Utc);
                set => StartTimeTicks = value.Ticks;
            }

            public DateTime ExpirationTime
            {
                get => new DateTime(ExpirationTimeTicks, DateTimeKind.Utc);
                set => ExpirationTimeTicks = value.Ticks;
            }

            public TimeSpan Duration
            {
                get => TimeSpan.FromTicks(DurationTicks);
                set => DurationTicks = value.Ticks;
            }
        }

        [Serializable]
        private class CooldownSaveData
        {
            public List<CooldownData> Cooldowns;
        }
    }

    /// <summary>
    /// MonoBehaviour to check expired cooldowns.
    /// </summary>
    internal class RateLimitMonitor : MonoBehaviour
    {
        private RateLimitService _service;
        private float _checkInterval = 1f;
        private float _timer;

        public void Initialize(RateLimitService service)
        {
            _service = service;
        }

        private void Update()
        {
            _timer += Time.unscaledDeltaTime;
            if (_timer >= _checkInterval)
            {
                _timer = 0f;
                _service?.CheckExpiredCooldowns();
            }
        }
    }
}
