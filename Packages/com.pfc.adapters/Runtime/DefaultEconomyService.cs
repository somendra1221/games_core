using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Scripting;
using PFC.Core;

namespace PFC.Adapters
{
    /// <summary>
    /// Default PlayerPrefs-backed economy service. Supports multiple currencies by key.
    /// </summary>
    [Preserve]
    [Service(typeof(IEconomyService))]
    public class DefaultEconomyService : IEconomyService
    {
        public bool IsInitialized => true;

        public event Action<string, long, long> OnBalanceChanged;

        private const string KeyPrefix = "pfc_economy_";

        public long GetBalance(string currencyId)
        {
            var key = KeyPrefix + currencyId;
            // PlayerPrefs doesn't support long, so store as string
            var str = PlayerPrefs.GetString(key, "0");
            return long.TryParse(str, out var val) ? val : 0;
        }

        public Task<EconomyResult> AddAsync(string currencyId, long amount, string reason = null)
        {
            if (amount < 0)
                return Task.FromResult(EconomyResult.Failed("Amount cannot be negative"));

            var oldBalance = GetBalance(currencyId);
            var newBalance = oldBalance + amount;
            SetBalance(currencyId, newBalance);

            UnityEngine.Debug.Log($"[PFC.Adapters] Economy Add: {currencyId} +{amount} (reason={reason}), balance: {oldBalance} -> {newBalance}");
            OnBalanceChanged?.Invoke(currencyId, oldBalance, newBalance);

            return Task.FromResult(EconomyResult.Succeeded(newBalance));
        }

        public Task<EconomyResult> SpendAsync(string currencyId, long amount, string reason = null)
        {
            if (amount < 0)
                return Task.FromResult(EconomyResult.Failed("Amount cannot be negative"));

            var oldBalance = GetBalance(currencyId);
            if (oldBalance < amount)
                return Task.FromResult(EconomyResult.Failed($"Insufficient {currencyId}: have {oldBalance}, need {amount}"));

            var newBalance = oldBalance - amount;
            SetBalance(currencyId, newBalance);

            UnityEngine.Debug.Log($"[PFC.Adapters] Economy Spend: {currencyId} -{amount} (reason={reason}), balance: {oldBalance} -> {newBalance}");
            OnBalanceChanged?.Invoke(currencyId, oldBalance, newBalance);

            return Task.FromResult(EconomyResult.Succeeded(newBalance));
        }

        public bool CanAfford(string currencyId, long amount)
        {
            return GetBalance(currencyId) >= amount;
        }

        private void SetBalance(string currencyId, long balance)
        {
            var key = KeyPrefix + currencyId;
            PlayerPrefs.SetString(key, balance.ToString());
            PlayerPrefs.Save();
        }
    }
}
