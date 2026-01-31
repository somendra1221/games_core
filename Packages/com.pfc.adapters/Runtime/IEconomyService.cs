using System;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.Adapters
{
    /// <summary>
    /// Interface for economy/currency service. Games can implement this to expose
    /// their existing currency manager to other PFC services.
    /// </summary>
    public interface IEconomyService : IService
    {
        /// <summary>Get balance of a currency.</summary>
        long GetBalance(string currencyId);

        /// <summary>Add currency (e.g., from reward).</summary>
        Task<EconomyResult> AddAsync(string currencyId, long amount, string reason = null);

        /// <summary>Spend currency (e.g., for purchase).</summary>
        Task<EconomyResult> SpendAsync(string currencyId, long amount, string reason = null);

        /// <summary>Check if can afford an amount.</summary>
        bool CanAfford(string currencyId, long amount);

        /// <summary>Fired when balance changes.</summary>
        event Action<string, long, long> OnBalanceChanged; // currencyId, oldBalance, newBalance
    }

    /// <summary>
    /// Result of economy operation.
    /// </summary>
    public readonly struct EconomyResult
    {
        public bool Success { get; }
        public long NewBalance { get; }
        public string Error { get; }

        public static EconomyResult Succeeded(long newBalance) => new EconomyResult(true, newBalance, null);
        public static EconomyResult Failed(string error) => new EconomyResult(false, 0, error);

        private EconomyResult(bool success, long newBalance, string error)
        {
            Success = success;
            NewBalance = newBalance;
            Error = error;
        }
    }

    /// <summary>
    /// Base adapter for existing economy/currency managers.
    /// </summary>
    public abstract class EconomyServiceAdapter : IEconomyService
    {
        public virtual bool IsInitialized => true;

        public abstract long GetBalance(string currencyId);
        public abstract Task<EconomyResult> AddAsync(string currencyId, long amount, string reason = null);
        public abstract Task<EconomyResult> SpendAsync(string currencyId, long amount, string reason = null);
        public abstract bool CanAfford(string currencyId, long amount);

        public event Action<string, long, long> OnBalanceChanged;

        protected void RaiseBalanceChanged(string currencyId, long oldBalance, long newBalance)
        {
            OnBalanceChanged?.Invoke(currencyId, oldBalance, newBalance);
        }
    }
}
