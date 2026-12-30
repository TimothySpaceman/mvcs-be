using Lib.Modules.Transfers.Adapters;

namespace Lib.Modules.Transfers.Backends;

public interface IStorageContentReader
{
    public Task<long> GetContentLengthAsync(
        string filePath,
        CancellationToken cancellationToken = default
    );

    public Task<Stream> GetContentAsync(
        string filePath,
        ByteRange? range,
        CancellationToken cancellationToken = default
    );
}
