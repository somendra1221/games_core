# PFC Adapters

Base adapter classes for integrating existing game systems with PFC services.

## Purpose

Many game templates already have their own implementations of common systems like audio, UI, economy, etc. This package provides interfaces and base adapter classes that allow you to **bridge your existing code** to PFC services without replacing anything.

## Usage

### 1. Create an Adapter

```csharp
// Example: Bridging your existing AudioManager to IAudioService

public class MyAudioAdapter : AudioServiceAdapter
{
    private AudioManager _myAudioManager;

    public MyAudioAdapter(AudioManager existingManager)
    {
        _myAudioManager = existingManager;
    }

    public override bool IsEnabled
    {
        get => _myAudioManager.IsAudioEnabled;
        set => _myAudioManager.IsAudioEnabled = value;
    }

    public override void PlaySFX(string id)
    {
        _myAudioManager.PlaySound(id);
    }

    public override void PlayMusic(string id, bool loop = true)
    {
        _myAudioManager.PlayBGM(id, loop);
    }

    // ... implement other methods
}
```

### 2. Register the Adapter

```csharp
// In your game initialization code:
var myAudioManager = FindObjectOfType<AudioManager>();
var adapter = new MyAudioAdapter(myAudioManager);
ServiceLocator.Register<IAudioService>(adapter);
```

### 3. Use from Other PFC Services

Now other PFC services can interact with your audio system through the standard interface:

```csharp
// In any PFC service or your game code:
if (ServiceLocator.TryGet<IAudioService>(out var audio))
{
    audio.PlaySFX("button_click");
}
```

## Available Adapters

| Interface | Base Adapter | For |
|-----------|-------------|-----|
| `IAudioService` | `AudioServiceAdapter` | Existing audio managers |
| `IUIService` | `UIServiceAdapter` | Existing UI systems |
| `IEconomyService` | `EconomyServiceAdapter` | Existing currency systems |
| `IInventoryService` | `InventoryServiceAdapter` | Existing inventory systems |
| `IProgressionService` | `ProgressionServiceAdapter` | Existing XP/level systems |

## Benefits

- **Non-invasive**: Your existing code stays unchanged
- **Gradual adoption**: Integrate one system at a time
- **Interoperability**: PFC services can now work with your game systems
- **Testability**: Swap implementations for testing
