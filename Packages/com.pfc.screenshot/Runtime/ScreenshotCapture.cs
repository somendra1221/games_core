using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PFC.Screenshot
{
    /// <summary>
    /// Static utility for capturing screenshots.
    /// </summary>
    public static class ScreenshotCapture
    {
        /// <summary>
        /// Coroutine that waits for end of frame and captures screen pixels.
        /// </summary>
        public static IEnumerator CaptureCoroutine(Action<Texture2D> callback)
        {
            yield return new WaitForEndOfFrame();

            var texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            texture.Apply();

            callback?.Invoke(texture);
        }

        /// <summary>
        /// Save a Texture2D to a PNG file.
        /// </summary>
        /// <param name="texture">The texture to save.</param>
        /// <param name="filename">Filename (auto-generated with timestamp if null).</param>
        /// <returns>Full file path.</returns>
        public static string SaveToFile(Texture2D texture, string filename = null)
        {
            if (texture == null)
                throw new ArgumentNullException(nameof(texture));

            if (string.IsNullOrEmpty(filename))
                filename = $"screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png";

            if (!filename.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                filename += ".png";

            string path = Path.Combine(Application.persistentDataPath, filename);
            byte[] bytes = texture.EncodeToPNG();
            File.WriteAllBytes(path, bytes);

            UnityEngine.Debug.Log($"[PFC.Screenshot] Saved to: {path} ({bytes.Length} bytes)");
            return path;
        }

        /// <summary>
        /// Synchronous screenshot capture using ScreenCapture API.
        /// </summary>
        public static Texture2D CaptureImmediate()
        {
            return ScreenCapture.CaptureScreenshotAsTexture();
        }
    }
}
