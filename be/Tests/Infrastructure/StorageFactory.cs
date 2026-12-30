using System.Text.Json;
using Lib.Modules.Storages.Entities;
using Lib.Modules.Storages.Entities.Schema;

namespace Tests.Infrastructure;

public static class StorageFactory
{
    public static Storage Create(string typeKey, object config)
    {
        var type = StorageType.Create(typeKey, typeKey, typeKey, StorageConfigSchema.Empty);
        var storage = Storage.Create("Test storage", type.Id, JsonSerializer.Serialize(config));
        typeof(Storage).GetProperty(nameof(Storage.StorageType))!.SetValue(storage, type);
        return storage;
    }
}
