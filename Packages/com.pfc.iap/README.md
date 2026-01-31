# PFC IAP

Unity IAP wrapper with IIAPService interface.

## Requirements

1. Add `PFC_IAP` to Scripting Define Symbols
2. Install `com.unity.purchasing`

## Features

- **IIAPService Interface**: Clean purchase abstraction
- **Async Purchases**: `PurchaseAsync()` with result
- **Receipt Validation**: Server-side validation support
- **Restore Purchases**: iOS restore functionality
- **Analytics Integration**: Auto-tracks purchases

## Usage

```csharp
var iap = ServiceLocator.Get<IIAPService>();

// Get product info
var product = iap.GetProduct("remove_ads");
Debug.Log($"Price: {product.LocalizedPrice}");

// Purchase
var result = await iap.PurchaseAsync("remove_ads");
if (result.Success)
{
    // Grant product
    PlayerData.RemoveAds = true;
}

// Restore (iOS)
var restored = await iap.RestorePurchasesAsync();
foreach (var productId in restored)
{
    GrantProduct(productId);
}

// Check ownership
if (iap.IsOwned("remove_ads"))
{
    HideAds();
}
```

## Product Types

- **Consumable**: Coins, gems, boosters
- **Non-Consumable**: Remove ads, unlock levels
- **Subscription**: Premium features
