using Lib.Infrastructure.Redis;
using Lib.Modules.Transfers;
using Lib.Modules.Transfers.Clients;
using Lib.Modules.Transfers.ConfigModels;
using Microsoft.Extensions.DependencyInjection;
using Tests.Infrastructure;

namespace Tests.Transfers;

public class S3ClientProviderTests
{
    private static readonly S3StorageConfig Config = new(
        "http://localhost",
        "us-east-1",
        "bucket",
        "key",
        "secret"
    );

    [Fact]
    public void ProviderIsSharedBetweenScopes()
    {
        using var services = new ServiceCollection()
            .AddSingleton<IRedisService, InMemoryRedisService>()
            .AddTransfersModule()
            .BuildServiceProvider();
        using var scopeA = services.CreateScope();
        using var scopeB = services.CreateScope();

        Assert.Same(
            scopeA.ServiceProvider.GetRequiredService<IS3ClientProvider>(),
            scopeB.ServiceProvider.GetRequiredService<IS3ClientProvider>()
        );
    }

    [Fact]
    public void ClientIsSharedForSameConnection()
    {
        using var provider = new S3ClientProvider();

        var client = provider.GetClient(Config);

        Assert.Same(client, provider.GetClient(Config with { Bucket = "other", RootPrefix = "root" }));
        Assert.NotSame(client, provider.GetClient(Config with { SecretAccessKey = "changed" }));
    }

    [Fact]
    public void ConcurrentCallsGetSameClient()
    {
        using var provider = new S3ClientProvider();

        var clients = new object[100];
        Parallel.For(0, clients.Length, i => clients[i] = provider.GetClient(Config));

        Assert.Single(clients.Distinct());
    }
}
