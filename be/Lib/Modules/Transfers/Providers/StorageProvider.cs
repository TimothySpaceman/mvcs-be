using System.Text.Json;
using Lib.Modules.Storages.Entities;
using Lib.Modules.Storages.Entities.Schema;
using Lib.Modules.Transfers.Backends;

namespace Lib.Modules.Transfers.Providers;

public abstract class StorageProvider<TConfig> : IStorageProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public abstract string Key { get; }
    public abstract string Label { get; }
    public abstract string Description { get; }

    public abstract StorageConfigSchema BuildConfigSchema();

    public IStorageBackendFactory CreateBackend(Storage storage)
    {
        var config = JsonSerializer.Deserialize<TConfig>(storage.Config, JsonOptions);
        if (config is null) throw new InvalidOperationException("Failed to parse storage config");
        return CreateBackend(config);
    }

    protected abstract IStorageBackendFactory CreateBackend(TConfig config);
}
