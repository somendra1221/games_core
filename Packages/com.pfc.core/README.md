# PFC Core

Core utilities, Bootstrap system, and Service Locator for PFC game framework.

## Features

- **Bootstrap System**: Phase-based initialization with automatic module discovery
- **Service Locator**: Thread-safe dependency injection container
- **Utilities**: Common helpers like SingletonBehaviour

## Installation

Add to your `manifest.json`:
```json
{
    "dependencies": {
        "com.pfc.core": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.core#v1.0.0"
    }
}
```

## Usage

### Service Locator

```csharp
// Register a service
ServiceLocator.Register<IMyService>(new MyServiceImpl());

// Get a service
var service = ServiceLocator.Get<IMyService>();

// Try get (returns null if not found)
if (ServiceLocator.TryGet<IMyService>(out var svc))
{
    svc.DoSomething();
}
```

### Bootstrap

The bootstrap system automatically initializes all registered modules in priority order. Subscribe to `PFCBootstrap.OnServicesReady` to know when initialization is complete.

```csharp
PFCBootstrap.OnServicesReady += () => {
    Debug.Log("All services initialized!");
};
```
