using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using PFC.Core;

// Define these scripting symbols in Player Settings if you have the plugins installed:
// NATIVE_GALLERY - for NativeGallery plugin (https://github.com/yasirkula/UnityNativeGallery)
// NATIVE_CAMERA - for NativeCamera plugin (https://github.com/yasirkula/UnityNativeCamera)
// IMAGE_CROPPER - for ImageCropper plugin (https://github.com/nicloay/UnityImageCropper)

namespace PFC.Demo
{
    /// <summary>
    /// Handles profile image operations: gallery, camera, cropping, and cloud save.
    /// Requires NativeGallery, NativeCamera, and ImageCropper plugins (optional).
    /// Add NATIVE_GALLERY, NATIVE_CAMERA, IMAGE_CROPPER scripting defines if plugins are installed.
    /// Package-agnostic: uses reflection to call cloud save without compile-time dependencies.
    /// </summary>
    public class ProfileImageHandler : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private RawImage _profileImagePreview;
        [SerializeField] private Text _statusText;
        [SerializeField] private Button _pickFromGalleryButton;
        [SerializeField] private Button _takePhotoButton;
        [SerializeField] private Button _cropImageButton;
        [SerializeField] private Button _saveToCloudButton;
        [SerializeField] private Button _loadFromCloudButton;
        [SerializeField] private Button _clearImageButton;

        [Header("Settings")]
        [SerializeField] private int _maxImageSize = 512;

        private Texture2D _currentImage;
        private const string ProfileImageKey = "user_profile_image";

        public static ProfileImageHandler Instance { get; private set; }

        public Texture2D CurrentImage => _currentImage;
        public bool HasImage => _currentImage != null;

        private void Awake()
        {
            Instance = this;
            SetupButtons();
            DemoLogPanel.Instance?.LogInfo("[ProfileImageHandler] Initialized");
        }

        private void OnEnable()
        {
            // Ensure singleton is set even if Awake order differs
            if (Instance == null)
                Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            // Clean up texture
            if (_currentImage != null)
            {
                Destroy(_currentImage);
                _currentImage = null;
            }
        }

        private void SetupButtons()
        {
            if (_pickFromGalleryButton != null)
                _pickFromGalleryButton.onClick.AddListener(PickImageFromGallery);

            if (_takePhotoButton != null)
                _takePhotoButton.onClick.AddListener(TakePhotoWithCamera);

            if (_cropImageButton != null)
                _cropImageButton.onClick.AddListener(CropImage);

            if (_saveToCloudButton != null)
                _saveToCloudButton.onClick.AddListener(() => SaveProfileImageToCloud());

            if (_loadFromCloudButton != null)
                _loadFromCloudButton.onClick.AddListener(() => LoadProfileImageFromCloud());

            if (_clearImageButton != null)
                _clearImageButton.onClick.AddListener(ClearImage);
        }

        /// <summary>
        /// Pick an image from the device gallery using NativeGallery plugin.
        /// Requires NATIVE_GALLERY scripting define.
        /// In Editor, falls back to file dialog.
        /// </summary>
        public void PickImageFromGallery()
        {
#if UNITY_EDITOR
            PickImageInEditor();
#elif NATIVE_GALLERY
            SetStatus("Opening gallery...");

            NativeGallery.GetImageFromGallery((path) =>
            {
                if (!string.IsNullOrEmpty(path))
                {
                    LoadImageFromPath(path);
                }
                else
                {
                    SetStatus("Gallery cancelled");
                }
            }, "Select Profile Image", "image/*");
#else
            SetStatus("NativeGallery not available");
            DemoLogPanel.Instance?.LogWarning("NativeGallery plugin not installed. Add NATIVE_GALLERY scripting define if installed.");
#endif
        }

#if UNITY_EDITOR
        private void PickImageInEditor()
        {
            string path = UnityEditor.EditorUtility.OpenFilePanel("Select Profile Image", "", "png,jpg,jpeg");
            if (!string.IsNullOrEmpty(path))
            {
                try
                {
                    byte[] fileData = System.IO.File.ReadAllBytes(path);
                    Texture2D texture = new Texture2D(2, 2);
                    if (texture.LoadImage(fileData))
                    {
                        // Resize if needed
                        if (texture.width > _maxImageSize || texture.height > _maxImageSize)
                        {
                            float scale = Mathf.Min((float)_maxImageSize / texture.width, (float)_maxImageSize / texture.height);
                            int newW = Mathf.RoundToInt(texture.width * scale);
                            int newH = Mathf.RoundToInt(texture.height * scale);
                            RenderTexture rt = RenderTexture.GetTemporary(newW, newH);
                            Graphics.Blit(texture, rt);
                            RenderTexture previous = RenderTexture.active;
                            RenderTexture.active = rt;
                            Texture2D resized = new Texture2D(newW, newH);
                            resized.ReadPixels(new Rect(0, 0, newW, newH), 0, 0);
                            resized.Apply();
                            RenderTexture.active = previous;
                            RenderTexture.ReleaseTemporary(rt);
                            Destroy(texture);
                            texture = resized;
                        }
                        SetCurrentImage(texture);
                        SetStatus("Image loaded (Editor)");
                        DemoLogPanel.Instance?.LogSuccess($"Image loaded: {texture.width}x{texture.height}");
                    }
                    else
                    {
                        SetStatus("Failed to load image");
                        DemoLogPanel.Instance?.LogError("Failed to decode image file");
                    }
                }
                catch (Exception e)
                {
                    SetStatus($"Error: {e.Message}");
                    DemoLogPanel.Instance?.LogError($"Error loading image: {e.Message}");
                }
            }
            else
            {
                SetStatus("Gallery cancelled");
            }
        }
#endif

