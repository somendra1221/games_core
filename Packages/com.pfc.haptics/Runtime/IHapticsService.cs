using PFC.Core;

namespace PFC.Haptics
{
    /// <summary>
    /// Interface for haptic feedback service.
    /// </summary>
    public interface IHapticsService : IService
    {
        /// <summary>Whether haptics are supported on this device.</summary>
        bool IsSupported { get; }

        /// <summary>Whether haptics are enabled by user preference.</summary>
        bool IsEnabled { get; set; }

        /// <summary>Play a predefined haptic feedback.</summary>
        void Play(HapticType type);

        /// <summary>Play a custom haptic pattern.</summary>
        void PlayPattern(HapticPattern pattern);

        /// <summary>Vibrate for a specified duration (Android fallback).</summary>
        void Vibrate(int milliseconds);
    }

    /// <summary>
    /// Predefined haptic feedback types.
    /// </summary>
    public enum HapticType
    {
        /// <summary>Light impact feedback.</summary>
        Light,

        /// <summary>Medium impact feedback.</summary>
        Medium,

        /// <summary>Heavy impact feedback.</summary>
        Heavy,

        /// <summary>Soft tap feedback.</summary>
        Soft,

        /// <summary>Rigid tap feedback.</summary>
        Rigid,

        /// <summary>Success notification feedback.</summary>
        Success,

        /// <summary>Warning notification feedback.</summary>
        Warning,

        /// <summary>Error notification feedback.</summary>
        Error,

        /// <summary>Selection changed feedback.</summary>
        Selection
    }

    /// <summary>
    /// Custom haptic pattern.
    /// </summary>
    public class HapticPattern
    {
        /// <summary>Array of vibration durations in milliseconds.</summary>
        public int[] Durations { get; set; }

        /// <summary>Array of amplitudes (0-255). Same length as Durations.</summary>
        public int[] Amplitudes { get; set; }

        /// <summary>Whether to repeat the pattern.</summary>
        public bool Repeat { get; set; }

        public static HapticPattern Create(int[] durations, int[] amplitudes, bool repeat = false)
        {
            return new HapticPattern
            {
                Durations = durations,
                Amplitudes = amplitudes,
                Repeat = repeat
            };
        }

        /// <summary>Simple buzz pattern.</summary>
        public static HapticPattern Buzz => Create(
            new[] { 0, 50 },
            new[] { 0, 128 }
        );

        /// <summary>Double tap pattern.</summary>
        public static HapticPattern DoubleTap => Create(
            new[] { 0, 30, 50, 30 },
            new[] { 0, 200, 0, 200 }
        );

        /// <summary>Triple tap pattern.</summary>
        public static HapticPattern TripleTap => Create(
            new[] { 0, 30, 50, 30, 50, 30 },
            new[] { 0, 180, 0, 180, 0, 180 }
        );
    }
}
