using System.Security.Cryptography;
using Lib.Modules.Transfers.Adapters;
using Lib.Shared.Exceptions;
using Tests.Fixtures;
using Tests.Infrastructure;

namespace Tests.Transfers;

public abstract class TransferServiceTests(IStorageFixture fixture)
{
    private const int ChunkSize = 5 * 1024 * 1024;

    [Fact]
    public async Task HealthIsReachable()
    {
        await using var host = await TransferHost.StartAsync(fixture.CreateStorage());

        var health = await host.TransferService.GetStorageHealthAsync(host.Storage);

        Assert.True(health.IsReachable);
        Assert.Null(health.Error);
    }

    [Fact]
    public async Task HealthReportsError()
    {
        await using var host = await TransferHost.StartAsync(fixture.CreateUnreachableStorage());

        var health = await host.TransferService.GetStorageHealthAsync(host.Storage);

        Assert.False(health.IsReachable);
        Assert.NotNull(health.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("root/nested")]
    public async Task UploadedFileCanBeDownloaded(string root)
    {
        await using var host = await TransferHost.StartAsync(fixture.CreateStorage(root));
        var fileName = CreateFileName();
        var content = RandomNumberGenerator.GetBytes(ChunkSize + 1000);

        await host.UploadAsync(fileName, content[..ChunkSize], content[ChunkSize..]);

        Assert.Equal(content, await DownloadAsync(host, fileName, null));
        Assert.Equal(content.Length, await host.TransferService.GetContentLengthAsync(
            host.Storage.Id,
            $"{TransferHost.Scope}/{fileName}"
        ));
        Assert.Empty(host.Redis.Keys);
    }

    [Theory]
    [InlineData(0L, 9L)]
    [InlineData(100L, 199L)]
    [InlineData(990L, null)]
    public async Task DownloadSupportsRange(long start, long? end)
    {
        await using var host = await TransferHost.StartAsync(fixture.CreateStorage());
        var fileName = CreateFileName();
        var content = RandomNumberGenerator.GetBytes(1000);
        await host.UploadAsync(fileName, content);

        var result = await DownloadAsync(host, fileName, new ByteRange(start, end));

        Assert.Equal(content[(int)start..(int)((end ?? 999) + 1)], result);
    }

    [Fact]
    public async Task RangeOutsideFileIsNotSatisfiable()
    {
        await using var host = await TransferHost.StartAsync(fixture.CreateStorage());
        var fileName = CreateFileName();
        await host.UploadAsync(fileName, RandomNumberGenerator.GetBytes(10));

        await Assert.ThrowsAsync<RangeNotSatisfiableException>(() =>
            DownloadAsync(host, fileName, new ByteRange(100, 200))
        );
    }

    [Fact]
    public async Task MissingFileIsNotFound()
    {
        await using var host = await TransferHost.StartAsync(fixture.CreateStorage());

        await Assert.ThrowsAsync<NotFoundException>(() => DownloadAsync(host, CreateFileName(), null));
        await Assert.ThrowsAsync<NotFoundException>(() => host.TransferService.GetContentLengthAsync(
            host.Storage.Id,
            $"{TransferHost.Scope}/{CreateFileName()}"
        ));
    }

    [Fact]
    public async Task UploadOffsetIsTracked()
    {
        await using var host = await TransferHost.StartAsync(fixture.CreateStorage());
        var location = await host.CreateUploadAsync(CreateFileName(), ChunkSize + 1000);

        Assert.Equal(0, await host.GetOffsetAsync(location));
        await host.AppendAsync(location, 0, RandomNumberGenerator.GetBytes(ChunkSize));
        Assert.Equal(ChunkSize, await host.GetOffsetAsync(location));
    }

    [Fact]
    public async Task TerminatedUploadIsRemoved()
    {
        await using var host = await TransferHost.StartAsync(fixture.CreateStorage());
        var location = await host.CreateUploadAsync(CreateFileName(), 1000);

        await host.TerminateAsync(location);

        Assert.Empty(host.Redis.Keys);
    }

    private static string CreateFileName() => Guid.NewGuid().ToString("N");

    private static async Task<byte[]> DownloadAsync(TransferHost host, string fileName, ByteRange? range)
    {
        await using var stream = await host.TransferService.GetContentAsync(
            host.Storage.Id,
            $"{TransferHost.Scope}/{fileName}",
            range
        );
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        return buffer.ToArray();
    }
}

public class S3TransferServiceTests(S3StorageFixture fixture)
    : TransferServiceTests(fixture), IClassFixture<S3StorageFixture>;

public class FtpTransferServiceTests(FtpStorageFixture fixture)
    : TransferServiceTests(fixture), IClassFixture<FtpStorageFixture>;

public class SftpTransferServiceTests(SftpStorageFixture fixture)
    : TransferServiceTests(fixture), IClassFixture<SftpStorageFixture>;
