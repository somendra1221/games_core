using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.Connectivity
{
    /// <summary>
    /// Interface for network connectivity monitoring.
    /// </summary>
    public interface IConnectivityService : IService
    {
        /// <summary>Whether device is currently online.</summary>
        bool IsOnline { get; }

        /// <summary>Current connection type.</summary>
        ConnectionType ConnectionType { get; }

        /// <summary>Fired when connectivity status changes.</summary>
        event Action<bool> OnConnectivityChanged;

        /// <summary>Fired when connection type changes.</summary>
        event Action<ConnectionType> OnConnectionTypeChanged;

        /// <summary>Wait for device to come online.</summary>
        Task<bool> WaitForConnectivityAsync(TimeSpan timeout, CancellationToken cancellationToken = default);

        /// <summary>Force a connectivity check.</summary>
        Task<bool> CheckConnectivityAsync();
    }

    /// <summary>
    /// Network connection type.
    /// </summary>
    public enum ConnectionType
    {
        /// <summary>No network connection.</summary>
        None,

        /// <summary>Connected via WiFi.</summary>
        WiFi,

        /// <summary>Connected via mobile data.</summary>
        Mobile,

        /// <summary>Connection type unknown.</summary>
        Unknown
    }
}
