using System;
using System.Collections.Generic;
using UnityEngine;

namespace PFC.Demo
{
    /// <summary>
    /// User profile data model for cloud save testing.
    /// </summary>
    [Serializable]
    public class UserProfile
    {
        public string UserId;
        public string Username;
        public int Coins;
        public long XP;
        public int Level;
        public string CreatedAt;
        public string LastSavedAt;
        public List<string> UnlockedAchievements;
        public string ProfileImageBase64;

        public UserProfile()
        {
            // Don't call SystemInfo.deviceUniqueIdentifier in constructor - causes serialization errors
            UserId = "";
            Username = "Player";
            Coins = 0;
            XP = 0;
            Level = 1;
            CreatedAt = DateTime.UtcNow.ToString("o");
            LastSavedAt = DateTime.UtcNow.ToString("o");
            UnlockedAchievements = new List<string>();
            ProfileImageBase64 = "";
        }

        /// <summary>
        /// Initialize UserId with device identifier. Call this from Awake/Start, not during serialization.
        /// </summary>
        public void InitializeUserId()
        {
            if (string.IsNullOrEmpty(UserId))
            {
                UserId = SystemInfo.deviceUniqueIdentifier;
            }
        }

        public void AddCoins(int amount)
        {
            Coins += amount;
            if (Coins < 0) Coins = 0;
            LastSavedAt = DateTime.UtcNow.ToString("o");
        }

        public void AddXP(long amount)
        {
            XP += amount;
            if (XP < 0) XP = 0;

            // Simple level formula: level = 1 + XP / 100
            int newLevel = 1 + (int)(XP / 100);
            if (newLevel > Level)
            {
                Level = newLevel;
                UnityEngine.Debug.Log($"[UserProfile] Level Up! Now level {Level}");
            }
            LastSavedAt = DateTime.UtcNow.ToString("o");
        }

        public void UnlockAchievement(string achievementId)
        {
            if (!UnlockedAchievements.Contains(achievementId))
            {
                UnlockedAchievements.Add(achievementId);
                LastSavedAt = DateTime.UtcNow.ToString("o");
                UnityEngine.Debug.Log($"[UserProfile] Achievement unlocked: {achievementId}");
            }
        }

        public bool HasAchievement(string achievementId)
        {
            return UnlockedAchievements.Contains(achievementId);
        }

        public override string ToString()
        {
            return $"Username: {Username}\n" +
                   $"Level: {Level}\n" +
                   $"XP: {XP} (Next level at {Level * 100})\n" +
                   $"Coins: {Coins}\n" +
                   $"Achievements: {UnlockedAchievements.Count}\n" +
                   $"Has Profile Image: {!string.IsNullOrEmpty(ProfileImageBase64)}\n" +
                   $"Last Saved: {LastSavedAt}";
        }
    }
}
