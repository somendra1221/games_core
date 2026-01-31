using System.Collections.Generic;
using UnityEngine;

namespace PFC.Migration.Shims
{
    /// <summary>
    /// Static shim for legacy analytics code.
    /// Routes calls to the new analytics service or logs them if not available.
    ///
    /// Note: This shim provides fallback logging. For actual analytics tracking,
    /// use the PFC.Analytics package directly when available.
    /// </summary>
    public static class AnalyticsShim
    {
        /// <summary>
        /// Track a custom event.
        /// </summary>
        public static void TrackEvent(string eventName, Dictionary<string, object> parameters = null)
        {
            // Fallback: just log
            if (parameters != null && parameters.Count > 0)
            {
                UnityEngine.Debug.Log($"[AnalyticsShim] Event: {eventName} | Params: {DictToString(parameters)}");
            }
            else
            {
                UnityEngine.Debug.Log($"[AnalyticsShim] Event: {eventName}");
            }
        }

        /// <summary>
        /// Track screen view.
        /// </summary>
        public static void TrackScreenView(string screenName)
        {
            UnityEngine.Debug.Log($"[AnalyticsShim] Screen: {screenName}");
        }

        /// <summary>
        /// Track level start.
        /// </summary>
        public static void TrackLevelStart(int levelNumber, string levelName = null)
        {
            UnityEngine.Debug.Log($"[AnalyticsShim] Level Start: {levelNumber} ({levelName ?? "unnamed"})");
        }

        /// <summary>
        /// Track level complete.
        /// </summary>
        public static void TrackLevelComplete(int levelNumber, int score = 0, float duration = 0)
        {
            UnityEngine.Debug.Log($"[AnalyticsShim] Level Complete: {levelNumber} | Score: {score} | Duration: {duration}s");
        }

        /// <summary>
        /// Track level fail.
        /// </summary>
        public static void TrackLevelFail(int levelNumber, string reason = null)
        {
            UnityEngine.Debug.Log($"[AnalyticsShim] Level Fail: {levelNumber} | Reason: {reason ?? "unknown"}");
        }

        /// <summary>
        /// Track tutorial events.
        /// </summary>
        public static void TrackTutorialStart()
        {
            UnityEngine.Debug.Log("[AnalyticsShim] Tutorial Start");
        }

        public static void TrackTutorialComplete()
        {
            UnityEngine.Debug.Log("[AnalyticsShim] Tutorial Complete");
        }

        /// <summary>
        /// Track purchase.
        /// </summary>
        public static void TrackPurchase(string productId, decimal price, string currency, bool success)
        {
            UnityEngine.Debug.Log($"[AnalyticsShim] Purchase: {productId} | {price} {currency} | Success: {success}");
        }

        private static string DictToString(Dictionary<string, object> dict)
        {
            var parts = new List<string>();
            foreach (var kvp in dict)
            {
                parts.Add($"{kvp.Key}={kvp.Value}");
            }
            return string.Join(", ", parts);
        }
    }
}
