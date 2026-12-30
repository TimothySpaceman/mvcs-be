using Lib.Modules.Transfers.Utils;

namespace Lib.Modules.Transfers.Factories;

public abstract class RemoteFileClientFactory
{
    public async Task<IRemoteFileClient> OpenAsync(CancellationToken cancellationToken = default)
    {
        var client = CreateClient();
        try
        {
            await client.ConnectAsync(cancellationToken);
            return client;
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }

    protected abstract IRemoteFileClient CreateClient();
}
