using System;
using PFC.Core;

namespace PFC.Adapters
{
    /// <summary>
    /// Interface for audio service. Games can implement this to expose their
    /// existing audio manager to other PFC services.
    /// </summary>
    public interface IAudioService : IService
    {
        /// <summary>Whether audio is currently enabled.</summary>
        bool IsEnabled { get; set; }

        /// <summary>Whether music is currently enabled.</summary>
        bool IsMusicEnabled { get; set; }

        /// <summary>Whether sound effects are currently enabled.</summary>
        bool IsSFXEnabled { get; set; }

        /// <summary>Master volume (0-1).</summary>
        float MasterVolume { get; set; }

        /// <summary>Music volume (0-1).</summary>
        float MusicVolume { get; set; }

        /// <summary>Sound effects volume (0-1).</summary>
        float SFXVolume { get; set; }

        /// <summary>Play a sound effect by ID.</summary>
        void PlaySFX(string id);

        /// <summary>Play background music by ID.</summary>
        void PlayMusic(string id, bool loop = true);

        /// <summary>Stop current background music.</summary>
        void StopMusic();

        /// <summary>Pause all audio.</summary>
        void Pause();

        /// <summary>Resume all audio.</summary>
        void Resume();

        /// <summary>Fired when music changes.</summary>
        event Action<string> OnMusicChanged;
    }

    /// <summary>
    /// Base adapter for existing audio managers. Inherit from this and
    /// implement the abstract methods to bridge your audio system.
    /// </summary>
    public abstract class AudioServiceAdapter : IAudioService
    {
        public virtual bool IsInitialized => true;

        public abstract bool IsEnabled { get; set; }
        public abstract bool IsMusicEnabled { get; set; }
        public abstract bool IsSFXEnabled { get; set; }
        public abstract float MasterVolume { get; set; }
        public abstract float MusicVolume { get; set; }
        public abstract float SFXVolume { get; set; }

        public abstract void PlaySFX(string id);
        public abstract void PlayMusic(string id, bool loop = true);
        public abstract void StopMusic();
        public abstract void Pause();
        public abstract void Resume();

        public event Action<string> OnMusicChanged;

        protected void RaiseMusicChanged(string musicId)
        {
            OnMusicChanged?.Invoke(musicId);
        }
    }
}
