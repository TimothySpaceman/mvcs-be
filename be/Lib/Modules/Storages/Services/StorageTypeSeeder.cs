using Lib.Modules.Storages.Definitions;
using Lib.Modules.Storages.Entities;
using Lib.Modules.Storages.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lib.Modules.Storages.Services;

public class StorageTypeSeeder(
    IServiceScopeFactory scopeFactory,
    IEnumerable<IStorageTypeDefinition> definitions
) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IStorageTypeRepository>();

        var existingKeys = (await repository.GetAllAsync()).Select(t => t.Key).ToHashSet();
        var missing = definitions.Where(d => !existingKeys.Contains(d.Key)).ToList();
        if (missing.Count == 0) return;

        foreach (var definition in missing)
        {
            await repository.AddAsync(StorageType.Create(
                definition.Key,
                definition.Label,
                definition.Description,
                definition.BuildConfigSchema()
            ));
        }

        await repository.SaveChangesAsync();
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
