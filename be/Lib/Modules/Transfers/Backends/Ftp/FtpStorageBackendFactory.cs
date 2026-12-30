using Lib.Infrastructure.Redis;
using Lib.Modules.Transfers.ConfigModels;
using Lib.Modules.Transfers.Factories;
using Lib.Modules.Transfers.Stores;
using Lib.Modules.Transfers.Utils;

namespace Lib.Modules.Transfers.Backends.Ftp;

public class FtpStorageBackendFactory(
    FtpStorageConfig config,
    RemoteFileClientFactory clientFactory,
    IRedisService redisService
) : IStorageBackendFactory
{
    private readonly StoragePathResolver _pathResolver = new(config.RootPath, config.RootPath.StartsWith('/'));

    public IFullTusStore CreateTusStore(Guid userId, string scopePath)
    {
        return new TusFtpStore(clientFactory, _pathResolver, userId, scopePath, redisService);
    }

    public IStorageContentReader CreateContentReader()
    {
        return new FtpContentReader(clientFactory, _pathResolver);
    }

    public IStorageHealthProbe CreateHealthProbe()
    {
        return new FtpHealthProbe(config, clientFactory);
    }
}
