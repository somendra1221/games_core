using System.Threading;
using System.Threading.Tasks;

namespace PFC.Core.Bootstrap
{
    /// <summary>
    /// Interface for modules that participate in the bootstrap process.
    /// Implement this interface to add custom initialization logic.
    /// </summary>
    public interface IBootstrapModule
    {
        /// <summary>
        /// Priority determines initialization order. Lower values initialize first.
        /// Use BootstrapPhase values as a guide:
        /// - 10: Config
        /// - 20: UGS Core
        /// - 30: Analytics
        /// - 40: Remote Config
        /// - 50: Ads
        /// - 60: Optional (Review, Notifs, IAP, Update)
        /// - 70: Debug
        /// </summary>
        int Priority { get; }

        /// <summary>
        /// Human-readable name for logging.
        /// </summary>
        string ModuleName { get; }

        /// <summary>
        /// Required scripting define symbol. Return null or empty for always-enabled modules.
        /// Example: "PFC_UGS", "PFC_APPODEAL"
        /// </summary>
        string RequiredDefine { get; }

        /// <summary>
        /// Async initialization. Return true on success, false on failure.
        /// </summary>
        Task<bool> InitializeAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Called if initialization fails. Use for cleanup.
        /// </summary>
        void OnInitializationFailed();
    }
}
