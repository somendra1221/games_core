using System;
using UnityEngine;
using UnityEngine.Scripting;
using PFC.Core;

namespace PFC.Adapters
{
    /// <summary>
    /// Default PlayerPrefs-backed progression service with simple level/XP tracking.
    /// Uses a standard formula: XP required = 100 * level^1.5
    /// </summary>
    [Preserve]
    [Service(typeof(IProgressionService))]
    public class DefaultProgressionService : IProgressionService
    {
        public bool IsInitialized => true;

        public event Action<long, string> OnXPAdded;
        public event Action<int, int> OnLevelUp;

        private const string LevelKey = "pfc_progression_level";
        private const string XPKey = "pfc_progression_xp";

        private int _level;
        private long _xp;

        public int Level => _level;
        public long XP => _xp;

        public long XPToNextLevel => GetXPForLevel(_level + 1) - _xp;

        public float Progress
        {
            get
            {
                var currentLevelXP = GetXPForLevel(_level);
                var nextLevelXP = GetXPForLevel(_level + 1);
                var range = nextLevelXP - currentLevelXP;
                if (range <= 0) return 1f;
                return UnityEngine.Mathf.Clamp01((float)(_xp - currentLevelXP) / range);
            }
        }

        public DefaultProgressionService()
        {
            _level = PlayerPrefs.GetInt(LevelKey, 1);
            var xpStr = PlayerPrefs.GetString(XPKey, "0");
            _xp = long.TryParse(xpStr, out var val) ? val : 0;
        }

        public void AddXP(long amount, string source = null)
        {
            if (amount <= 0) return;

            var oldLevel = _level;
            _xp += amount;

            // Check for level ups
            while (_xp >= GetXPForLevel(_level + 1))
            {
                _level++;
            }

            Save();

            UnityEngine.Debug.Log($"[PFC.Adapters] Progression AddXP: +{amount} (source={source}), total XP={_xp}, level={_level}");
            OnXPAdded?.Invoke(amount, source);

            if (_level > oldLevel)
            {
                UnityEngine.Debug.Log($"[PFC.Adapters] Level Up: {oldLevel} -> {_level}");
                OnLevelUp?.Invoke(oldLevel, _level);
            }
        }

        public long GetXPForLevel(int level)
        {
            if (level <= 1) return 0;
            return (long)(100 * Math.Pow(level, 1.5));
        }

        private void Save()
        {
            PlayerPrefs.SetInt(LevelKey, _level);
            PlayerPrefs.SetString(XPKey, _xp.ToString());
            PlayerPrefs.Save();
        }
    }
}
