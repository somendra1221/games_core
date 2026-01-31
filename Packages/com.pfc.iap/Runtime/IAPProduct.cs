using System;

namespace PFC.IAP
{
    /// <summary>
    /// Product types.
    /// </summary>
    public enum ProductType
    {
        Consumable,
        NonConsumable,
        Subscription
    }

    /// <summary>
    /// IAP product information.
    /// </summary>
    [Serializable]
    public class IAPProduct
    {
        public string Id;
        public ProductType Type;
        public string Title;
        public string Description;
        public string LocalizedPrice;
        public decimal PriceDecimal;
        public string CurrencyCode;
        public bool IsOwned;
        public bool IsAvailable;
    }

    /// <summary>
    /// Result of a purchase operation.
    /// </summary>
    public readonly struct PurchaseResult
    {
        public bool Success { get; }
        public string ProductId { get; }
        public string TransactionId { get; }
        public string Receipt { get; }
        public string Error { get; }
        public PurchaseFailureReason FailureReason { get; }

        public static PurchaseResult Succeeded(string productId, string transactionId, string receipt)
            => new PurchaseResult(true, productId, transactionId, receipt, null, PurchaseFailureReason.None);

        public static PurchaseResult Failed(string productId, string error, PurchaseFailureReason reason)
            => new PurchaseResult(false, productId, null, null, error, reason);

        private PurchaseResult(bool success, string productId, string transactionId, string receipt, string error, PurchaseFailureReason reason)
        {
            Success = success;
            ProductId = productId;
            TransactionId = transactionId;
            Receipt = receipt;
            Error = error;
            FailureReason = reason;
        }
    }

    /// <summary>
    /// Reasons for purchase failure.
    /// </summary>
    public enum PurchaseFailureReason
    {
        None,
        UserCancelled,
        PaymentDeclined,
        ProductUnavailable,
        PurchasingUnavailable,
        SignatureInvalid,
        DuplicateTransaction,
        Unknown
    }
}
