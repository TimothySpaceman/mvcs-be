using Amazon.Runtime;
using Amazon.S3;
using Lib.Infrastructure.Redis;
using Lib.Modules.Storages.Entities.Schema;
using Lib.Modules.Transfers.Backends;
using Lib.Modules.Transfers.Backends.S3;
using Lib.Modules.Transfers.ConfigModels;

namespace Lib.Modules.Transfers.Providers;

public class S3StorageProvider(IRedisService redisService) : StorageProvider<S3StorageConfig>
{
    public override string Key => "aws-s3";
    public override string Label => "AWS S3";
    public override string Description => "AWS S3 Bucket";

    public override StorageConfigSchema BuildConfigSchema()
    {
        return new StorageConfigSchemaBuilder()
            .AddText(
                "endpoint",
                "Endpoint URL",
                required: true,
                description: "S3-compatible endpoint, e.g. https://s3.amazonaws.com"
            )
            .AddText("region", "Region", required: true, description: "e.g. us-east-1")
            .AddText("bucket", "Bucket Name", required: true, minLength: 1)
            .AddText("accessKeyId", "Access Key ID", required: true)
            .AddPassword("secretAccessKey", "Secret Access Key", required: true)
            .Build();
    }

    protected override IStorageBackendFactory CreateBackend(S3StorageConfig config)
    {
        return new S3StorageBackendFactory(config, CreateS3Client(config), redisService);
    }

    private static AmazonS3Client CreateS3Client(S3StorageConfig config)
    {
        var credentials = new BasicAWSCredentials(config.AccessKeyId, config.SecretAccessKey);

        var s3Config = new AmazonS3Config
        {
            ServiceURL = config.Endpoint,
            AuthenticationRegion = config.Region,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED
        };

        return new AmazonS3Client(credentials, s3Config);
    }
}
