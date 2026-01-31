using System.Threading.Tasks;
using PFC.Core;
using PFC.Save;
using UnityEngine;

namespace PFC.Migration.Shims
{
    /// <summary>
    /// Static shim for legacy save code.
    /// Provides synchronous-style API while using the new async save provider.
    /// </summary>
    public static class SaveShim
    {
        private static ISaveProvider Provider => ServiceLocator.Get<ISaveProvider>();

        /// <summary>
        /// Save an integer value.
        /// </summary>
        public static void SaveInt(string key, int value)
        {
            var wrapper = new IntWrapper { Value = value };
            _ = Provider?.SaveAsync(key, wrapper);
        }

        /// <summary>
        /// Load an integer value.
        /// </summary>
        public static int LoadInt(string key, int defaultValue = 0)
        {
            var result = Provider?.LoadAsync<IntWrapper>(key).GetAwaiter().GetResult();
            return result?.Success == true ? result.Value.Data.Value : defaultValue;
        }

        /// <summary>
        /// Save a float value.
        /// </summary>
        public static void SaveFloat(string key, float value)
        {
            var wrapper = new FloatWrapper { Value = value };
            _ = Provider?.SaveAsync(key, wrapper);
        }

        /// <summary>
        /// Load a float value.
        /// </summary>
        public static float LoadFloat(string key, float defaultValue = 0f)
        {
            var result = Provider?.LoadAsync<FloatWrapper>(key).GetAwaiter().GetResult();
            return result?.Success == true ? result.Value.Data.Value : defaultValue;
        }

        /// <summary>
        /// Save a string value.
        /// </summary>
        public static void SaveString(string key, string value)
        {
            var wrapper = new StringWrapper { Value = value };
            _ = Provider?.SaveAsync(key, wrapper);
        }

        /// <summary>
        /// Load a string value.
        /// </summary>
        public static string LoadString(string key, string defaultValue = "")
        {
            var result = Provider?.LoadAsync<StringWrapper>(key).GetAwaiter().GetResult();
            return result?.Success == true ? result.Value.Data.Value : defaultValue;
        }

        /// <summary>
        /// Save a bool value.
        /// </summary>
        public static void SaveBool(string key, bool value)
        {
            var wrapper = new BoolWrapper { Value = value };
            _ = Provider?.SaveAsync(key, wrapper);
        }

        /// <summary>
        /// Load a bool value.
        /// </summary>
        public static bool LoadBool(string key, bool defaultValue = false)
        {
            var result = Provider?.LoadAsync<BoolWrapper>(key).GetAwaiter().GetResult();
            return result?.Success == true ? result.Value.Data.Value : defaultValue;
        }

        /// <summary>
        /// Save an object as JSON.
        /// </summary>
        public static void SaveObject<T>(string key, T obj) where T : class
        {
            _ = Provider?.SaveAsync(key, obj);
        }

        /// <summary>
        /// Load an object from JSON.
        /// </summary>
        public static T LoadObject<T>(string key, T defaultValue = default) where T : class, new()
        {
            var result = Provider?.LoadAsync<T>(key).GetAwaiter().GetResult();
            return result?.Success == true ? result.Value.Data : defaultValue;
        }

        /// <summary>
        /// Save an object asynchronously.
        /// </summary>
        public static async Task<bool> SaveObjectAsync<T>(string key, T obj) where T : class
        {
            return Provider != null && await Provider.SaveAsync(key, obj);
        }

        /// <summary>
        /// Load an object asynchronously.
        /// </summary>
        public static async Task<T> LoadObjectAsync<T>(string key, T defaultValue = default) where T : class, new()
        {
            if (Provider == null) return defaultValue;
            var result = await Provider.LoadAsync<T>(key);
            return result.Success ? result.Data : defaultValue;
        }

        /// <summary>
        /// Check if a key exists.
        /// </summary>
        public static bool Exists(string key)
        {
            return Provider?.ExistsAsync(key).GetAwaiter().GetResult() ?? false;
        }

        /// <summary>
        /// Delete a saved value.
        /// </summary>
        public static void Delete(string key)
        {
            _ = Provider?.DeleteAsync(key);
        }

        /// <summary>
        /// Flush all pending saves.
        /// </summary>
        public static void Flush()
        {
            _ = Provider?.FlushAsync();
        }

        // Wrapper classes for primitive types
        [System.Serializable]
        private class IntWrapper { public int Value; }

        [System.Serializable]
        private class FloatWrapper { public float Value; }

        [System.Serializable]
        private class StringWrapper { public string Value; }

        [System.Serializable]
        private class BoolWrapper { public bool Value; }
    }
}
