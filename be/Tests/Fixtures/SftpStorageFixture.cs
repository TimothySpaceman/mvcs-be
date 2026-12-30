using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Lib.Modules.Storages.Entities;
using Tests.Infrastructure;

namespace Tests.Fixtures;

public class SftpStorageFixture : IStorageFixture
{
    private const string Username = "tests";
    private const string Password = "tests-password";
    private const int SshPort = 2222;

    private readonly IContainer _container = new ContainerBuilder("linuxserver/openssh-server:latest")
        .WithEnvironment("USER_NAME", Username)
        .WithEnvironment("USER_PASSWORD", Password)
        .WithEnvironment("PASSWORD_ACCESS", "true")
        .WithPortBinding(SshPort, true)
        .Build();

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
            ssh = true,
            host = _container.Hostname,
            port = _container.GetMappedPublicPort(SshPort),
            username = Username,
            password,
            rootPath = root
        });
    }
}
