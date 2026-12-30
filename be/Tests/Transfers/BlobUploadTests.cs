using System.Security.Cryptography;
using Core.Blobs;
using Core.Storage;
using Lib.Modules.Projects.Entities;
using Lib.Modules.Vcs.Repository;
using Lib.Modules.Vcs.Services;
using NSubstitute;
using Tests.Fixtures;
using Tests.Infrastructure;

namespace Tests.Transfers;

public abstract class BlobUploadTests(IStorageFixture fixture)
{
    [Fact]
    public async Task UploadedBlobIsRegisteredAndReadable()
    {
        var storage = fixture.CreateStorage("root");
        var project = Project.Create(Guid.NewGuid(), storage.Id, "Project", "", false);
        var repository = Substitute.For<IBlobMetadataRepository>();
        await using var host = await TransferHost.StartAsync(
            storage,
            service => new BlobTransferService(repository, service).GetTusConfigurationAsync(project, project.AuthorId)
        );

        var content = RandomNumberGenerator.GetBytes(1000);
        var blobId = new HashId(RandomNumberGenerator.GetBytes(16));
        await host.UploadAsync(blobId.ToHexString(), content);

        await repository.Received(1).AddAsync(new BlobMetadata(blobId, content.Length), project.Id);

        repository.GetByIdAsync(blobId, project.Id).Returns(new BlobMetadata(blobId, content.Length));
        var blobTransferService = new BlobTransferService(repository, host.TransferService);
        await Retry.UntilSucceedsAsync(async () =>
        {
            var (stream, _, _) = await blobTransferService.GetBlobAsync(project, blobId, null);
            await using (stream)
            {
                using var buffer = new MemoryStream();
                await stream.CopyToAsync(buffer);
                Assert.Equal(content, buffer.ToArray());
            }
        });
    }
}

public class S3BlobUploadTests(S3StorageFixture fixture)
    : BlobUploadTests(fixture), IClassFixture<S3StorageFixture>;

public class SftpBlobUploadTests(SftpStorageFixture fixture)
    : BlobUploadTests(fixture), IClassFixture<SftpStorageFixture>;
