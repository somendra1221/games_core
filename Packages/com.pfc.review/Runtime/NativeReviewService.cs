using UnityEngine.Scripting;
using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

#if GOOGLE_PLAY_REVIEW
using Google.Play.Review;
#endif

namespace PFC.Review
{
    /// <summary>
    /// Native in-app review implementation.
    /// </summary>
    [Preserve]
    [Service(typeof(IReviewService))]
    public class NativeReviewService : IReviewService
    {
        public bool IsInitialized { get; private set; }

#if UNITY_ANDROID || UNITY_IOS
        public bool IsAvailable => true;
#else
        public bool IsAvailable => false;
#endif

        public int SessionCount => _data.SessionCount;
        public int HighestLevelCompleted => _data.HighestLevelCompleted;

        public event Action OnReviewRequested;
        public event Action<ReviewResult> OnReviewComplete;

        private ReviewData _data;
        private int _promptLevel;
        private int _promptSessionCount;
        private int _cooldownDays;

        private const string DataKey = "pfc_review_data";

        public NativeReviewService()
        {
            LoadData();
            LoadConfig();
            IsInitialized = true;
        }

        private void LoadData()
        {
            var json = PlayerPrefs.GetString(DataKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                _data = JsonUtility.FromJson<ReviewData>(json) ?? new ReviewData();
            }
            else
            {
                _data = new ReviewData();
            }
        }

        private void SaveData()
        {
            var json = JsonUtility.ToJson(_data);
            PlayerPrefs.SetString(DataKey, json);
            PlayerPrefs.Save();
        }

        private void LoadConfig()
        {
            // Default values
            _promptLevel = 10;
            _promptSessionCount = 5;
            _cooldownDays = 30;

#if PFC_HAS_CONFIG
            var config = PFC.Config.PFCGameConfig.Instance;
            if (config != null)
            {
                _promptLevel = config.ReviewPromptLevel;
                _promptSessionCount = config.ReviewPromptSessionCount;
                _cooldownDays = config.ReviewCooldownDays;
            }
#endif
        }

        public bool ShouldPromptReview()
        {
            if (!IsAvailable) return false;
            if (_data.HasReviewed) return false;

            // Check cooldown
            if (_data.LastReviewRequestTime > 0)
            {
                var daysSinceLastRequest = (DateTime.UtcNow - _data.LastReviewRequestDate).TotalDays;
                if (daysSinceLastRequest < _cooldownDays)
                {
                    return false;
                }
            }

            // Check conditions
            bool levelCondition = _data.HighestLevelCompleted >= _promptLevel;
            bool sessionCondition = _data.SessionCount >= _promptSessionCount;

            return levelCondition || sessionCondition;
        }

        public async Task<ReviewResult> RequestReviewAsync(bool force = false, CancellationToken cancellationToken = default)
        {
            if (!force && !ShouldPromptReview())
            {
                return ReviewResult.Failed("Conditions not met");
            }

            OnReviewRequested?.Invoke();

#if UNITY_ANDROID && GOOGLE_PLAY_REVIEW
            try
            {
                var reviewManager = new ReviewManager();
                var requestFlowOperation = reviewManager.RequestReviewFlow();

                while (!requestFlowOperation.IsDone)
                {
                    await Task.Yield();
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return ReviewResult.Failed("Cancelled");
                    }
                }

                if (requestFlowOperation.Error != ReviewErrorCode.NoError)
                {
                    return ReviewResult.Failed(requestFlowOperation.Error.ToString());
                }

                var playReviewInfo = requestFlowOperation.GetResult();
                var launchFlowOperation = reviewManager.LaunchReviewFlow(playReviewInfo);

                while (!launchFlowOperation.IsDone)
                {
                    await Task.Yield();
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return ReviewResult.Failed("Cancelled");
                    }
                }

                if (launchFlowOperation.Error != ReviewErrorCode.NoError)
                {
                    return ReviewResult.Failed(launchFlowOperation.Error.ToString());
                }

                RecordReviewRequest();
                var result = ReviewResult.Succeeded(true);
                OnReviewComplete?.Invoke(result);
                return result;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Review] Android review failed: {ex.Message}");
                return ReviewResult.Failed(ex.Message);
            }
#elif UNITY_IOS
            try
            {
                UnityEngine.iOS.Device.RequestStoreReview();
                RecordReviewRequest();
                var result = ReviewResult.Succeeded(true);
                OnReviewComplete?.Invoke(result);
                return await Task.FromResult(result);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[PFC.Review] iOS review failed: {ex.Message}");
                return ReviewResult.Failed(ex.Message);
            }
#else
            UnityEngine.Debug.Log("[PFC.Review] Review requested (not available on this platform).");
            RecordReviewRequest();
            var mockResult = ReviewResult.Succeeded(false);
            OnReviewComplete?.Invoke(mockResult);
            return await Task.FromResult(mockResult);
#endif
        }

        private void RecordReviewRequest()
        {
            _data.LastReviewRequestTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            _data.ReviewRequestCount++;
            SaveData();
        }

        public void OnLevelComplete(int levelNumber)
        {
            if (levelNumber > _data.HighestLevelCompleted)
            {
                _data.HighestLevelCompleted = levelNumber;
                SaveData();
            }
        }

        public void OnSessionStart()
        {
            _data.SessionCount++;
            SaveData();
        }

        public void Reset()
        {
            _data = new ReviewData();
            SaveData();
        }
    }
}