        /// <summary>
        /// Take a photo with the device camera using NativeCamera plugin.
        /// Requires NATIVE_CAMERA scripting define.
        /// In Editor, falls back to file dialog (same as gallery).
        /// </summary>
        public void TakePhotoWithCamera()
        {
#if UNITY_EDITOR
            SetStatus("Camera not available in Editor, opening file picker...");
            PickImageInEditor();
#elif NATIVE_CAMERA
            SetStatus("Opening camera...");

            NativeCamera.TakePicture((path) =>
            {
                if (!string.IsNullOrEmpty(path))
                {
                    LoadImageFromPath(path);
                }
                else
                {
                    SetStatus("Camera cancelled");
                }
            }, _maxImageSize);
#else
            SetStatus("NativeCamera not available");
            DemoLogPanel.Instance?.LogWarning("NativeCamera plugin not installed. Add NATIVE_CAMERA scripting define if installed.");
#endif
        }

        private void LoadImageFromPath(string path)
        {
            try
            {
#if NATIVE_GALLERY
                Texture2D texture = NativeGallery.LoadImageAtPath(path, _maxImageSize);
                if (texture != null)
                {
                    SetCurrentImage(texture);
                    SetStatus("Image loaded");
                    DemoLogPanel.Instance?.LogSuccess($"Image loaded: {texture.width}x{texture.height}");
                }
                else
                {
                    SetStatus("Failed to load image");
                    DemoLogPanel.Instance?.LogError("Failed to load image from path");
                }
#else
                SetStatus("Cannot load image - NativeGallery not available");
#endif
            }
            catch (Exception e)
            {
                SetStatus($"Error: {e.Message}");
                DemoLogPanel.Instance?.LogError($"Error loading image: {e.Message}");
            }
        }

        /// <summary>
        /// Crop the current image using ImageCropper plugin.
        /// Requires IMAGE_CROPPER scripting define.
        /// </summary>
        public void CropImage()
        {
            if (_currentImage == null)
            {
                SetStatus("No image to crop");
                DemoLogPanel.Instance?.LogWarning("No image to crop. Pick or take a photo first.");
                return;
            }

#if IMAGE_CROPPER
            SetStatus("Opening cropper...");

            try
            {
                ImageCropper.Instance.Show(_currentImage, (bool result, Texture originalImage, Texture2D croppedImage) =>
                {
                    if (result && croppedImage != null)
                    {
                        SetCurrentImage(croppedImage);
                        SetStatus("Image cropped");
                        DemoLogPanel.Instance?.LogSuccess($"Image cropped: {croppedImage.width}x{croppedImage.height}");
                    }
                    else
                    {
                        SetStatus("Crop cancelled");
                    }
                },
                settings: new ImageCropper.Settings()
                {
                    ovalSelection = true,  // Circular crop for profile image
                    autoZoomEnabled = true,
                    selectionMinAspectRatio = 1f,
                    selectionMaxAspectRatio = 1f  // Square/circular selection
                },
                croppedImageResizePolicy: (ref int width, ref int height) =>
                {
                    // Resize to max size while maintaining aspect ratio
                    if (width > _maxImageSize || height > _maxImageSize)
                    {
                        float scale = Mathf.Min((float)_maxImageSize / width, (float)_maxImageSize / height);
                        width = Mathf.RoundToInt(width * scale);
                        height = Mathf.RoundToInt(height * scale);
                    }
                });
            }
            catch (Exception e)
            {
                SetStatus($"Cropper error: {e.Message}");
                DemoLogPanel.Instance?.LogError($"ImageCropper error: {e.Message}");
            }
#else
            SetStatus("ImageCropper not available");
            DemoLogPanel.Instance?.LogWarning("ImageCropper plugin not installed. Add IMAGE_CROPPER scripting define if installed.");
#endif
        }

