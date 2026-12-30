using Lib.Modules.Storages.Entities;
using Lib.Modules.Transfers.Backends;

namespace Lib.Modules.Transfers.Providers;

public class StorageBackendResolver(IEnumerable<IStorageProvider> providers) : IStorageBackendResolver
{
    private readonly Dictionary<string, IStorageProvider> _providers = providers.ToDictionary(p => p.Key);

    public IStorageBackendFactory Resolve(Storage storage)
    {
        var key = storage.StorageType.Key;
        if (!_providers.TryGetValue(key, out var provider))
        {
            throw new NotSupportedException($"No storage provider for storage type '{key}'");
        }

        return provider.CreateBackend(storage);
    }
}
