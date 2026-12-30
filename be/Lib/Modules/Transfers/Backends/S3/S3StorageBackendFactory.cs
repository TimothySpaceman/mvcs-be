using Amazon.S3;
using Lib.Infrastructure.Redis;
using Lib.Modules.Transfers.ConfigModels;
using Lib.Modules.Transfers.Stores;
using Lib.Modules.Transfers.Utils;

namespace Lib.Modules.Transfers.Backends.S3;

public class S3StorageBackendFactory(
    S3StorageConfig config,
    IAmazonS3 s3Client,
    IRedisService redisService
) : IStorageBackendFactory
{
    private readonly StoragePathResolver _pathResolver = new(config.RootPrefix);

    public IFullTusStore CreateTusStore(Guid userId, string scopePath)
    {
        return new TusS3Store(config, s3Client, _pathResolver, userId, scopePath, redisService);
    }

    public IStorageContentReader CreateContentReader()
    {
        return new S3ContentReader(config, s3Client, _pathResolver);
    }

    public IStorageHealthProbe CreateHealthProbe()
    {
        return new S3HealthProbe(config, s3Client);
    }
}