        /// <summary>
        /// Save the current profile image to cloud as base64.
        /// Uses reflection to call cloud save service without compile-time dependency.
        /// </summary>
        public async void SaveProfileImageToCloud()
        {
            if (_currentImage == null)
            {
                SetStatus("No image to save");
                DemoLogPanel.Instance?.LogWarning("No image to save. Pick or take a photo first.");
                return;
            }

            SetStatus("Saving to cloud...");

            try
            {
                byte[] imageBytes = _currentImage.EncodeToPNG();
                string base64 = Convert.ToBase64String(imageBytes);

                DemoLogPanel.Instance?.LogInfo($"Image size: {imageBytes.Length / 1024}KB (base64: {base64.Length / 1024}KB)");

                var cloudSaveService = FindCloudSaveService();
                if (cloudSaveService != null)
                {
                    // Use reflection to call SaveAsync<string>(key, data)
                    var method = cloudSaveService.GetType().GetMethod("SaveAsync");
                    if (method != null)
                    {
                        var genericMethod = method.MakeGenericMethod(typeof(string));
                        var task = genericMethod.Invoke(cloudSaveService, new object[] { ProfileImageKey, base64 }) as Task;
                        if (task != null)
                        {
                            await task;
                            // Try to get result.Success from the task result
                            var resultProp = task.GetType().GetProperty("Result");
                            if (resultProp != null)
                            {
                                var result = resultProp.GetValue(task);
                                var successProp = result?.GetType().GetProperty("Success");
                                bool success = successProp != null && (bool)successProp.GetValue(result);
                                if (success)
                                {
                                    SetStatus("Image saved to cloud!");
                                    DemoLogPanel.Instance?.LogSuccess("Profile image saved to cloud successfully");
                                }
                                else
                                {
                                    var errorProp = result?.GetType().GetProperty("Error");
                                    string error = errorProp?.GetValue(result)?.ToString() ?? "Unknown error";
                                    SetStatus($"Save failed: {error}");
                                    DemoLogPanel.Instance?.LogError($"Cloud save failed: {error}");
                                }
                            }
                        }
                    }
                }
                else
                {
                    SetStatus("Cloud save not available");
                    DemoLogPanel.Instance?.LogError("Cloud Save service not registered");
                }
            }
            catch (Exception e)
            {
                SetStatus($"Error: {e.Message}");
                DemoLogPanel.Instance?.LogError($"Error saving image: {e.Message}");
            }
        }

