using Lib.Modules.Transfers.Adapters;
using Lib.Modules.Transfers.ConfigModels;
using Lib.Modules.Transfers.Utils;

namespace Lib.Modules.Transfers.Factories;

public class SftpClientFactory(FtpStorageConfig config) : RemoteFileClientFactory
{
    protected override IRemoteFileClient CreateClient() => new SftpRemoteFileClient(config);
}
