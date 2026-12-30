using Lib.Modules.Storages.Definitions;
using Lib.Modules.Storages.Entities;
using Lib.Modules.Transfers.Backends;

namespace Lib.Modules.Transfers.Providers;

public interface IStorageProvider : IStorageTypeDefinition
{
    public IStorageBackendFactory CreateBackend(Storage storage);
}