        /// <summary>
        /// Load the profile image from cloud.
        /// Uses reflection to call cloud save service without compile-time dependency.
        /// </summary>
        public async void LoadProfileImageFromCloud()
        {
            SetStatus("Loading from cloud...");

            try
            {
                var cloudSaveService = FindCloudSaveService();
                if (cloudSaveService != null)
                {
                    // Use reflection to call LoadAsync<string>(key)
                    var method = cloudSaveService.GetType().GetMethod("LoadAsync");
                    if (method != null)
                    {
                        var genericMethod = method.MakeGenericMethod(typeof(string));
                        var task = genericMethod.Invoke(cloudSaveService, new object[] { ProfileImageKey }) as Task;
                        if (task != null)
                        {
                            await task;
                            // Get result from task
                            var resultProp = task.GetType().GetProperty("Result");
                            if (resultProp != null)
                            {
                                var result = resultProp.GetValue(task);
                                var successProp = result?.GetType().GetProperty("Success");
                                var dataProp = result?.GetType().GetProperty("Data");

                                bool success = successProp != null && (bool)successProp.GetValue(result);
                                string data = dataProp?.GetValue(result) as string;

                                if (success && !string.IsNullOrEmpty(data))
                                {
                                    byte[] imageBytes = Convert.FromBase64String(data);
                                    Texture2D texture = new Texture2D(2, 2);
                                    if (texture.LoadImage(imageBytes))
                                    {
                                        SetCurrentImage(texture);
                                        SetStatus("Image loaded from cloud!");
                                        DemoLogPanel.Instance?.LogSuccess($"Profile image loaded: {texture.width}x{texture.height}");
                                    }
                                    else
                                    {
                                        SetStatus("Failed to decode image");
                                        DemoLogPanel.Instance?.LogError("Failed to decode image data");
                                    }
                                }
                                else
                                {
                                    SetStatus("No profile image found");
                                    DemoLogPanel.Instance?.LogInfo("No profile image found in cloud");
                                }
                            }
                        }
                    }
                }
                else
                {
                    SetStatus("Cloud save not available");
                    DemoLogPanel.Instance?.LogError("Cloud Save service not registered");
                }
            }
            catch (Exception e)
            {
                SetStatus($"Error: {e.Message}");
                DemoLogPanel.Instance?.LogError($"Error loading image: {e.Message}");
            }
        }

        /// <summary>
        /// Clear the current image.
        /// </summary>
        public void ClearImage()
        {
            if (_currentImage != null)
            {
                Destroy(_currentImage);
                _currentImage = null;
            }

            if (_profileImagePreview != null)
            {
                _profileImagePreview.texture = null;
            }

            SetStatus("Image cleared");
            DemoLogPanel.Instance?.LogInfo("Profile image cleared");
        }

        /// <summary>
        /// Get the current image as base64 string.
        /// </summary>
        public string GetImageAsBase64()
        {
            if (_currentImage == null) return "";

            byte[] imageBytes = _currentImage.EncodeToPNG();
            return Convert.ToBase64String(imageBytes);
        }

        /// <summary>
        /// Set the current image from base64 string.
        /// </summary>
        public void SetImageFromBase64(string base64)
        {
            if (string.IsNullOrEmpty(base64)) return;

            try
            {
                byte[] imageBytes = Convert.FromBase64String(base64);
                Texture2D texture = new Texture2D(2, 2);
                if (texture.LoadImage(imageBytes))
                {
                    SetCurrentImage(texture);
                }
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError($"[ProfileImageHandler] Error setting image from base64: {e.Message}");
            }
        }

        private void SetCurrentImage(Texture2D texture)
        {
            // Ensure texture is readable (required for EncodeToPNG, GetPixels, etc.)
            Texture2D readable = EnsureReadable(texture);

            // Clean up old texture
            if (_currentImage != null && _currentImage != readable)
            {
                Destroy(_currentImage);
            }

            _currentImage = readable;

            if (_profileImagePreview != null)
            {
                _profileImagePreview.texture = readable;
            }
        }

        /// <summary>
        /// Returns a readable copy of the texture if it isn't already readable.
        /// NativeGallery/NativeCamera return non-readable textures that can't be encoded.
        /// </summary>
        private Texture2D EnsureReadable(Texture2D source)
        {
            if (source == null) return null;

            // Already readable — no copy needed
            try
            {
                source.GetPixel(0, 0);
                return source;
            }
            catch
            {
                // Not readable — copy via RenderTexture
            }

            RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;

            Graphics.Blit(source, rt);
            RenderTexture.active = rt;

            Texture2D readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            readable.Apply();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            // Destroy the non-readable original
            Destroy(source);

            return readable;
        }

        private void SetStatus(string status)
        {
            if (_statusText != null)
            {
                _statusText.text = status;
            }
        }

        /// <summary>
        /// Find the cloud save service using reflection.
        /// Returns null if not registered.
        /// </summary>
        private IService FindCloudSaveService()
        {
            foreach (var service in ServiceLocator.GetAllServices().Values)
            {
                var type = service.GetType();
                // Check if the type or any of its interfaces contains "CloudSave"
                if (type.Name.Contains("CloudSave") ||
                    type.GetInterfaces().Any(i => i.Name.Contains("CloudSave")))
                {
                    return service;
                }
            }
            return null;
        }
    }
}
