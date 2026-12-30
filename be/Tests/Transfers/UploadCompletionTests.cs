using Core.Blobs;
using Lib.Infrastructure.Redis;
using Lib.Modules.Projects.Entities;
using Lib.Modules.Storages.Entities;
using Lib.Modules.Transfers.Backends;
using Lib.Modules.Transfers.Providers;
using Lib.Modules.Vcs.Repository;
using Lib.Modules.Vcs.Services;
using NSubstitute;
using Tests.Infrastructure;

namespace Tests.Transfers;

public class UploadCompletionTests
{
    private const string BlobId = "00112233445566778899aabbccddeeff";

    private readonly IBlobMetadataRepository _repository = Substitute.For<IBlobMetadataRepository>();

    [Fact]
    public async Task BlobIsRegisteredAfterFileIsStored()
    {
        var isStored = false;
        var wasStoredOnRegistration = false;
        _repository
            .When(r => r.AddAsync(Arg.Any<BlobMetadata>(), Arg.Any<Guid>()))
            .Do(_ => wasStoredOnRegistration = isStored);
        await using var host = await StartAsync(async () =>
        {
            await Task.Delay(100);
            isStored = true;
        });

        await host.UploadAsync(BlobId, new byte[10]);

        Assert.True(wasStoredOnRegistration);
    }

    [Fact]
    public async Task StorageFailureIsReportedAndBlobIsNotRegistered()
    {
        await using var host = await StartAsync(async () =>
        {
            await Task.Delay(100);
            throw new IOException("Storage failure");
        });

        await Assert.ThrowsAsync<IOException>(() => host.UploadAsync(BlobId, new byte[10]));

        await _repository.DidNotReceive().AddAsync(Arg.Any<BlobMetadata>(), Arg.Any<Guid>());
    }

    private Task<TransferHost> StartAsync(Func<Task> finish)
    {
        var storage = StorageFactory.Create("fake", new { });
        var project = Project.Create(Guid.NewGuid(), storage.Id, "Project", "", false);

        return TransferHost.StartAsync(
            storage,
            service => new BlobTransferService(_repository, service).GetTusConfigurationAsync(project, project.AuthorId),
            redis => CreateResolver(redis, finish)
        );
    }

    private static IStorageBackendResolver CreateResolver(IRedisService redis, Func<Task> finish)
    {
        var backend = Substitute.For<IStorageBackendFactory>();
        backend.CreateTusStore(Arg.Any<Guid>(), Arg.Any<string>()).Returns(new FakeTusStore(redis, finish));

        var resolver = Substitute.For<IStorageBackendResolver>();
        resolver.Resolve(Arg.Any<Storage>()).Returns(backend);
        return resolver;
    }
}
