using Lib.Modules.Transfers.DTOs;

namespace Lib.Modules.Transfers.Backends;

public interface IStorageHealthProbe
{
    public Task<StorageHealthDto> CheckAsync(CancellationToken cancellationToken = default);
}
