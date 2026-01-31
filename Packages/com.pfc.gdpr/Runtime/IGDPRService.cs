using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.GDPR
{
    /// <summary>
    /// Interface for GDPR compliance service.
    /// </summary>
    public interface IGDPRService : IService
    {
        /// <summary>Whether user has consented to data collection.</summary>
        bool HasConsentedToDataCollection { get; }

        /// <summary>Export all user data as JSON.</summary>
        Task<GDPRResult<string>> ExportUserDataAsync(CancellationToken cancellationToken = default);

        /// <summary>Delete all user data (right to erasure).</summary>
        Task<GDPRResult> DeleteUserDataAsync(CancellationToken cancellationToken = default);

        /// <summary>Set data collection consent.</summary>
        void SetDataCollectionConsent(bool consent);

        /// <summary>Open privacy policy URL.</summary>
        void ShowPrivacyPolicy();

        /// <summary>Get a summary of what data is collected.</summary>
        DataCollectionSummary GetDataCollectionSummary();
    }

    /// <summary>
    /// Result of GDPR operation.
    /// </summary>
    public readonly struct GDPRResult
    {
        public bool Success { get; }
        public string Error { get; }

        public static GDPRResult Succeeded() => new GDPRResult(true, null);
        public static GDPRResult Failed(string error) => new GDPRResult(false, error);

        private GDPRResult(bool success, string error)
        {
            Success = success;
            Error = error;
        }
    }

    /// <summary>
    /// Result of GDPR operation with data.
    /// </summary>
    public readonly struct GDPRResult<T>
    {
        public bool Success { get; }
        public T Data { get; }
        public string Error { get; }

        public static GDPRResult<T> Succeeded(T data) => new GDPRResult<T>(true, data, null);
        public static GDPRResult<T> Failed(string error) => new GDPRResult<T>(false, default, error);

        private GDPRResult(bool success, T data, string error)
        {
            Success = success;
            Data = data;
            Error = error;
        }
    }

    /// <summary>
    /// Summary of data collection practices.
    /// </summary>
    public class DataCollectionSummary
    {
        public bool CollectsAnalytics { get; set; }
        public bool CollectsDeviceInfo { get; set; }
        public bool CollectsGameProgress { get; set; }
        public bool CollectsPurchaseHistory { get; set; }
        public bool UsesCloudSave { get; set; }
        public bool UsesAdvertisingId { get; set; }
        public string[] DataCategories { get; set; }
        public string PrivacyPolicyUrl { get; set; }
    }
}
