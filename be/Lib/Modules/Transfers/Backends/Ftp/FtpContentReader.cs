using Lib.Modules.Transfers.Adapters;
using Lib.Modules.Transfers.Factories;
using Lib.Modules.Transfers.Utils;
using Lib.Shared.Exceptions;

namespace Lib.Modules.Transfers.Backends.Ftp;

public class FtpContentReader(
    RemoteFileClientFactory clientFactory,
    StoragePathResolver pathResolver
) : IStorageContentReader
{
    public async Task<long> GetContentLengthAsync(
        string filePath,
        CancellationToken cancellationToken = default
    )
    {
        await using var client = await clientFactory.OpenAsync(cancellationToken);

        var size = await client.GetFileSizeAsync(pathResolver.Resolve(filePath), cancellationToken);
        if (size < 0) throw new NotFoundException("File not found");
        return size;
    }

    public async Task<Stream> GetContentAsync(
        string filePath,
        ByteRange? range,
        CancellationToken cancellationToken = default
    )
    {
        var path = pathResolver.Resolve(filePath);
        var client = await clientFactory.OpenAsync(cancellationToken);
        try
        {
            var size = await client.GetFileSizeAsync(path, cancellationToken);
            if (size < 0) throw new NotFoundException("File not found");

            var start = range?.Start ?? 0;
            if (start < 0 || start > size)
            {
                throw new RangeNotSatisfiableException("Requested range not satisfiable");
            }
            
            var endInclusive = range?.End ?? size - 1;
            if (endInclusive >= size) endInclusive = size - 1;
            if (endInclusive < start)
            {
                throw new RangeNotSatisfiableException("Requested range not satisfiable");
            }

            var length = endInclusive - start + 1;
            var inner = await client.OpenReadAsync(path, start, cancellationToken);
            
            return new RemoteRangeStream(inner, client, length);
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }
}
