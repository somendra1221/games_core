using UnityEngine.Scripting;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PFC.Core;
using UnityEngine;

#if PFC_IAP && UNITY_PURCHASING
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
#endif

namespace PFC.IAP
{
    /// <summary>
    /// Unity IAP service implementation.
    /// </summary>
    [Preserve]
    [Service(typeof(IIAPService))]
    public class UnityIAPService : IIAPService
#if PFC_IAP && UNITY_PURCHASING
        , IDetailedStoreListener
#endif
    {
        public bool IsInitialized { get; private set; }
        public bool IsReady => IsInitialized && _storeController != null;

        private List<IAPProduct> _products = new List<IAPProduct>();
        public IReadOnlyList<IAPProduct> Products => _products;

        public event Action<PurchaseResult> OnPurchaseComplete;
        public event Action<List<IAPProduct>> OnProductsLoaded;
        public event Action<string> OnPurchaseDeferred;

#if PFC_IAP && UNITY_PURCHASING
        private IStoreController _storeController;
        private IExtensionProvider _extensionProvider;
#endif

        private TaskCompletionSource<bool> _initTcs;
        private TaskCompletionSource<PurchaseResult> _purchaseTcs;
        private string _currentPurchaseId;

        public async Task<bool> InitializeAsync(IEnumerable<(string id, ProductType type)> products, CancellationToken cancellationToken = default)
        {
            if (IsInitialized) return true;

#if PFC_IAP && UNITY_PURCHASING
            _initTcs = new TaskCompletionSource<bool>();

            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

            foreach (var (id, type) in products)
            {
                var unityType = type switch
                {
                    ProductType.Consumable => UnityEngine.Purchasing.ProductType.Consumable,
                    ProductType.NonConsumable => UnityEngine.Purchasing.ProductType.NonConsumable,
                    ProductType.Subscription => UnityEngine.Purchasing.ProductType.Subscription,
                    _ => UnityEngine.Purchasing.ProductType.Consumable
                };
                builder.AddProduct(id, unityType);
            }

            UnityPurchasing.Initialize(this, builder);

            using (cancellationToken.Register(() => _initTcs.TrySetResult(false)))
            {
                return await _initTcs.Task;
            }
#else
            IsInitialized = true;
            UnityEngine.Debug.Log("[PFC.IAP] Mock IAP initialized.");
            return await Task.FromResult(true);
#endif
        }

        public IAPProduct GetProduct(string productId)
        {
            return _products.Find(p => p.Id == productId);
        }

        public async Task<PurchaseResult> PurchaseAsync(string productId, CancellationToken cancellationToken = default)
        {
            if (!IsReady)
            {
                return PurchaseResult.Failed(productId, "IAP not ready", PurchaseFailureReason.PurchasingUnavailable);
            }

#if PFC_IAP && UNITY_PURCHASING
            var product = _storeController.products.WithID(productId);
            if (product == null || !product.availableToPurchase)
            {
                return PurchaseResult.Failed(productId, "Product unavailable", PurchaseFailureReason.ProductUnavailable);
            }

            _purchaseTcs = new TaskCompletionSource<PurchaseResult>();
            _currentPurchaseId = productId;

            _storeController.InitiatePurchase(product);

            using (cancellationToken.Register(() => _purchaseTcs.TrySetResult(
                PurchaseResult.Failed(productId, "Cancelled", PurchaseFailureReason.UserCancelled))))
            {
                return await _purchaseTcs.Task;
            }
#else
            UnityEngine.Debug.Log($"[PFC.IAP] Mock purchase: {productId}");
            var result = PurchaseResult.Succeeded(productId, "mock_txn_" + Guid.NewGuid().ToString("N"), "mock_receipt");
            OnPurchaseComplete?.Invoke(result);
            return await Task.FromResult(result);
#endif
        }

        public async Task<List<string>> RestorePurchasesAsync(CancellationToken cancellationToken = default)
        {
            var restored = new List<string>();

#if PFC_IAP && UNITY_PURCHASING && (UNITY_IOS || UNITY_TVOS || UNITY_STANDALONE_OSX)
            var apple = _extensionProvider.GetExtension<IAppleExtensions>();
            var tcs = new TaskCompletionSource<bool>();

            apple.RestoreTransactions((success, error) =>
            {
                if (success)
                {
                    foreach (var product in _storeController.products.all)
                    {
                        if (product.hasReceipt)
                        {
                            restored.Add(product.definition.id);
                        }
                    }
                }
                tcs.TrySetResult(success);
            });

            await tcs.Task;
#endif

            UnityEngine.Debug.Log($"[PFC.IAP] Restored {restored.Count} purchases.");
            return restored;
        }

        public bool IsOwned(string productId)
        {
#if PFC_IAP && UNITY_PURCHASING
            if (_storeController == null) return false;
            var product = _storeController.products.WithID(productId);
            return product != null && product.hasReceipt;
#else
            var product = GetProduct(productId);
            return product?.IsOwned ?? false;
#endif
        }

        public void ConfirmPendingPurchase(string productId)
        {
#if PFC_IAP && UNITY_PURCHASING
            var product = _storeController?.products.WithID(productId);
            if (product != null)
            {
                _storeController.ConfirmPendingPurchase(product);
            }
#endif
        }

#if PFC_IAP && UNITY_PURCHASING
        // IStoreListener implementation
        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _storeController = controller;
            _extensionProvider = extensions;
            IsInitialized = true;

            // Build product list
            _products.Clear();
            foreach (var product in controller.products.all)
            {
                _products.Add(new IAPProduct
                {
                    Id = product.definition.id,
                    Type = product.definition.type switch
                    {
                        UnityEngine.Purchasing.ProductType.Consumable => ProductType.Consumable,
                        UnityEngine.Purchasing.ProductType.NonConsumable => ProductType.NonConsumable,
                        UnityEngine.Purchasing.ProductType.Subscription => ProductType.Subscription,
                        _ => ProductType.Consumable
                    },
                    Title = product.metadata.localizedTitle,
                    Description = product.metadata.localizedDescription,
                    LocalizedPrice = product.metadata.localizedPriceString,
                    PriceDecimal = product.metadata.localizedPrice,
                    CurrencyCode = product.metadata.isoCurrencyCode,
                    IsOwned = product.hasReceipt,
                    IsAvailable = product.availableToPurchase
                });
            }

            UnityEngine.Debug.Log($"[PFC.IAP] Initialized with {_products.Count} products.");
            OnProductsLoaded?.Invoke(_products);
            _initTcs?.TrySetResult(true);
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            UnityEngine.Debug.LogError($"[PFC.IAP] Initialization failed: {error}");
            _initTcs?.TrySetResult(false);
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            UnityEngine.Debug.LogError($"[PFC.IAP] Initialization failed: {error} - {message}");
            _initTcs?.TrySetResult(false);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            var productId = args.purchasedProduct.definition.id;
            var result = PurchaseResult.Succeeded(
                productId,
                args.purchasedProduct.transactionID,
                args.purchasedProduct.receipt
            );

            UnityEngine.Debug.Log($"[PFC.IAP] Purchase successful: {productId}");

            // Update owned status
            var product = GetProduct(productId);
            if (product != null && product.Type == ProductType.NonConsumable)
            {
                product.IsOwned = true;
            }

            OnPurchaseComplete?.Invoke(result);
            _purchaseTcs?.TrySetResult(result);

            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, UnityEngine.Purchasing.PurchaseFailureReason failureReason)
        {
            var reason = failureReason switch
            {
                UnityEngine.Purchasing.PurchaseFailureReason.UserCancelled => PurchaseFailureReason.UserCancelled,
                UnityEngine.Purchasing.PurchaseFailureReason.PaymentDeclined => PurchaseFailureReason.PaymentDeclined,
                UnityEngine.Purchasing.PurchaseFailureReason.ProductUnavailable => PurchaseFailureReason.ProductUnavailable,
                UnityEngine.Purchasing.PurchaseFailureReason.PurchasingUnavailable => PurchaseFailureReason.PurchasingUnavailable,
                UnityEngine.Purchasing.PurchaseFailureReason.SignatureInvalid => PurchaseFailureReason.SignatureInvalid,
                UnityEngine.Purchasing.PurchaseFailureReason.DuplicateTransaction => PurchaseFailureReason.DuplicateTransaction,
                _ => PurchaseFailureReason.Unknown
            };

            var result = PurchaseResult.Failed(product.definition.id, failureReason.ToString(), reason);

            UnityEngine.Debug.LogWarning($"[PFC.IAP] Purchase failed: {product.definition.id} - {failureReason}");

            OnPurchaseComplete?.Invoke(result);
            _purchaseTcs?.TrySetResult(result);
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            OnPurchaseFailed(product, failureDescription.reason);
        }
#endif
    }
}
