using Lib.Modules.Transfers.Stores;

namespace Lib.Modules.Transfers.Backends;

public interface IStorageBackendFactory
{
    public IFullTusStore CreateTusStore(Guid userId, string scopePath);
    public IStorageContentReader CreateContentReader();
    public IStorageHealthProbe CreateHealthProbe();
}
