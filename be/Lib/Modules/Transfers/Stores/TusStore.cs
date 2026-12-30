using System.IO.Pipelines;
using Lib.Infrastructure.Redis;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Helpers;
using Lib.Modules.Transfers.Utils;
using Lib.Shared.Exceptions;
using tusdotnet.Models.Configuration;

namespace Lib.Modules.Transfers.Stores;

public abstract class TusStore<TRecord>(
    StoragePathResolver pathResolver,
    Guid userId,
    string scopePath,
    IRedisService redisService
) : IFullTusStore where TRecord : class, IUploadRecord
{
    protected Guid UserId => userId;
    protected IRedisService RedisService => redisService;

    protected abstract string RecordKeyPrefix { get; }
    protected abstract TimeSpan RecordLifetime { get; }

    public async Task<string> CreateFileAsync(long uploadLength, string metadata, CancellationToken cancellationToken)
    {
        var parsedMetadata = TusMetadataHelper.ParseMetadata(metadata);
        var fileName = parsedMetadata.TryGetValue("filename", out var fn) ? fn : Guid.NewGuid().ToString();
        var filePath = pathResolver.Resolve(scopePath, fileName);

        var record = await StartUploadAsync(filePath, uploadLength, metadata, cancellationToken);

        var id = Guid.NewGuid().ToString();
        await SaveRecordAsync(id, record);

        return id;
    }

    public async Task<long> AppendDataAsync(string fileId, Stream stream, CancellationToken cancellationToken)
    {
        var record = await GetRecordAsync(fileId);
        return await WriteAsync(fileId, record, stream, cancellationToken);
    }

    public Task<long> AppendDataAsync(string fileId, PipeReader pipeReader, CancellationToken cancellationToken)
    {
        return AppendDataAsync(fileId, pipeReader.AsStream(), cancellationToken);
    }

    public async Task<long> GetUploadOffsetAsync(string fileId, CancellationToken cancellationToken)
    {
        var record = await GetRecordAsync(fileId);
        return await GetOffsetAsync(record, cancellationToken);
    }

    public async Task<long?> GetUploadLengthAsync(string fileId, CancellationToken cancellationToken)
    {
        var record = await FindRecordAsync(fileId);
        return record?.UploadLength;
    }

    public async Task<string> GetUploadMetadataAsync(string fileId, CancellationToken cancellationToken)
    {
        var record = await GetRecordAsync(fileId);
        return record.TusMetadata;
    }

    public Task<bool> FileExistAsync(string fileId, CancellationToken cancellationToken)
    {
        return redisService.ExistsAsync(BuildRecordKey(fileId));
    }

    public async Task DeleteFileAsync(string fileId, CancellationToken cancellationToken)
    {
        var record = await FindRecordAsync(fileId);
        if (record is null) return;

        await AbortUploadAsync(record, cancellationToken);
        await DeleteRecordAsync(fileId);
    }

    public async Task CompleteUploadAsync(FileCompleteContext ctx)
    {
        var record = await GetRecordAsync(ctx.FileId);

        await FinishUploadAsync(ctx.FileId, record, ctx.CancellationToken);
        await DeleteRecordAsync(ctx.FileId);
    }

    protected abstract Task<TRecord> StartUploadAsync(
        string filePath,
        long uploadLength,
        string metadata,
        CancellationToken cancellationToken
    );

    protected abstract Task<long> WriteAsync(
        string fileId,
        TRecord record,
        Stream stream,
        CancellationToken cancellationToken
    );

    protected abstract Task<long> GetOffsetAsync(TRecord record, CancellationToken cancellationToken);

    protected abstract Task AbortUploadAsync(TRecord record, CancellationToken cancellationToken);

    protected abstract Task FinishUploadAsync(string fileId, TRecord record, CancellationToken cancellationToken);

    protected virtual Task DeleteRecordAsync(string fileId)
    {
        return redisService.DeleteAsync(BuildRecordKey(fileId));
    }

    protected Task SaveRecordAsync(string fileId, TRecord record)
    {
        return redisService.SetAsync(BuildRecordKey(fileId), record, RecordLifetime);
    }

    protected string BuildRecordKey(string fileId) => $"{RecordKeyPrefix}:{userId}:{fileId}";

    private Task<TRecord?> FindRecordAsync(string fileId)
    {
        return redisService.GetAsync<TRecord>(BuildRecordKey(fileId));
    }

    private async Task<TRecord> GetRecordAsync(string fileId)
    {
        var record = await FindRecordAsync(fileId);
        if (record is null) throw new NotFoundException("Requested upload not found");
        return record;
    }
}
