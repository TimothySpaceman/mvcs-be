using Lib.Modules.Storages.Entities;

namespace Lib.Modules.Storages.Services;

public interface IStorageAccessService
{
    public Task<Storage> GetReadableAsync(Guid storageId);
    public void EnsureCanWrite(Storage storage, string message);
    public void EnsureOwner(Storage storage, string message);
}
