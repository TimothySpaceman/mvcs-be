using Lib.Infrastructure.Redis;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Stores;
using Lib.Modules.Transfers.Utils;

namespace Tests.Infrastructure;

public record FakeUploadRecord(long UploadLength, string TusMetadata, long Offset) : IUploadRecord;

public class FakeTusStore(IRedisService redisService, Func<Task> finish)
    : TusStore<FakeUploadRecord>(new StoragePathResolver(""), Guid.Empty, "", redisService)
{
    protected override string RecordKeyPrefix => "fake";
    protected override TimeSpan RecordLifetime => TimeSpan.FromMinutes(1);

    protected override Task<FakeUploadRecord> StartUploadAsync(
        string filePath,
        long uploadLength,
        string metadata,
        CancellationToken cancellationToken
    )
    {
        return Task.FromResult(new FakeUploadRecord(uploadLength, metadata, 0));
    }

    protected override async Task<long> WriteAsync(
        string fileId,
        FakeUploadRecord record,
        Stream stream,
        CancellationToken cancellationToken
    )
    {
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        await SaveRecordAsync(fileId, record with { Offset = record.Offset + buffer.Length });
        return buffer.Length;
    }

    protected override Task<long> GetOffsetAsync(FakeUploadRecord record, CancellationToken cancellationToken)
    {
        return Task.FromResult(record.Offset);
    }

    protected override Task AbortUploadAsync(FakeUploadRecord record, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    protected override Task FinishUploadAsync(
        string fileId,
        FakeUploadRecord record,
        CancellationToken cancellationToken
    )
    {
        return finish();
    }
}
