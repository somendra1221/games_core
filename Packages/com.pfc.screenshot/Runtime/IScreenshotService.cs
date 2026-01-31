using System;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

namespace PFC.Screenshot
{
    /// <summary>
    /// Interface for screenshot capture and sharing.
    /// </summary>
    public interface IScreenshotService : IService
    {
        /// <summary>Capture a screenshot and return as Texture2D.</summary>
        Task<Texture2D> CaptureScreenshotAsync();

        /// <summary>Capture and save to file. Returns file path.</summary>
        Task<string> CaptureAndSaveAsync(string filename = null);

        /// <summary>Capture, save, and share via native share sheet. Returns file path.</summary>
        Task<string> CaptureAndShareAsync(string shareText = null);

        /// <summary>Path of the last captured screenshot.</summary>
        string LastScreenshotPath { get; }

        /// <summary>Fired when a screenshot is captured.</summary>
        event Action<Texture2D> OnScreenshotCaptured;
    }
}
