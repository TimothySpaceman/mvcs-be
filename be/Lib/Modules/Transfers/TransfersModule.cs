using Lib.Modules.Storages.Definitions;
using Lib.Modules.Transfers.Clients;
using Lib.Modules.Transfers.Providers;
using Lib.Modules.Transfers.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Lib.Modules.Transfers;

public static class TransfersModule
{
    public static IServiceCollection AddTransfersModule(this IServiceCollection services)
    {
        services.AddSingleton<IS3ClientProvider, S3ClientProvider>();

        services.AddStorageProvider<S3StorageProvider>();
        services.AddStorageProvider<FtpStorageProvider>();
        services.AddSingleton<IStorageBackendResolver, StorageBackendResolver>();

        services.AddScoped<ITransferService, TransferService>();
 
        return services;
    }

    private static void AddStorageProvider<TProvider>(this IServiceCollection services)
        where TProvider : class, IStorageProvider
    {
        services.AddSingleton<TProvider>();
        services.AddSingleton<IStorageProvider>(sp => sp.GetRequiredService<TProvider>());
        services.AddSingleton<IStorageTypeDefinition>(sp => sp.GetRequiredService<TProvider>());
    }
}