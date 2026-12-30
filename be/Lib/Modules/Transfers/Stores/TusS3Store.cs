using Amazon.S3;
using Amazon.S3.Model;
using Lib.Infrastructure.Redis;
using Lib.Modules.Transfers.ConfigModels;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Utils;

namespace Lib.Modules.Transfers.Stores;

public class TusS3Store(
    S3StorageConfig config,
    IAmazonS3 s3Client,
    StoragePathResolver pathResolver,
    Guid userId,
    string scopePath,
    IRedisService redisService
) : TusStore<S3UploadRecordDto>(pathResolver, userId, scopePath, redisService), IDisposable
{
    protected override string RecordKeyPrefix => "uploads";
    protected override TimeSpan RecordLifetime => TimeSpan.FromMinutes(30);

    protected override async Task<S3UploadRecordDto> StartUploadAsync(
        string filePath,
        long uploadLength,
        string metadata,
        CancellationToken cancellationToken
    )
    {
        var request = new InitiateMultipartUploadRequest
        {
            BucketName = config.Bucket,
            Key = filePath
        };
        var response = await s3Client.InitiateMultipartUploadAsync(request, cancellationToken);

        return new S3UploadRecordDto(
            response.UploadId,
            response.Key,
            UserId,
            uploadLength,
            0,
            metadata
        );
    }

    protected override async Task<long> WriteAsync(
        string fileId,
        S3UploadRecordDto record,
        Stream stream,
        CancellationToken cancellationToken
    )
    {
        var partsKey = BuildPartsKey(fileId);
        var partNumber = (int)await RedisService.ListLengthAsync(partsKey) + 1;

        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;
        var bytesWritten = buffer.Length;

        var request = new UploadPartRequest
        {
            BucketName = config.Bucket,
            Key = record.S3Key,
            UploadId = record.S3UploadId,
            PartNumber = partNumber,
            InputStream = buffer,
        };
        var response = await s3Client.UploadPartAsync(request, cancellationToken);

        var partRecord = new S3UploadPartDto(
            partNumber,
            response.ETag
        );
        await RedisService.ListPushAsync(partsKey, partRecord, RecordLifetime);
        await SaveRecordAsync(fileId, record with { Offset = record.Offset + bytesWritten });

        return bytesWritten;
    }

    protected override Task<long> GetOffsetAsync(S3UploadRecordDto record, CancellationToken cancellationToken)
    {
        return Task.FromResult(record.Offset);
    }

    protected override Task AbortUploadAsync(S3UploadRecordDto record, CancellationToken cancellationToken)
    {
        var request = new AbortMultipartUploadRequest
        {
            BucketName = config.Bucket,
            Key = record.S3Key,
            UploadId = record.S3UploadId
        };
        return s3Client.AbortMultipartUploadAsync(request, cancellationToken);
    }

    protected override async Task FinishUploadAsync(
        string fileId,
        S3UploadRecordDto record,
        CancellationToken cancellationToken
    )
    {
        var request = new CompleteMultipartUploadRequest
        {
            BucketName = config.Bucket,
            Key = record.S3Key,
            UploadId = record.S3UploadId,
        };

        var parts = await RedisService.ListGetAllAsync<S3UploadPartDto>(BuildPartsKey(fileId));
        request.AddPartETags(parts.Select(p => new PartETag(p.PartNumber, p.ETag)));

        await s3Client.CompleteMultipartUploadAsync(request, cancellationToken);
    }

    protected override async Task DeleteRecordAsync(string fileId)
    {
        await base.DeleteRecordAsync(fileId);
        await RedisService.DeleteAsync(BuildPartsKey(fileId));
    }

    private string BuildPartsKey(string fileId) => $"{BuildRecordKey(fileId)}:parts";

    public void Dispose()
    {
        s3Client.Dispose();
    }
}
