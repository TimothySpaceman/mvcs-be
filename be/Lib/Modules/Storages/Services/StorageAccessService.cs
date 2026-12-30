using Lib.Modules.Storages.Entities;
using Lib.Shared.Exceptions;
using Lib.Shared.Identity;

namespace Lib.Modules.Storages.Services;

public class StorageAccessService(
    IStorageService storageService,
    ICurrentUser currentUser
) : IStorageAccessService
{
    public async Task<Storage> GetReadableAsync(Guid storageId)
    {
        var storage = await storageService.GetRawByIdAsync(storageId);
        if (!storage.CanRead(currentUser.IdOrNull)) throw new NotFoundException("Storage not found");
        return storage;
    }

    public void EnsureCanWrite(Storage storage, string message)
    {
        if (!storage.CanWrite(currentUser.Id)) throw new ForbiddenException(message);
    }

    public void EnsureOwner(Storage storage, string message)
    {
        if (!storage.IsOwnedBy(currentUser.Id)) throw new ForbiddenException(message);
    }
}
