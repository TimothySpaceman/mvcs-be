using Lib.Modules.Storages.Entities;
using Lib.Modules.Storages.Services;
using Lib.Modules.Transfers.Adapters;
using Lib.Modules.Transfers.Backends;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Providers;
using tusdotnet.Models;
using tusdotnet.Models.Configuration;

namespace Lib.Modules.Transfers.Services;

public class TransferService(
    IStorageService storageService,
    IStorageBackendResolver backendResolver
) : ITransferService
{
    public async Task<DefaultTusConfiguration> GetTusConfigurationAsync(
        Guid storageId,
        Guid userId,
        string scopePath
    )
    {
        var backend = await GetBackendAsync(storageId);
        var store = backend.CreateTusStore(userId, scopePath);

        return new DefaultTusConfiguration
        {
            Store = store,
            MetadataParsingStrategy = MetadataParsingStrategy.AllowEmptyValues,
            Events = new Events
            {
                OnFileCompleteAsync = store.CompleteUploadAsync
            }
        };
    }

    public async Task<long> GetContentLengthAsync(
        Guid storageId,
        string filePath,
        CancellationToken cancellationToken = default
    )
    {
        var backend = await GetBackendAsync(storageId);
        return await backend.CreateContentReader().GetContentLengthAsync(filePath, cancellationToken);
    }

    public async Task<Stream> GetContentAsync(
        Guid storageId,
        string filePath,
        ByteRange? range,
        CancellationToken cancellationToken = default
    )
    {
        var backend = await GetBackendAsync(storageId);
        return await backend.CreateContentReader().GetContentAsync(filePath, range, cancellationToken);
    }

    public async Task<StorageHealthDto> GetStorageHealthAsync(
        Guid storageId,
        CancellationToken cancellationToken = default
    )
    {
        var backend = await GetBackendAsync(storageId);
        return await backend.CreateHealthProbe().CheckAsync(cancellationToken);
    }
    
    public async Task<StorageHealthDto> GetStorageHealthAsync(
        Storage storage,
        CancellationToken cancellationToken = default
    )
    {
        var backend = backendResolver.Resolve(storage);
        return await backend.CreateHealthProbe().CheckAsync(cancellationToken);
    }

    private async Task<IStorageBackendFactory> GetBackendAsync(Guid storageId)
    {
        var storage = await storageService.GetRawByIdAsync(storageId);
        return backendResolver.Resolve(storage);
    }
}
