using Lib.Modules.Storages.Entities;
using Lib.Modules.Transfers.Backends;

namespace Lib.Modules.Transfers.Providers;

public interface IStorageBackendResolver
{
    public IStorageBackendFactory Resolve(Storage storage);
}
