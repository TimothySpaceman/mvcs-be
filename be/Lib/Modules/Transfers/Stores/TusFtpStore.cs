using Lib.Infrastructure.Redis;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Factories;
using Lib.Modules.Transfers.Utils;

namespace Lib.Modules.Transfers.Stores;

public class TusFtpStore(
    RemoteFileClientFactory clientFactory,
    StoragePathResolver pathResolver,
    Guid userId,
    string scopePath,
    IRedisService redisService
) : TusStore<FtpUploadRecordDto>(pathResolver, userId, scopePath, redisService)
{
    private const string PartSuffix = ".part";

    protected override string RecordKeyPrefix => "ftp-uploads";
    protected override TimeSpan RecordLifetime => TimeSpan.FromHours(6);

    protected override async Task<FtpUploadRecordDto> StartUploadAsync(
        string filePath,
        long uploadLength,
        string metadata,
        CancellationToken cancellationToken
    )
    {
        var partPath = filePath + PartSuffix;

        await using var client = await clientFactory.OpenAsync(cancellationToken);

        await client.EnsureDirectoryAsync(GetDirectory(partPath), cancellationToken);
        if (await client.FileExistsAsync(partPath, cancellationToken))
        {
            await client.DeleteFileAsync(partPath, cancellationToken);
        }

        await client.AppendAsync(partPath, Stream.Null, cancellationToken);

        return new FtpUploadRecordDto(filePath, partPath, UserId, uploadLength, metadata);
    }

    protected override async Task<long> WriteAsync(
        string fileId,
        FtpUploadRecordDto record,
        Stream stream,
        CancellationToken cancellationToken
    )
    {
        await using var client = await clientFactory.OpenAsync(cancellationToken);

        var counting = new CountingStream(stream);
        await client.AppendAsync(record.PartPath, counting, cancellationToken);

        return counting.BytesRead;
    }

    protected override async Task<long> GetOffsetAsync(FtpUploadRecordDto record, CancellationToken cancellationToken)
    {
        await using var client = await clientFactory.OpenAsync(cancellationToken);

        var size = await client.GetFileSizeAsync(record.PartPath, cancellationToken);
        return size < 0 ? 0 : size;
    }

    protected override async Task AbortUploadAsync(FtpUploadRecordDto record, CancellationToken cancellationToken)
    {
        await using var client = await clientFactory.OpenAsync(cancellationToken);
        await client.DeleteFileAsync(record.PartPath, cancellationToken);
    }

    protected override async Task FinishUploadAsync(
        string fileId,
        FtpUploadRecordDto record,
        CancellationToken cancellationToken
    )
    {
        await using var client = await clientFactory.OpenAsync(cancellationToken);

        var finalSize = await client.GetFileSizeAsync(record.PartPath, cancellationToken);
        if (finalSize != record.UploadLength)
        {
            throw new InvalidOperationException(
                $"Upload size mismatch: expected {record.UploadLength}, got {finalSize}"
            );
        }

        await client.RenameAsync(record.PartPath, record.FinalPath, cancellationToken);
    }

    private static string GetDirectory(string path)
    {
        var idx = path.LastIndexOf('/');
        return idx <= 0 ? "" : path[..idx];
    }
}

internal sealed class CountingStream : Stream
{
    private readonly Stream _inner;
    public long BytesRead { get; private set; }

    public CountingStream(Stream inner)
    {
        _inner = inner;
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        var n = _inner.Read(buffer, offset, count);
        BytesRead += n;
        return n;
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
    {
        var n = await _inner.ReadAsync(buffer, ct);
        BytesRead += n;
        return n;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}