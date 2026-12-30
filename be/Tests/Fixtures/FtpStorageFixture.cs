using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Lib.Modules.Storages.Entities;
using Tests.Infrastructure;

namespace Tests.Fixtures;

public class FtpStorageFixture : IStorageFixture
{
    private const string Username = "tests";
    private const string Password = "tests-password";
    private const int FtpPort = 21;
    private const int MinPassivePort = 21100;
    private const int MaxPassivePort = 21110;

    private readonly IContainer _container = CreateContainer();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await Retry.UntilSucceedsAsync(async () =>
        {
            await using var host = await TransferHost.StartAsync(CreateStorage());
            var health = await host.TransferService.GetStorageHealthAsync(host.Storage);
            if (!health.IsReachable) throw new InvalidOperationException(health.Error);
        });
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public Storage CreateStorage(string root = "") => Create(Password, root);

    public Storage CreateUnreachableStorage() => Create("wrong-password", "");

    private Storage Create(string password, string root)
    {
        return StorageFactory.Create("ftp", new
        {
            ssh = false,
            host = _container.Hostname,
            port = _container.GetMappedPublicPort(FtpPort),
            username = Username,
            password,
            ftpEncryption = "none",
            rootPath = root
        });
    }

    private static IContainer CreateContainer()
    {
        var builder = new ContainerBuilder("delfer/alpine-ftp-server:latest")
            .WithEnvironment("USERS", $"{Username}|{Password}")
            .WithEnvironment("ADDRESS", "127.0.0.1")
            .WithEnvironment("MIN_PORT", MinPassivePort.ToString())
            .WithEnvironment("MAX_PORT", MaxPassivePort.ToString())
            .WithPortBinding(FtpPort, true);

        for (var port = MinPassivePort; port <= MaxPassivePort; port++)
        {
            builder = builder.WithPortBinding(port, port);
        }

        return builder.Build();
    }
}
