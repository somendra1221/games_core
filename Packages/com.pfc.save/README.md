# PFC Save

Save system with ISaveProvider interface, JSON file persistence, and migration support.

## Features

- **ISaveProvider Interface**: Abstraction for save/load operations
- **JSON File Provider**: Default implementation with backup support
- **Migration Support**: Version-based data migration
- **Async Operations**: Non-blocking save/load

## Usage

```csharp
// Get save provider
var save = ServiceLocator.Get<ISaveProvider>();

// Save data
await save.SaveAsync("player", playerData);

// Load data
var result = await save.LoadAsync<PlayerData>("player");
if (result.Success)
{
    ApplyData(result.Data);
}

// Register migration
save.RegisterMigration<PlayerData>(1, 2, data => {
    // Migrate from v1 to v2
    data.NewField = "default";
    return data;
});
```
