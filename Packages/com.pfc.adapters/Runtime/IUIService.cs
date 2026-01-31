using System;
using PFC.Core;
using UnityEngine;

namespace PFC.Adapters
{
    /// <summary>
    /// Interface for UI service. Games can implement this to expose their
    /// existing UI manager to other PFC services.
    /// </summary>
    public interface IUIService : IService
    {
        /// <summary>Show a popup/dialog by ID.</summary>
        void ShowPopup(string id, object data = null);

        /// <summary>Hide a popup by ID.</summary>
        void HidePopup(string id);

        /// <summary>Hide all popups.</summary>
        void HideAllPopups();

        /// <summary>Show loading screen.</summary>
        void ShowLoading(string message = null);

        /// <summary>Hide loading screen.</summary>
        void HideLoading();

        /// <summary>Show a toast/notification message.</summary>
        void ShowToast(string message, float duration = 2f);

        /// <summary>Get safe area rect.</summary>
        Rect GetSafeArea();

        /// <summary>Fired when a popup is shown.</summary>
        event Action<string> OnPopupShown;

        /// <summary>Fired when a popup is hidden.</summary>
        event Action<string> OnPopupHidden;
    }

    /// <summary>
    /// Base adapter for existing UI managers.
    /// </summary>
    public abstract class UIServiceAdapter : IUIService
    {
        public virtual bool IsInitialized => true;

        public abstract void ShowPopup(string id, object data = null);
        public abstract void HidePopup(string id);
        public abstract void HideAllPopups();
        public abstract void ShowLoading(string message = null);
        public abstract void HideLoading();
        public abstract void ShowToast(string message, float duration = 2f);

        public virtual Rect GetSafeArea() => Screen.safeArea;

        public event Action<string> OnPopupShown;
        public event Action<string> OnPopupHidden;

        protected void RaisePopupShown(string id) => OnPopupShown?.Invoke(id);
        protected void RaisePopupHidden(string id) => OnPopupHidden?.Invoke(id);
    }
}
