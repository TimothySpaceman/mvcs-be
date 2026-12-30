using Lib.Modules.Transfers.ConfigModels;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Factories;

namespace Lib.Modules.Transfers.Backends.Ftp;

public class FtpHealthProbe(
    FtpStorageConfig config,
    RemoteFileClientFactory clientFactory
) : IStorageHealthProbe
{
    public async Task<StorageHealthDto> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var client = await clientFactory.OpenAsync(cancellationToken);
            await client.FileExistsAsync(NormalizeRoot(config.RootPath), cancellationToken);
            return new StorageHealthDto(true, null);
        }
        catch (Exception ex)
        {
            return new StorageHealthDto(false, ex switch
            {
                Renci.SshNet.Common.SshAuthenticationException => "Authentication failed",
                Renci.SshNet.Common.SshConnectionException => "Connection failed",
                FluentFTP.Exceptions.FtpAuthenticationException => "Authentication failed",
                System.Net.Sockets.SocketException => "Host unreachable",
                _ => "Storage is unavailable"
            });
        }
    }

    private static string NormalizeRoot(string root) => string.IsNullOrEmpty(root) ? "/" : root;
}
