using System;

namespace PFC.Save
{
    /// <summary>
    /// Internal wrapper for save data with version tracking.
    /// </summary>
    /// <typeparam name="T">Type of wrapped data.</typeparam>
    [Serializable]
    internal class SaveWrapper<T>
    {
        public int Version;
        public T Data;
        public long Timestamp;
        public string Checksum;

        public SaveWrapper() { }

        public SaveWrapper(T data, int version)
        {
            Data = data;
            Version = version;
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}
