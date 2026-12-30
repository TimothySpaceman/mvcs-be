using Core.Blobs;
using Core.Storage;
using Lib.Modules.Projects.Entities;
using Lib.Modules.Transfers.Adapters;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Services;
using Lib.Modules.Vcs.Repository;
using Lib.Shared.Exceptions;
using tusdotnet.Models;

namespace Lib.Modules.Vcs.Services;

public class BlobTransferService(
    IBlobMetadataRepository blobMetadataRepository,
    ITransferService transferService
) : IBlobTransferService
{
    public async Task<DefaultTusConfiguration> GetTusConfigurationAsync(Project project, Guid userId)
    {
        return await transferService.GetTusConfigurationAsync(
            project.StorageId,
            userId,
            GetScopedPath(project.Id),
            upload => RegisterBlobAsync(upload, project.Id)
        );
    }

    private async Task RegisterBlobAsync(CompletedUploadDto upload, Guid projectId)
    {
        var blobIdHex = upload.Metadata["filename"];
        HashId blobId;
        try
        {
            blobId = new HashId(Convert.FromHexString(blobIdHex));
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException("Blob id is not valid hex string", ex);
        }

        var existing = await blobMetadataRepository.GetByIdAsync(blobId, projectId);
        if (existing is not null) return;

        var length = long.Parse(upload.Metadata["length"]);
        var blobMetadata = new BlobMetadata(blobId, length);
        await blobMetadataRepository.AddAsync(blobMetadata, projectId);
        await blobMetadataRepository.SaveChangesAsync();
    }

    public async Task<(Stream content, long length, ByteRange clampedRange)> GetBlobAsync(
        Project project,
        HashId blobId,
        ByteRange? range,
        CancellationToken cancellationToken = default
    )
    {
        var blobMetadata = await blobMetadataRepository.GetByIdAsync(blobId, project.Id);
        if (blobMetadata is null) throw new NotFoundException("Blob not found");

        var rangeStart = range?.Start ?? 0;
        var rangeEnd = range?.End ?? blobMetadata.Length - 1;

        var scopedPath = GetScopedPath(project.Id);
        var blobPath = $"{scopedPath}/{blobId.ToHexString()}";
        var content = await transferService.GetContentAsync(
            project.StorageId,
            blobPath,
            range,
            cancellationToken
        );

        return (content, blobMetadata.Length, new ByteRange(rangeStart, rangeEnd));
    }

    private string GetScopedPath(Guid projectId)
    {
        return $"vcs/{projectId}/blobs";
    }
}