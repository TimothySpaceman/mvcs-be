using System.Text;
using Amazon.Runtime;
using Amazon.S3;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Lib.Modules.Storages.Entities;
using Tests.Infrastructure;

namespace Tests.Fixtures;

public class S3StorageFixture : IStorageFixture
{
    private const string Bucket = "mvcs-tests";
    private const string AccessKey = "test-access-key";
    private const string SecretKey = "test-secret-key";
    private const int S3Port = 8333;

    private const string Identities =
        $$"""
          {
            "identities": [
              {
                "name": "tests",
                "credentials": [{"accessKey": "{{AccessKey}}", "secretKey": "{{SecretKey}}"}],
                "actions": ["Admin", "Read", "Write", "List"]
              }
            ]
          }
          """;

    private readonly IContainer _container = new ContainerBuilder("chrislusf/seaweedfs:4.45")
        .WithCommand("server", "-dir=/data", "-s3", "-s3.config=/etc/s3.json")
        .WithResourceMapping(Encoding.UTF8.GetBytes(Identities), "/etc/s3.json")
        .WithPortBinding(S3Port, true)
        .Build();

    private string Endpoint => $"http://{_container.Hostname}:{_container.GetMappedPublicPort(S3Port)}";

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        using var client = new AmazonS3Client(
            new BasicAWSCredentials(AccessKey, SecretKey),
            new AmazonS3Config { ServiceURL = Endpoint, AuthenticationRegion = "us-east-1", MaxErrorRetry = 0 }
        );
        await Retry.UntilSucceedsAsync(() => client.PutBucketAsync(Bucket));
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public Storage CreateStorage(string root = "") => Create(Bucket, root);

    public Storage CreateUnreachableStorage() => Create("missing-bucket", "");

    private Storage Create(string bucket, string root)
    {
        return StorageFactory.Create("aws-s3", new
        {
            endpoint = Endpoint,
            region = "us-east-1",
            bucket,
            accessKeyId = AccessKey,
            secretAccessKey = SecretKey,
            rootPrefix = root
        });
    }
}
