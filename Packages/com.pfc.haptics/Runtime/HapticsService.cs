using UnityEngine.Scripting;
using PFC.Core;
using UnityEngine;

#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PFC.Haptics
{
    /// <summary>
    /// Haptic feedback service for iOS and Android.
    /// </summary>
    [Preserve]
    [Service(typeof(IHapticsService))]
    public class HapticsService : IHapticsService
    {
        public bool IsInitialized { get; private set; }

        public bool IsSupported
        {
            get
            {
#if UNITY_IOS || UNITY_ANDROID
                return true;
#else
                return false;
#endif
            }
        }

        private bool _isEnabled = true;
        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                _isEnabled = value;
                PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        private const string EnabledKey = "pfc_haptics_enabled";

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _vibrator;
        private AndroidJavaClass _vibrationEffectClass;
        private bool _hasAmplitudeControl;
#endif

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void _PFCHaptics_PlayImpact(int style);

        [DllImport("__Internal")]
        private static extern void _PFCHaptics_PlayNotification(int type);

        [DllImport("__Internal")]
        private static extern void _PFCHaptics_PlaySelection();
#endif

        public HapticsService()
        {
            _isEnabled = PlayerPrefs.GetInt(EnabledKey, 1) == 1;
            InitializePlatform();
            IsInitialized = true;
        }

        private void InitializePlatform()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");

                // Check for amplitude control (Android 8.0+)
                if (AndroidVersion >= 26)
                {
                    _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    _hasAmplitudeControl = _vibrator?.Call<bool>("hasAmplitudeControl") ?? false;
                }
            }
            catch (System.Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.Haptics] Failed to initialize Android vibrator: {ex.Message}");
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static int AndroidVersion
        {
            get
            {
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                return version.GetStatic<int>("SDK_INT");
            }
        }
#endif

        public void Play(HapticType type)
        {
            if (!IsSupported || !IsEnabled) return;

#if UNITY_IOS && !UNITY_EDITOR
            PlayiOS(type);
#elif UNITY_ANDROID && !UNITY_EDITOR
            PlayAndroid(type);
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        private void PlayiOS(HapticType type)
        {
            switch (type)
            {
                case HapticType.Light:
                    _PFCHaptics_PlayImpact(0); // UIImpactFeedbackStyleLight
                    break;
                case HapticType.Medium:
                    _PFCHaptics_PlayImpact(1); // UIImpactFeedbackStyleMedium
                    break;
                case HapticType.Heavy:
                    _PFCHaptics_PlayImpact(2); // UIImpactFeedbackStyleHeavy
                    break;
                case HapticType.Soft:
                    _PFCHaptics_PlayImpact(3); // UIImpactFeedbackStyleSoft
                    break;
                case HapticType.Rigid:
                    _PFCHaptics_PlayImpact(4); // UIImpactFeedbackStyleRigid
                    break;
                case HapticType.Success:
                    _PFCHaptics_PlayNotification(0); // UINotificationFeedbackTypeSuccess
                    break;
                case HapticType.Warning:
                    _PFCHaptics_PlayNotification(1); // UINotificationFeedbackTypeWarning
                    break;
                case HapticType.Error:
                    _PFCHaptics_PlayNotification(2); // UINotificationFeedbackTypeError
                    break;
                case HapticType.Selection:
                    _PFCHaptics_PlaySelection();
                    break;
            }
        }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private void PlayAndroid(HapticType type)
        {
            int duration = type switch
            {
                HapticType.Light => 10,
                HapticType.Medium => 20,
                HapticType.Heavy => 30,
                HapticType.Soft => 5,
                HapticType.Rigid => 25,
                HapticType.Success => 15,
                HapticType.Warning => 25,
                HapticType.Error => 40,
                HapticType.Selection => 8,
                _ => 15
            };

            int amplitude = type switch
            {
                HapticType.Light => 50,
                HapticType.Medium => 128,
                HapticType.Heavy => 255,
                HapticType.Soft => 30,
                HapticType.Rigid => 200,
                HapticType.Success => 100,
                HapticType.Warning => 150,
                HapticType.Error => 255,
                HapticType.Selection => 60,
                _ => 128
            };

            VibrateAndroid(duration, amplitude);
        }

        private void VibrateAndroid(int duration, int amplitude)
        {
            if (_vibrator == null) return;

            try
            {
                if (AndroidVersion >= 26 && _hasAmplitudeControl)
                {
                    using var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>(
                        "createOneShot", (long)duration, amplitude);
                    _vibrator.Call("vibrate", effect);
                }
                else
                {
                    _vibrator.Call("vibrate", (long)duration);
                }
            }
            catch (System.Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.Haptics] Vibration failed: {ex.Message}");
            }
        }
#endif

        public void PlayPattern(HapticPattern pattern)
        {
            if (!IsSupported || !IsEnabled || pattern == null) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            PlayPatternAndroid(pattern);
#elif UNITY_IOS && !UNITY_EDITOR
            // iOS doesn't support custom patterns via public API, play medium as fallback
            _PFCHaptics_PlayImpact(1);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void PlayPatternAndroid(HapticPattern pattern)
        {
            if (_vibrator == null || pattern.Durations == null) return;

            try
            {
                var durations = new long[pattern.Durations.Length];
                for (int i = 0; i < pattern.Durations.Length; i++)
                {
                    durations[i] = pattern.Durations[i];
                }

                if (AndroidVersion >= 26 && _hasAmplitudeControl && pattern.Amplitudes != null)
                {
                    using var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>(
                        "createWaveform", durations, pattern.Amplitudes, pattern.Repeat ? 0 : -1);
                    _vibrator.Call("vibrate", effect);
                }
                else
                {
                    _vibrator.Call("vibrate", durations, pattern.Repeat ? 0 : -1);
                }
            }
            catch (System.Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.Haptics] Pattern vibration failed: {ex.Message}");
            }
        }
#endif

        public void Vibrate(int milliseconds)
        {
            if (!IsSupported || !IsEnabled) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            VibrateAndroid(milliseconds, 128);
#elif UNITY_IOS && !UNITY_EDITOR
            // iOS doesn't support duration-based vibration, play medium
            _PFCHaptics_PlayImpact(1);
#endif
        }
    }
}
