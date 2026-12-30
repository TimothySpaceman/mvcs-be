using Lib.Infrastructure.Redis;
using Lib.Modules.Transfers.Backends;
using Lib.Modules.Transfers.Backends.Ftp;
using Lib.Modules.Transfers.ConfigModels;
using Lib.Modules.Transfers.Factories;

namespace Lib.Modules.Transfers.Providers;

public class FtpStorageProvider(IRedisService redisService) : StorageProvider<FtpStorageConfig>
{
    public override string Key => "ftp";

    protected override IStorageBackendFactory CreateBackend(FtpStorageConfig config)
    {
        RemoteFileClientFactory clientFactory = config.Ssh
            ? new SftpClientFactory(config)
            : new FtpClientFactory(config);

        return new FtpStorageBackendFactory(config, clientFactory, redisService);
    }
}
