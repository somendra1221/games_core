using System;
using UnityEngine;
using UnityEngine.Scripting;
using PFC.Core;

namespace PFC.Adapters
{
    /// <summary>
    /// Default UI service that logs all requests. Games should override this
    /// with their own UI manager via UIServiceAdapter.
    /// </summary>
    [Preserve]
    [Service(typeof(IUIService))]
    public class DefaultUIService : IUIService
    {
        public bool IsInitialized => true;

        public event Action<string> OnPopupShown;
        public event Action<string> OnPopupHidden;

        public void ShowPopup(string id, object data = null)
        {
            UnityEngine.Debug.Log($"[PFC.Adapters] ShowPopup: {id} (no-op default)");
            OnPopupShown?.Invoke(id);
        }

        public void HidePopup(string id)
        {
            UnityEngine.Debug.Log($"[PFC.Adapters] HidePopup: {id} (no-op default)");
            OnPopupHidden?.Invoke(id);
        }

        public void HideAllPopups()
        {
            UnityEngine.Debug.Log("[PFC.Adapters] HideAllPopups (no-op default)");
        }

        public void ShowLoading(string message = null)
        {
            UnityEngine.Debug.Log($"[PFC.Adapters] ShowLoading: {message ?? "(no message)"} (no-op default)");
        }

        public void HideLoading()
        {
            UnityEngine.Debug.Log("[PFC.Adapters] HideLoading (no-op default)");
        }

        public void ShowToast(string message, float duration = 2f)
        {
            UnityEngine.Debug.Log($"[PFC.Adapters] ShowToast: \"{message}\" ({duration}s) (no-op default)");
        }

        public Rect GetSafeArea()
        {
            return Screen.safeArea;
        }
    }
}
