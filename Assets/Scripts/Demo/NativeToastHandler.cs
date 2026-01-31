using UnityEngine;

namespace PFC.Demo
{
    /// <summary>
    /// Android native toast message handler.
    /// Uses Android Java interop to show native toast messages.
    /// </summary>
    public static class NativeToastHandler
    {
        /// <summary>
        /// Show a native toast message on Android.
        /// On other platforms, logs the message to console.
        /// </summary>
        /// <param name="message">The message to display</param>
        /// <param name="longDuration">True for long duration (3.5s), false for short (2s)</param>
        public static void ShowToast(string message, bool longDuration = false)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    AndroidJavaClass toastClass = new AndroidJavaClass("android.widget.Toast");
                    // Toast.LENGTH_LONG = 1, Toast.LENGTH_SHORT = 0
                    int duration = longDuration ? 1 : 0;

                    AndroidJavaObject toast = toastClass.CallStatic<AndroidJavaObject>(
                        "makeText",
                        activity,
                        message,
                        duration
                    );
                    toast.Call("show");
                }));
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"[NativeToast] Error showing toast: {e.Message}");
            }
#else
            UnityEngine.Debug.Log($"[Toast] {message}");
#endif
        }

        /// <summary>
        /// Show a short duration toast (2 seconds).
        /// </summary>
        public static void ShowShortToast(string message)
        {
            ShowToast(message, false);
        }

        /// <summary>
        /// Show a long duration toast (3.5 seconds).
        /// </summary>
        public static void ShowLongToast(string message)
        {
            ShowToast(message, true);
        }
    }
}
