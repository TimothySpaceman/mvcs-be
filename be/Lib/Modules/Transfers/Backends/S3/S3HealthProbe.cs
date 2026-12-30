using Amazon.S3;
using Amazon.S3.Model;
using Lib.Modules.Transfers.ConfigModels;
using Lib.Modules.Transfers.DTOs;

namespace Lib.Modules.Transfers.Backends.S3;

public class S3HealthProbe(S3StorageConfig config, IAmazonS3 s3Client) : IStorageHealthProbe
{
    public async Task<StorageHealthDto> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ListObjectsV2Request
            {
                BucketName = config.Bucket,
                MaxKeys = 1
            };
            await s3Client.ListObjectsV2Async(request, cancellationToken);
            return new StorageHealthDto(true, null);
        }
        catch (AmazonS3Exception ex)
        {
            return new StorageHealthDto(false, ex.ErrorCode switch
            {
                "NoSuchBucket" => "Bucket not found",
                "AccessDenied" => "Access denied",
                _ => "Storage is unavailable"
            });
        }
        catch (Exception)
        {
            return new StorageHealthDto(false, "Storage is unavailable");
        }
    }
}
