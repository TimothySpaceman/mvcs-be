using Lib.Modules.Transfers.Providers;
using Lib.Modules.Transfers.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Lib.Modules.Transfers;

public static class TransfersModule
{
    public static IServiceCollection AddTransfersModule(this IServiceCollection services)
    {
        services.AddSingleton<IStorageProvider, S3StorageProvider>();
        services.AddSingleton<IStorageProvider, FtpStorageProvider>();
        services.AddSingleton<IStorageBackendResolver, StorageBackendResolver>();

        services.AddScoped<ITransferService, TransferService>();
 
        return services;
    }
}