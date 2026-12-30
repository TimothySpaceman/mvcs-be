using System.Collections.Concurrent;
using Amazon.Runtime;
using Amazon.S3;
using Lib.Modules.Transfers.ConfigModels;

namespace Lib.Modules.Transfers.Clients;

public sealed class S3ClientProvider : IS3ClientProvider, IDisposable
{
    private readonly ConcurrentDictionary<ClientKey, Lazy<AmazonS3Client>> _clients = new();

    public IAmazonS3 GetClient(S3StorageConfig config)
    {
        var key = new ClientKey(config.Endpoint, config.Region, config.AccessKeyId, config.SecretAccessKey);
        return _clients.GetOrAdd(key, k => new Lazy<AmazonS3Client>(() => CreateClient(k))).Value;
    }

    public void Dispose()
    {
        foreach (var client in _clients.Values.Where(c => c.IsValueCreated)) client.Value.Dispose();
        _clients.Clear();
    }

    private static AmazonS3Client CreateClient(ClientKey key)
    {
        var credentials = new BasicAWSCredentials(key.AccessKeyId, key.SecretAccessKey);

        var s3Config = new AmazonS3Config
        {
            ServiceURL = key.Endpoint,
            AuthenticationRegion = key.Region,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED
        };

        return new AmazonS3Client(credentials, s3Config);
    }

    private readonly record struct ClientKey(
        string Endpoint,
        string Region,
        string AccessKeyId,
        string SecretAccessKey
    );
}
