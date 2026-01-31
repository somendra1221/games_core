using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;

namespace PFC.IAP
{
    /// <summary>
    /// Interface for in-app purchase service.
    /// </summary>
    public interface IIAPService : IService
    {
        /// <summary>Whether IAP is ready for purchases.</summary>
        bool IsReady { get; }

        /// <summary>Get all available products.</summary>
        IReadOnlyList<IAPProduct> Products { get; }

        /// <summary>Initialize IAP with product IDs.</summary>
        Task<bool> InitializeAsync(IEnumerable<(string id, ProductType type)> products, CancellationToken cancellationToken = default);

        /// <summary>Get a specific product.</summary>
        IAPProduct GetProduct(string productId);

        /// <summary>Purchase a product.</summary>
        Task<PurchaseResult> PurchaseAsync(string productId, CancellationToken cancellationToken = default);

        /// <summary>Restore purchases (iOS).</summary>
        Task<List<string>> RestorePurchasesAsync(CancellationToken cancellationToken = default);

        /// <summary>Check if a non-consumable is owned.</summary>
        bool IsOwned(string productId);

        /// <summary>Confirm a pending purchase (for pending transactions).</summary>
        void ConfirmPendingPurchase(string productId);

        // Events
        /// <summary>Fired when a purchase completes.</summary>
        event Action<PurchaseResult> OnPurchaseComplete;

        /// <summary>Fired when products are loaded.</summary>
        event Action<List<IAPProduct>> OnProductsLoaded;

        /// <summary>Fired when a deferred purchase is detected.</summary>
        event Action<string> OnPurchaseDeferred;
    }
}
