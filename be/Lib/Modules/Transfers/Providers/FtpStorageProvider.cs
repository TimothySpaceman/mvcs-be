using Lib.Infrastructure.Redis;
using Lib.Modules.Storages.Entities.Schema;
using Lib.Modules.Transfers.Backends;
using Lib.Modules.Transfers.Backends.Ftp;
using Lib.Modules.Transfers.ConfigModels;
using Lib.Modules.Transfers.Factories;

namespace Lib.Modules.Transfers.Providers;

public class FtpStorageProvider(IRedisService redisService) : StorageProvider<FtpStorageConfig>
{
    public override string Key => "ftp";
    public override string Label => "FTP/SFTP";
    public override string Description => "Any FTP/SFTP Server";

    public override StorageConfigSchema BuildConfigSchema()
    {
        return new StorageConfigSchemaBuilder()
            .AddBoolean(
                "ssh",
                "Use SFTP",
                required: true,
                description: "SFTP is recommended as it provides atomic, encrypted transfers",
                defaultValue: true
            )
            .AddText("host", "Host", required: true, placeholder: "files.example.com")
            .AddNumber(
                "port",
                "Port",
                required: true,
                placeholder: "22 for SFTP, 21 for FTP",
                min: 1,
                max: 65535,
                step: 1
            )
            .AddText("username", "Username", required: true)
            .AddPassword(
                "password",
                "Password",
                description: "Required for FTP. For SFTP, provide either a password or a private key"
            )
            .AddPassword(
                "privateKey",
                "Private key (SFTP)",
                description: "PEM-encoded private key. Leave blank to use password auth"
            )
            .AddPassword("privateKeyPassphrase", "Private key passphrase (SFTP)")
            .AddSelect(
                "ftpEncryption",
                "FTP encryption",
                [
                    new SelectSchemaFieldOption("auto", "Auto (prefer FTPS)"),
                    new SelectSchemaFieldOption("explicit", "Explicit FTPS"),
                    new SelectSchemaFieldOption("implicit", "Implicit FTPS"),
                    new SelectSchemaFieldOption("none", "None (plain FTP)")
                ],
                description: "Only applies when protocol is FTP"
            )
            .AddBoolean(
                "ftpValidateCertificate",
                "Validate FTPS certificate",
                description: "Only applies when protocol is FTP",
                defaultValue: true
            )
            .AddText(
                "rootPath",
                "Root path",
                description: "Base directory all files are written under, e.g. /uploads",
                placeholder: "/"
            )
            .Build();
    }

    protected override IStorageBackendFactory CreateBackend(FtpStorageConfig config)
    {
        RemoteFileClientFactory clientFactory = config.Ssh
            ? new SftpClientFactory(config)
            : new FtpClientFactory(config);

        return new FtpStorageBackendFactory(config, clientFactory, redisService);
    }
}
