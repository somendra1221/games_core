using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

#if PFC_UGS && UNITY_ANALYTICS
using Unity.Services.Analytics;
#endif

namespace PFC.Analytics
{
    /// <summary>
    /// UGS Analytics implementation of IAnalyticsService.
    /// </summary>
    [Service(typeof(IAnalyticsService))]
    public class UGSAnalyticsService : IAnalyticsService
    {
        public bool IsInitialized { get; private set; }
        public string UserId { get; private set; }

        public async Task<bool> InitializeAsync(CancellationToken cancellationToken = default)
        {
            if (IsInitialized) return true;

#if PFC_UGS && UNITY_ANALYTICS
            try
            {
                // Analytics is auto-initialized with UGS Core
                // Just need to start collection
                AnalyticsService.Instance.StartDataCollection();
                UserId = Unity.Services.Authentication.AuthenticationService.Instance.PlayerId;
                IsInitialized = true;
                Debug.Log("[PFC.Analytics] UGS Analytics initialized.");
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[PFC.Analytics] Failed to initialize: {ex.Message}");
                return false;
            }
#else
            IsInitialized = true;
            Debug.Log("[PFC.Analytics] Running in stub mode (UGS not available).");
            return await Task.FromResult(true);
#endif
        }

        public void TrackEvent(string eventName)
        {
            TrackEvent(eventName, null);
        }

        public void TrackEvent(string eventName, Dictionary<string, object> parameters)
        {
#if PFC_UGS && UNITY_ANALYTICS
            if (!IsInitialized) return;

            if (parameters == null || parameters.Count == 0)
            {
                AnalyticsService.Instance.CustomData(eventName, new Dictionary<string, object>());
            }
            else
            {
                AnalyticsService.Instance.CustomData(eventName, parameters);
            }
#else
            Debug.Log($"[PFC.Analytics] Event: {eventName}");
#endif
        }

        public void TrackLevelStart(int levelNumber, string levelName = null)
        {
            var parameters = new Dictionary<string, object>
            {
                { AnalyticsParams.LevelNumber, levelNumber }
            };
            if (!string.IsNullOrEmpty(levelName))
                parameters[AnalyticsParams.LevelName] = levelName;

            TrackEvent(AnalyticsEvents.LevelStart, parameters);
        }

        public void TrackLevelComplete(int levelNumber, int score = 0, float duration = 0)
        {
            TrackEvent(AnalyticsEvents.LevelComplete, new Dictionary<string, object>
            {
                { AnalyticsParams.LevelNumber, levelNumber },
                { AnalyticsParams.Score, score },
                { AnalyticsParams.Duration, duration },
                { AnalyticsParams.Success, true }
            });
        }

        public void TrackLevelFail(int levelNumber, string reason = null)
        {
            var parameters = new Dictionary<string, object>
            {
                { AnalyticsParams.LevelNumber, levelNumber },
                { AnalyticsParams.Success, false }
            };
            if (!string.IsNullOrEmpty(reason))
                parameters[AnalyticsParams.Reason] = reason;

            TrackEvent(AnalyticsEvents.LevelFail, parameters);
        }

        public void TrackTutorialStart()
        {
            TrackEvent(AnalyticsEvents.TutorialStart);
        }

        public void TrackTutorialStep(int step, string stepName = null)
        {
            var parameters = new Dictionary<string, object>
            {
                { AnalyticsParams.StepNumber, step }
            };
            if (!string.IsNullOrEmpty(stepName))
                parameters[AnalyticsParams.StepName] = stepName;

            TrackEvent(AnalyticsEvents.TutorialStep, parameters);
        }

        public void TrackTutorialComplete()
        {
            TrackEvent(AnalyticsEvents.TutorialComplete);
        }

        public void TrackTutorialSkip(int atStep)
        {
            TrackEvent(AnalyticsEvents.TutorialSkip, new Dictionary<string, object>
            {
                { AnalyticsParams.StepNumber, atStep }
            });
        }

        public void TrackPurchase(string productId, decimal price, string currency, bool success)
        {
            TrackEvent(AnalyticsEvents.Purchase, new Dictionary<string, object>
            {
                { AnalyticsParams.ProductId, productId },
                { AnalyticsParams.Price, (float)price },
                { AnalyticsParams.Currency, currency },
                { AnalyticsParams.Success, success }
            });
        }

        public void TrackCurrencyEarned(string currencyType, int amount, string source)
        {
            TrackEvent(AnalyticsEvents.VirtualCurrencyEarned, new Dictionary<string, object>
            {
                { AnalyticsParams.Currency, currencyType },
                { AnalyticsParams.Amount, amount },
                { "source", source }
            });
        }

        public void TrackCurrencySpent(string currencyType, int amount, string itemType, string itemId)
        {
            TrackEvent(AnalyticsEvents.VirtualCurrencySpent, new Dictionary<string, object>
            {
                { AnalyticsParams.Currency, currencyType },
                { AnalyticsParams.Amount, amount },
                { AnalyticsParams.ItemType, itemType },
                { AnalyticsParams.ItemId, itemId }
            });
        }

        public void TrackAdImpression(AdType type, string network, double revenue)
        {
            TrackEvent(AnalyticsEvents.AdImpression, new Dictionary<string, object>
            {
                { AnalyticsParams.AdType, type.ToString() },
                { AnalyticsParams.AdNetwork, network },
                { AnalyticsParams.AdRevenue, revenue }
            });
        }

        public void TrackAdClick(AdType type, string network)
        {
            TrackEvent(AnalyticsEvents.AdClick, new Dictionary<string, object>
            {
                { AnalyticsParams.AdType, type.ToString() },
                { AnalyticsParams.AdNetwork, network }
            });
        }

        public void TrackButtonClick(string buttonName, string screen = null)
        {
            var parameters = new Dictionary<string, object>
            {
                { AnalyticsParams.ButtonName, buttonName }
            };
            if (!string.IsNullOrEmpty(screen))
                parameters[AnalyticsParams.ScreenName] = screen;

            TrackEvent(AnalyticsEvents.ButtonClick, parameters);
        }

        public void TrackScreenView(string screenName)
        {
            TrackEvent(AnalyticsEvents.ScreenView, new Dictionary<string, object>
            {
                { AnalyticsParams.ScreenName, screenName }
            });
        }

        public void SetUserProperty(string key, string value)
        {
#if PFC_UGS && UNITY_ANALYTICS
            // UGS Analytics doesn't have direct user properties, use custom event
            TrackEvent("user_property_set", new Dictionary<string, object>
            {
                { "property_name", key },
                { "property_value", value }
            });
#endif
        }

        public void SetUserProperty(string key, int value) => SetUserProperty(key, value.ToString());
        public void SetUserProperty(string key, float value) => SetUserProperty(key, value.ToString());
        public void SetUserProperty(string key, bool value) => SetUserProperty(key, value.ToString());

        public void StartSession()
        {
            TrackEvent(AnalyticsEvents.SessionStart);
        }

        public void EndSession()
        {
            TrackEvent(AnalyticsEvents.SessionEnd);
        }

        public void Flush()
        {
#if PFC_UGS && UNITY_ANALYTICS
            AnalyticsService.Instance.Flush();
#endif
        }
    }
}
