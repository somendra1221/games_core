namespace PFC.Save
{
    /// <summary>
    /// Result of a save load operation.
    /// </summary>
    /// <typeparam name="T">Type of data loaded.</typeparam>
    public readonly struct SaveResult<T>
    {
        /// <summary>Whether the operation succeeded.</summary>
        public bool Success { get; }

        /// <summary>Loaded data (null if failed).</summary>
        public T Data { get; }

        /// <summary>Error type if failed.</summary>
        public SaveError Error { get; }

        /// <summary>Error message if failed.</summary>
        public string ErrorMessage { get; }

        /// <summary>Version of the loaded data.</summary>
        public int LoadedVersion { get; }

        /// <summary>Whether data was migrated from an older version.</summary>
        public bool WasMigrated { get; }

        /// <summary>
        /// Create a successful result.
        /// </summary>
        public static SaveResult<T> Succeeded(T data, int version, bool wasMigrated = false)
        {
            return new SaveResult<T>(true, data, SaveError.None, null, version, wasMigrated);
        }

        /// <summary>
        /// Create a failed result.
        /// </summary>
        public static SaveResult<T> Failed(SaveError error, string message = null)
        {
            return new SaveResult<T>(false, default, error, message, 0, false);
        }

        private SaveResult(bool success, T data, SaveError error, string errorMessage, int version, bool wasMigrated)
        {
            Success = success;
            Data = data;
            Error = error;
            ErrorMessage = errorMessage;
            LoadedVersion = version;
            WasMigrated = wasMigrated;
        }
    }
}
