using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Scripting;
using PFC.Core;

namespace PFC.Screenshot
{
    /// <summary>
    /// MonoBehaviour-based screenshot service with coroutine support.
    /// </summary>
    [Preserve]
    [Service(typeof(IScreenshotService))]
    public class ScreenshotService : MonoBehaviour, IScreenshotService
    {
        public bool IsInitialized { get; private set; }
        public string LastScreenshotPath { get; private set; }

        public event Action<Texture2D> OnScreenshotCaptured;

        private void Awake()
        {
            IsInitialized = true;
        }

        public Task<Texture2D> CaptureScreenshotAsync()
        {
            var tcs = new TaskCompletionSource<Texture2D>();

            StartCoroutine(CaptureCoroutineInternal((texture) =>
            {
                if (texture != null)
                {
                    OnScreenshotCaptured?.Invoke(texture);
                    tcs.SetResult(texture);
                }
                else
                {
                    tcs.SetException(new Exception("Screenshot capture failed."));
                }
            }));

            return tcs.Task;
        }

        public Task<string> CaptureAndSaveAsync(string filename = null)
        {
            var tcs = new TaskCompletionSource<string>();

            StartCoroutine(CaptureCoroutineInternal((texture) =>
            {
                try
                {
                    if (texture == null)
                    {
                        tcs.SetException(new Exception("Screenshot capture failed."));
                        return;
                    }

                    string path = ScreenshotCapture.SaveToFile(texture, filename);
                    LastScreenshotPath = path;
                    OnScreenshotCaptured?.Invoke(texture);
                    UnityEngine.Object.Destroy(texture);
                    tcs.SetResult(path);
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            }));

            return tcs.Task;
        }

        public Task<string> CaptureAndShareAsync(string shareText = null)
        {
            var tcs = new TaskCompletionSource<string>();

            StartCoroutine(CaptureCoroutineInternal((texture) =>
            {
                try
                {
                    if (texture == null)
                    {
                        tcs.SetException(new Exception("Screenshot capture failed."));
                        return;
                    }

                    string path = ScreenshotCapture.SaveToFile(texture, null);
                    LastScreenshotPath = path;
                    OnScreenshotCaptured?.Invoke(texture);
                    UnityEngine.Object.Destroy(texture);

                    // Try to share via ShareAssets (reflection to avoid hard dependency)
                    if (TryShareViaReflection(path))
                    {
                        UnityEngine.Debug.Log("[PFC.Screenshot] Shared via native share sheet.");
                    }
                    else
                    {
                        // Fallback: try NativeGallery via reflection, or just keep in persistentDataPath
                        if (!TrySaveToGalleryViaReflection(path))
                        {
                            UnityEngine.Debug.Log($"[PFC.Screenshot] Share not available. File saved to: {path}");
                        }
                    }

                    tcs.SetResult(path);
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            }));

            return tcs.Task;
        }

        private IEnumerator CaptureCoroutineInternal(Action<Texture2D> callback)
        {
            yield return ScreenshotCapture.CaptureCoroutine(callback);
        }

        /// <summary>
        /// Try to save to device gallery via NativeGallery using reflection.
        /// </summary>
        private static bool TrySaveToGalleryViaReflection(string filePath)
        {
            try
            {
                Type galleryType = null;
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    galleryType = assembly.GetType("NativeGallery");
                    if (galleryType != null) break;
                }

                if (galleryType == null) return false;

                // NativeGallery.SaveImageToGallery(string path, string album, string filename, callback)
                var saveMethod = galleryType.GetMethod("SaveImageToGallery", BindingFlags.Public | BindingFlags.Static,
                    null, new[] { typeof(string), typeof(string), typeof(string), typeof(Action<bool, string>) }, null);

                if (saveMethod != null)
                {
                    saveMethod.Invoke(null, new object[]
                    {
                        filePath, "Screenshots", System.IO.Path.GetFileName(filePath),
                        new Action<bool, string>((success, savePath) =>
                        {
                            if (success)
                                UnityEngine.Debug.Log($"[PFC.Screenshot] Saved to gallery: {savePath}");
                            else
                                UnityEngine.Debug.LogWarning("[PFC.Screenshot] Failed to save to gallery.");
                        })
                    });
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.Screenshot] Gallery save failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Try to share via Sych.ShareAssets using reflection to avoid hard dependency.
        /// Falls back to NativeGallery or file copy on failure.
        /// </summary>
        private static bool TryShareViaReflection(string filePath)
        {
            try
            {
                // Look for Sych.ShareAssets.Runtime.Share type
                Type shareType = null;
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (assembly.GetName().Name == "Sych.ShareAssets.Runtime")
                    {
                        shareType = assembly.GetType("Sych.ShareAssets.Runtime.Share");
                        break;
                    }
                }

                if (shareType == null)
                {
                    UnityEngine.Debug.Log("[PFC.Screenshot] ShareAssets not found — using fallback.");
                    return false;
                }

                // Use async version for cleaner flow: Share.ItemAsync(filePath)
                // But also support callback version: Share.Item(filePath, callback)
                var itemMethod = shareType.GetMethod("Item", BindingFlags.Public | BindingFlags.Static,
                    null, new[] { typeof(string), typeof(Action<bool>) }, null);

                if (itemMethod != null)
                {
                    itemMethod.Invoke(null, new object[]
                    {
                        filePath,
                        new Action<bool>(success =>
                        {
                            UnityEngine.Debug.Log($"[PFC.Screenshot] Share result: {(success ? "success" : "cancelled/failed")}");
                        })
                    });
                    return true;
                }

                UnityEngine.Debug.LogWarning("[PFC.Screenshot] Share.Item method not found.");
                return false;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[PFC.Screenshot] Reflection share failed: {ex.Message}");
                return false;
            }
        }
    }
}
