using UnityEngine.Scripting;
namespace PFC.Core
{
    /// <summary>
    /// Marker interface for all services registered with ServiceLocator.
    /// </summary>
    public interface IService
    {
        /// <summary>
        /// Whether the service has completed initialization.
        /// </summary>
        bool IsInitialized { get; }
    }
}
