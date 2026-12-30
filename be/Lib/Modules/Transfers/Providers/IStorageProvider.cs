using Lib.Modules.Storages.Entities;
using Lib.Modules.Transfers.Backends;

namespace Lib.Modules.Transfers.Providers;

public interface IStorageProvider
{
    public string Key { get; }
    public IStorageBackendFactory CreateBackend(Storage storage);
}
