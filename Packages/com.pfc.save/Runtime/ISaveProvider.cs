using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.Save
{
    /// <summary>
    /// Interface for save providers.
    /// Implement this to create custom save backends.
    /// </summary>
    public interface ISaveProvider : IService
    {
        /// <summary>
        /// Current save format version.
        /// </summary>
        int CurrentVersion { get; }

        /// <summary>
        /// Load save data of type T.
        /// </summary>
        /// <typeparam name="T">Type of data to load.</typeparam>
        /// <param name="key">Save key identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Result containing loaded data or error.</returns>
        Task<SaveResult<T>> LoadAsync<T>(string key, CancellationToken cancellationToken = default) where T : class, new();

        /// <summary>
        /// Save data of type T.
        /// </summary>
        /// <typeparam name="T">Type of data to save.</typeparam>
        /// <param name="key">Save key identifier.</param>
        /// <param name="data">Data to save.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>True if save succeeded.</returns>
        Task<bool> SaveAsync<T>(string key, T data, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Delete save data.
        /// </summary>
        /// <param name="key">Save key identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>True if deletion succeeded.</returns>
        Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default);

        /// <summary>
        /// Check if save data exists.
        /// </summary>
        /// <param name="key">Save key identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>True if save exists.</returns>
        Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get all save keys.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Array of save keys.</returns>
        Task<string[]> GetAllKeysAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Register a data migration handler.
        /// </summary>
        /// <typeparam name="T">Type of data to migrate.</typeparam>
        /// <param name="fromVersion">Source version.</param>
        /// <param name="toVersion">Target version.</param>
        /// <param name="migrator">Migration function.</param>
        void RegisterMigration<T>(int fromVersion, int toVersion, Func<T, T> migrator) where T : class;

        /// <summary>
        /// Force flush any pending writes to disk.
        /// </summary>
        Task FlushAsync(CancellationToken cancellationToken = default);
    }
}
