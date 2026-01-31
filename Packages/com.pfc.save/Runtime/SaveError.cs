namespace PFC.Save
{
    /// <summary>
    /// Save operation error types.
    /// </summary>
    public enum SaveError
    {
        /// <summary>No error.</summary>
        None,

        /// <summary>Save file not found.</summary>
        NotFound,

        /// <summary>Save data is corrupted or invalid.</summary>
        CorruptedData,

        /// <summary>Data migration failed.</summary>
        MigrationFailed,

        /// <summary>File system IO error.</summary>
        IOError,

        /// <summary>Permission denied (file locked or protected).</summary>
        PermissionDenied,

        /// <summary>Serialization or deserialization failed.</summary>
        SerializationError,

        /// <summary>Encryption or decryption failed.</summary>
        EncryptionError,

        /// <summary>Unknown error occurred.</summary>
        Unknown
    }
}
