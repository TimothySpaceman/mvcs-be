using System.Text.Json;
using System.Text.Json.Serialization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Lib.Infrastructure.App;
using Lib.Infrastructure.Redis;
using Lib.Modules.Storages;
using Lib.Modules.Storages.Entities;
using Lib.Modules.Storages.Entities.Schema;
using Lib.Modules.Storages.Services;
using Lib.Modules.Transfers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Tests.Infrastructure;

namespace Tests.Storages;

public class StorageTypeSeederTests : IAsyncLifetime
{
    private const string Password = "tests-password";
    private const int PostgresPort = 5432;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters =
        {
            new SchemaFieldJsonConverter(),
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        }
    };

    private readonly IContainer _container = new ContainerBuilder("postgres:17-alpine")
        .WithEnvironment("POSTGRES_PASSWORD", Password)
        .WithPortBinding(PostgresPort, true)
        .Build();

    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var connectionString =
            $"Host={_container.Hostname};Port={_container.GetMappedPublicPort(PostgresPort)};" +
            $"Username=postgres;Password={Password};Database=postgres";

        _services = new ServiceCollection()
            .AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString))
            .AddSingleton<IRedisService, InMemoryRedisService>()
            .AddStoragesModule()
            .AddTransfersModule()
            .BuildServiceProvider();

        await Retry.UntilSucceedsAsync(() => UseDbAsync(async db =>
        {
            await db.Database.MigrateAsync();
            return true;
        }));
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _container.DisposeAsync();
    }

    [Fact]
    public async Task SeedsMissingTypesAndKeepsExisting()
    {
        await SeedAsync();
        await SeedAsync();

        var seeded = await GetTypesAsync();
        var expected = JsonSerializer.Deserialize<Dictionary<string, StorageTypeSample>>(
            await File.ReadAllTextAsync("Storages/storageTypes.json"),
            JsonOptions
        )!;

        Assert.Equal(expected.Keys.Order(), seeded.Select(t => t.Key).Order());
        foreach (var type in seeded)
        {
            Assert.Equal(
                Serialize(expected[type.Key]),
                Serialize(new StorageTypeSample(type.Label, type.Description, type.ConfigSchema))
            );
        }

        await UseDbAsync(async db =>
        {
            var ftp = await db.Set<StorageType>().SingleAsync(t => t.Key == "ftp");
            ftp.Update("Customized", ftp.Description, ftp.ConfigSchema);
            db.Set<StorageType>().Remove(await db.Set<StorageType>().SingleAsync(t => t.Key == "aws-s3"));
            return await db.SaveChangesAsync();
        });

        await SeedAsync();

        var reseeded = await GetTypesAsync();
        Assert.Equal(["aws-s3", "ftp"], reseeded.Select(t => t.Key).Order());
        Assert.Equal("Customized", reseeded.Single(t => t.Key == "ftp").Label);
    }

    private Task SeedAsync()
    {
        var seeder = _services.GetServices<IHostedService>().OfType<StorageTypeSeeder>().Single();
        return seeder.StartAsync(CancellationToken.None);
    }

    private Task<List<StorageType>> GetTypesAsync()
    {
        return UseDbAsync(db => db.Set<StorageType>().AsNoTracking().ToListAsync());
    }

    private async Task<T> UseDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        await using var scope = _services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private static string Serialize(StorageTypeSample sample) => JsonSerializer.Serialize(sample, JsonOptions);

    private record StorageTypeSample(string Label, string Description, StorageConfigSchema ConfigSchema);
}
