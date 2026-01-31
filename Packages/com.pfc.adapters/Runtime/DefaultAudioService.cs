using System;
using UnityEngine.Scripting;
using PFC.Core;

namespace PFC.Adapters
{
    /// <summary>
    /// Default in-memory audio service. No actual audio playback — games should
    /// override this with their own audio manager via AudioServiceAdapter.
    /// </summary>
    [Preserve]
    [Service(typeof(IAudioService))]
    public class DefaultAudioService : IAudioService
    {
        public bool IsInitialized => true;

        private bool _isEnabled = true;
        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                _isEnabled = value;
                UnityEngine.Debug.Log($"[PFC.Adapters] Audio enabled: {value}");
            }
        }

        private bool _isMusicEnabled = true;
        public bool IsMusicEnabled
        {
            get => _isMusicEnabled;
            set
            {
                _isMusicEnabled = value;
                UnityEngine.Debug.Log($"[PFC.Adapters] Music enabled: {value}");
            }
        }

        private bool _isSFXEnabled = true;
        public bool IsSFXEnabled
        {
            get => _isSFXEnabled;
            set
            {
                _isSFXEnabled = value;
                UnityEngine.Debug.Log($"[PFC.Adapters] SFX enabled: {value}");
            }
        }

        private float _masterVolume = 1f;
        public float MasterVolume
        {
            get => _masterVolume;
            set => _masterVolume = UnityEngine.Mathf.Clamp01(value);
        }

        private float _musicVolume = 1f;
        public float MusicVolume
        {
            get => _musicVolume;
            set => _musicVolume = UnityEngine.Mathf.Clamp01(value);
        }

        private float _sfxVolume = 1f;
        public float SFXVolume
        {
            get => _sfxVolume;
            set => _sfxVolume = UnityEngine.Mathf.Clamp01(value);
        }

        public event Action<string> OnMusicChanged;

        public void PlaySFX(string id)
        {
            UnityEngine.Debug.Log($"[PFC.Adapters] PlaySFX: {id} (no-op default)");
        }

        public void PlayMusic(string id, bool loop = true)
        {
            UnityEngine.Debug.Log($"[PFC.Adapters] PlayMusic: {id}, loop={loop} (no-op default)");
            OnMusicChanged?.Invoke(id);
        }

        public void StopMusic()
        {
            UnityEngine.Debug.Log("[PFC.Adapters] StopMusic (no-op default)");
        }

        public void Pause()
        {
            UnityEngine.Debug.Log("[PFC.Adapters] Audio Pause (no-op default)");
        }

        public void Resume()
        {
            UnityEngine.Debug.Log("[PFC.Adapters] Audio Resume (no-op default)");
        }
    }
}
