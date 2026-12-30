using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Lib.Modules.Transfers.ConfigModels;
using Lib.Modules.Transfers.Utils;
using Lib.Shared.Exceptions;
using ByteRange = Lib.Modules.Transfers.Adapters.ByteRange;

namespace Lib.Modules.Transfers.Backends.S3;

public class S3ContentReader(
    S3StorageConfig config,
    IAmazonS3 s3Client,
    StoragePathResolver pathResolver
) : IStorageContentReader
{
    public async Task<long> GetContentLengthAsync(
        string filePath,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var request = new GetObjectMetadataRequest
            {
                BucketName = config.Bucket,
                Key = pathResolver.Resolve(filePath),
            };

            var response = await s3Client.GetObjectMetadataAsync(request, cancellationToken);
            return response.ContentLength;
        }
        catch (AmazonS3Exception ex)
        {
            if (ex.StatusCode == HttpStatusCode.NotFound)
            {
                throw new NotFoundException("File not found");
            }

            throw new Exception("Failed to get content size from storage");
        }
    }

    public async Task<Stream> GetContentAsync(
        string filePath,
        ByteRange? range,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var request = new GetObjectRequest
            {
                BucketName = config.Bucket,
                Key = pathResolver.Resolve(filePath)
            };

            if (range is not null) request.ByteRange = new Amazon.S3.Model.ByteRange(range.ToHeaderValue());

            var response = await s3Client.GetObjectAsync(request, cancellationToken);
            return response.ResponseStream;
        }
        catch (AmazonS3Exception ex)
        {
            if (ex.StatusCode == HttpStatusCode.NotFound)
            {
                throw new NotFoundException("File not found");
            }

            if (ex.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
            {
                throw new RangeNotSatisfiableException("Requested range not satisfiable");
            }

            throw new Exception("Failed to fetch content from storage");
        }
    }
}
