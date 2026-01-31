# PFC UGS Core

Unity Gaming Services initialization and Anonymous Authentication.

## Requirements

Add `PFC_UGS` to Scripting Define Symbols.

Install Unity packages:
- `com.unity.services.core`
- `com.unity.services.authentication`

## Features

- **UGS Initialization**: Auto-initializes Unity Services
- **Anonymous Auth**: Automatic sign-in with device-based identity
- **User ID**: Access authenticated user ID across packages

## Usage

```csharp
// Check if authenticated
if (UGSService.IsAuthenticated)
{
    Debug.Log($"User ID: {UGSService.UserId}");
}

// Manual sign-in (if needed)
await UGSService.SignInAsync();
```
