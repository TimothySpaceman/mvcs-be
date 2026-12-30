using Lib.Infrastructure.Redis;
using Lib.Modules.Transfers.Backends.Ftp;
using Lib.Modules.Transfers.Backends.S3;
using Lib.Modules.Transfers.Providers;
using Lib.Modules.Transfers;
using Microsoft.Extensions.DependencyInjection;
using Tests.Infrastructure;

namespace Tests.Transfers;

public class StorageBackendResolverTests
{
    private readonly IStorageBackendResolver _resolver = new ServiceCollection()
        .AddSingleton<IRedisService, InMemoryRedisService>()
        .AddTransfersModule()
        .BuildServiceProvider()
        .GetRequiredService<IStorageBackendResolver>();

    [Fact]
    public void ResolvesBackendByStorageType()
    {
        var s3 = StorageFactory.Create("aws-s3", new
        {
            endpoint = "http://localhost",
            region = "us-east-1",
            bucket = "bucket",
            accessKeyId = "key",
            secretAccessKey = "secret"
        });
        var ftp = StorageFactory.Create("ftp", new { host = "localhost", port = 21, username = "user" });

        Assert.IsType<S3StorageBackendFactory>(_resolver.Resolve(s3));
        Assert.IsType<FtpStorageBackendFactory>(_resolver.Resolve(ftp));
    }

    [Fact]
    public void UnknownStorageTypeIsNotSupported()
    {
        var storage = StorageFactory.Create("unknown", new { });

        Assert.Throws<NotSupportedException>(() => _resolver.Resolve(storage));
    }
}
