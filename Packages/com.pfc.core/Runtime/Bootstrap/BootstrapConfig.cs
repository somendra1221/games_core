using UnityEngine;

namespace PFC.Core.Bootstrap
{
    /// <summary>
    /// Configuration for the PFC Bootstrap system.
    /// </summary>
    [CreateAssetMenu(fileName = "BootstrapConfig", menuName = "PFC/Bootstrap Config")]
    public class BootstrapConfig : ScriptableObject
    {
        [Header("Behavior")]
        [Tooltip("If true, bootstrap fails if any critical module fails. If false, continues with remaining modules.")]
        public bool FailOnCriticalModuleError = true;

        [Tooltip("If true, bootstrap fails if any optional module fails. If false, continues with remaining modules.")]
        public bool FailOnOptionalModuleError = false;

        [Header("Timeouts (seconds)")]
        [Tooltip("Maximum time to wait for all modules to initialize.")]
        public float GlobalTimeoutSeconds = 30f;

        [Tooltip("Time to wait for Config module.")]
        public float ConfigTimeoutSeconds = 5f;

        [Tooltip("Time to wait for UGS initialization.")]
        public float UGSTimeoutSeconds = 10f;

        [Tooltip("Time to wait for Analytics initialization.")]
        public float AnalyticsTimeoutSeconds = 5f;

        [Tooltip("Time to wait for Remote Config fetch.")]
        public float RemoteConfigTimeoutSeconds = 10f;

        [Tooltip("Time to wait for Ads initialization.")]
        public float AdsTimeoutSeconds = 15f;

        [Header("Auto-Initialization")]
        [Tooltip("If true, bootstrap starts automatically on game launch.")]
        public bool AutoInitialize = true;

        [Tooltip("Priority for determining which modules are critical (< this value = critical).")]
        public int CriticalPriorityThreshold = 50;

        /// <summary>
        /// Get timeout for a specific phase.
        /// </summary>
        public float GetTimeoutForPhase(BootstrapPhase phase)
        {
            return phase switch
            {
                BootstrapPhase.Config => ConfigTimeoutSeconds,
                BootstrapPhase.UGSCore => UGSTimeoutSeconds,
                BootstrapPhase.Analytics => AnalyticsTimeoutSeconds,
                BootstrapPhase.RemoteConfig => RemoteConfigTimeoutSeconds,
                BootstrapPhase.Ads => AdsTimeoutSeconds,
                _ => GlobalTimeoutSeconds
            };
        }

        /// <summary>
        /// Check if a module at this priority is considered critical.
        /// </summary>
        public bool IsCriticalPriority(int priority)
        {
            return priority < CriticalPriorityThreshold;
        }
    }
}
