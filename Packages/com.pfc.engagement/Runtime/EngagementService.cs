using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using PFC.Core;

namespace PFC.Engagement
{
    /// <summary>
    /// Engagement tracking service.
    /// Tracks sessions, consecutive days, retention, and play time.
    /// </summary>
    [Preserve]
    [Service(typeof(IEngagementService))]
    public class EngagementService : IEngagementService
    {
        private const string PrefsKey = "pfc_engagement_data";
        private static readonly int[] Milestones = { 1, 5, 10, 25, 50, 100 };

        private EngagementData _data;
        private float _sessionStartTime;

        public bool IsInitialized { get; private set; }

        public EngagementData Data => _data;
        public int SessionCount => _data.TotalSessions;
        public int ConsecutiveDays => _data.ConsecutiveDays;
        public float TotalPlayTime => _data.TotalPlayTimeSeconds;
        public bool IsFirstSession => _data.TotalSessions <= 1;
        public int DaysSinceInstall => _data.DaysSinceFirstPlay;

        public float CurrentSessionDuration
        {
            get
            {
                if (_sessionStartTime > 0f)
                    return Time.realtimeSinceStartup - _sessionStartTime;
                return _data.CurrentSessionSeconds;
            }
        }

        public bool IsReturnPlayer
        {
            get
            {
                if (string.IsNullOrEmpty(_data.LastPlayDate)) return false;
                if (DateTime.TryParse(_data.LastPlayDate, out var last))
                    return last.Date < DateTime.UtcNow.Date;
                return false;
            }
        }

        public event Action<EngagementData> OnSessionStarted;
        public event Action<EngagementData> OnSessionEnded;
        public event Action<int> OnMilestoneReached;

        public EngagementService()
        {
            LoadData();
            IsInitialized = true;
        }

        private bool _sessionActive;

        public void RecordSessionStart()
        {
            // If resuming from pause, don't count as new session — just restart timer
            if (_sessionActive)
            {
                _sessionStartTime = Time.realtimeSinceStartup;
                return;
            }

            _sessionActive = true;
            _sessionStartTime = Time.realtimeSinceStartup;
            _data.CurrentSessionSeconds = 0f;

            string todayStr = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");

            // First ever session
            if (string.IsNullOrEmpty(_data.FirstPlayDate))
            {
                _data.FirstPlayDate = todayStr;
            }

            // Update consecutive days
            if (!string.IsNullOrEmpty(_data.LastPlayDate) && DateTime.TryParse(_data.LastPlayDate, out var lastDate))
            {
                int daysDiff = (DateTime.UtcNow.Date - lastDate.Date).Days;
                if (daysDiff == 1)
                {
                    // Consecutive day
                    _data.ConsecutiveDays++;
                }
                else if (daysDiff > 1)
                {
                    // Streak broken
                    _data.ConsecutiveDays = 1;
                }
                // daysDiff == 0: same day, keep current streak
            }
            else
            {
                // Very first session
                _data.ConsecutiveDays = 1;
            }

            if (_data.ConsecutiveDays > _data.MaxConsecutiveDays)
                _data.MaxConsecutiveDays = _data.ConsecutiveDays;

            // Increment session count
            _data.TotalSessions++;

            // Update last play date
            _data.LastPlayDate = todayStr;

            // Track session dates (keep last 30)
            if (_data.SessionDates == null)
                _data.SessionDates = new List<string>();

            if (_data.SessionDates.Count == 0 || _data.SessionDates[_data.SessionDates.Count - 1] != todayStr)
                _data.SessionDates.Add(todayStr);

            while (_data.SessionDates.Count > 30)
                _data.SessionDates.RemoveAt(0);

            // Update retention flags
            UpdateRetentionFlags();

            SaveData();

            UnityEngine.Debug.Log($"[PFC.Engagement] Session #{_data.TotalSessions} started. Consecutive days: {_data.ConsecutiveDays}");

            OnSessionStarted?.Invoke(_data);

            // Check milestones
            foreach (var milestone in Milestones)
            {
                if (_data.TotalSessions == milestone)
                {
                    UnityEngine.Debug.Log($"[PFC.Engagement] Milestone reached: {milestone} sessions!");
                    OnMilestoneReached?.Invoke(milestone);
                    break;
                }
            }
        }

        public void RecordSessionEnd()
        {
            if (_sessionStartTime > 0f)
            {
                float sessionDuration = Time.realtimeSinceStartup - _sessionStartTime;
                _data.CurrentSessionSeconds += sessionDuration;
                _data.TotalPlayTimeSeconds += sessionDuration;
                _sessionStartTime = 0f;
            }

            _sessionActive = false;
            SaveData();

            UnityEngine.Debug.Log($"[PFC.Engagement] Session ended. Duration: {_data.CurrentSessionSeconds:F1}s, Total: {_data.TotalPlayTimeSeconds:F1}s");

            OnSessionEnded?.Invoke(_data);
        }

        private void UpdateRetentionFlags()
        {
            if (string.IsNullOrEmpty(_data.FirstPlayDate)) return;
            if (!DateTime.TryParse(_data.FirstPlayDate, out var firstDate)) return;

            int daysSinceFirst = (DateTime.UtcNow.Date - firstDate.Date).Days;

            if (daysSinceFirst >= 1 && _data.RetentionDay1 == 0)
                _data.RetentionDay1 = 1;

            if (daysSinceFirst >= 7 && _data.RetentionDay7 == 0)
                _data.RetentionDay7 = 1;

            if (daysSinceFirst >= 30 && _data.RetentionDay30 == 0)
                _data.RetentionDay30 = 1;
        }

        private void LoadData()
        {
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _data = JsonUtility.FromJson<EngagementData>(json);
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogWarning($"[PFC.Engagement] Failed to load data: {ex.Message}");
                    _data = new EngagementData();
                }
            }
            else
            {
                _data = new EngagementData();
            }

            if (_data.SessionDates == null)
                _data.SessionDates = new List<string>();
        }

        private void SaveData()
        {
            try
            {
                string json = JsonUtility.ToJson(_data);
                PlayerPrefs.SetString(PrefsKey, json);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Engagement] Failed to save data: {ex.Message}");
            }
        }
    }
}
