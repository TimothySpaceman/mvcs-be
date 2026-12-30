using System.Net.Http.Headers;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Lib.Infrastructure.App;
using Lib.Infrastructure.Vcs;
using Lib.Modules.Auth.Services;
using Lib.Modules.Projects.Entities;
using Lib.Modules.Storages.Entities;
using Lib.Modules.Users.DTOs;
using Lib.Modules.Users.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.Infrastructure;

namespace Tests.Fixtures;

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}

public class ApiFixture : IAsyncLifetime
{
    private const string Password = "tests-password";
    private const int PostgresPort = 5432;
    private const int RedisPort = 6379;

    public static readonly object StorageConfig = new
    {
        ssh = false,
        host = "127.0.0.1",
        port = 1,
        username = "tests",
        password = "tests"
    };

    private readonly IContainer _postgres = new ContainerBuilder("postgres:17-alpine")
        .WithEnvironment("POSTGRES_PASSWORD", Password)
        .WithPortBinding(PostgresPort, true)
        .Build();

    private readonly IContainer _redis = new ContainerBuilder("redis:8-alpine")
        .WithPortBinding(RedisPort, true)
        .Build();

    private WebApplicationFactory<Program> _factory = null!;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());

        await using var appDb = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(GetConnectionString("app")).Options
        );
        await using var vcsDb = new VcsDbContext(
            new DbContextOptionsBuilder<VcsDbContext>().UseNpgsql(GetConnectionString("vcs")).Options
        );
        await Retry.UntilSucceedsAsync(() => appDb.Database.MigrateAsync());
        await vcsDb.Database.MigrateAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Tests");
            builder.UseSetting("ConnectionStrings:AppDb", GetConnectionString("app"));
            builder.UseSetting("ConnectionStrings:VcsDb", GetConnectionString("vcs"));
            builder.UseSetting(
                "ConnectionStrings:Redis",
                $"{_redis.Hostname}:{_redis.GetMappedPublicPort(RedisPort)}"
            );
            builder.UseSetting("JwtSettings:Access:Secret", "tests-access-secret-tests-access-secret");
            builder.UseSetting("JwtSettings:Refresh:Secret", "tests-refresh-secret-tests-refresh-secret");
        });
        _factory.CreateClient().Dispose();
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
    }

    public HttpClient CreateClient(TestUser? user = null)
    {
        var client = _factory.CreateClient();
        if (user is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.Token);
        }

        return client;
    }

    public Task<TestUser> CreateUserAsync()
    {
        return UseServicesAsync(async services =>
        {
            var name = $"user-{Guid.NewGuid():N}";
            var user = await services.GetRequiredService<IUserService>()
                .CreateAsync(new UserCreateDto(name, name, $"{name}@tests.local"));
            var token = services.GetRequiredService<IJwtService>().GenerateAccessToken(user, Guid.NewGuid());
            return new TestUser(user.Id, token);
        });
    }

    public Task<Storage> CreateStorageAsync(TestUser owner, TestUser? member = null, bool isPublic = false)
    {
        return UseDbAsync(async db =>
        {
            var type = await db.Set<StorageType>().SingleAsync(t => t.Key == "ftp");
            var storage = Storage.Create("Storage", type.Id, JsonSerializer.Serialize(StorageConfig));
            typeof(Storage).GetProperty(nameof(Storage.IsPublic))!.SetValue(storage, isPublic);

            db.Add(storage);
            db.Add(StorageAccess.Create(storage.Id, owner.Id, StorageAccessType.Owner));
            if (member is not null) db.Add(StorageAccess.Create(storage.Id, member.Id, StorageAccessType.Write));
            await db.SaveChangesAsync();
            return storage;
        });
    }

    public Task<Project> CreateProjectAsync(
        TestUser owner,
        Guid storageId,
        TestUser? reader = null,
        TestUser? writer = null,
        bool isPublic = false
    )
    {
        return UseDbAsync(async db =>
        {
            var project = Project.Create(owner.Id, storageId, "Project", "", isPublic);
            db.Add(project);
            if (reader is not null) db.Add(ProjectAccess.Create(project.Id, reader.Id, ProjectAccessType.Read));
            if (writer is not null) db.Add(ProjectAccess.Create(project.Id, writer.Id, ProjectAccessType.Write));
            await db.SaveChangesAsync();
            return project;
        });
    }

    public Task<T> UseDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        return UseServicesAsync(services => action(services.GetRequiredService<AppDbContext>()));
    }

    private async Task<T> UseServicesAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    private string GetConnectionString(string database)
    {
        return $"Host={_postgres.Hostname};Port={_postgres.GetMappedPublicPort(PostgresPort)};" +
               $"Username=postgres;Password={Password};Database={database}";
    }
}

public record TestUser(Guid Id, string Token);
