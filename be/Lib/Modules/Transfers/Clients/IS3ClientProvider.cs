using Amazon.S3;
using Lib.Modules.Transfers.ConfigModels;

namespace Lib.Modules.Transfers.Clients;

public interface IS3ClientProvider
{
    public IAmazonS3 GetClient(S3StorageConfig config);
}
