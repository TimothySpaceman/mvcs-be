using System.Net.Http.Headers;
using System.Text;
using Lib.Infrastructure.Redis;
using Lib.Modules.Storages.Entities;
using Lib.Modules.Storages.Services;
using Lib.Modules.Transfers;
using Lib.Modules.Transfers.Providers;
using Lib.Modules.Transfers.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using tusdotnet;
using tusdotnet.Models;

namespace Tests.Infrastructure;

public sealed class TransferHost : IAsyncDisposable
{
    public const string Scope = "vcs/project/blobs";

    private readonly WebApplication _app;
    private readonly AsyncServiceScope _scope;
    private HttpClient _client = null!;

    public Storage Storage { get; }
    public InMemoryRedisService Redis { get; } = new();
    public ITransferService TransferService { get; }

    private TransferHost(
        Storage storage,
        Func<ITransferService, Task<DefaultTusConfiguration>>? configure,
        Func<IRedisService, IStorageBackendResolver>? createResolver
    )
    {
        Storage = storage;

        var storageService = Substitute.For<IStorageService>();
        storageService.GetRawByIdAsync(storage.Id).Returns(storage);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<IRedisService>(Redis);
        builder.Services.AddSingleton(storageService);
        builder.Services.AddTransfersModule();
        if (createResolver is not null) builder.Services.AddSingleton(createResolver(Redis));

        _app = builder.Build();
        _app.MapTus("/uploads", async context =>
        {
            var transferService = context.RequestServices.GetRequiredService<ITransferService>();
            return configure is null
                ? await transferService.GetTusConfigurationAsync(storage.Id, Guid.Empty, Scope)
                : await configure(transferService);
        });

        _scope = _app.Services.CreateAsyncScope();
        TransferService = _scope.ServiceProvider.GetRequiredService<ITransferService>();
    }

    public static async Task<TransferHost> StartAsync(
        Storage storage,
        Func<ITransferService, Task<DefaultTusConfiguration>>? configure = null,
        Func<IRedisService, IStorageBackendResolver>? createResolver = null
    )
    {
        var host = new TransferHost(storage, configure, createResolver);
        await host._app.StartAsync();
        host._client = host._app.GetTestClient();
        return host;
    }

    public async Task<string> CreateUploadAsync(string fileName, long length)
    {
        using var request = CreateRequest(HttpMethod.Post, "/uploads");
        request.Headers.Add("Upload-Length", length.ToString());
        request.Headers.Add("Upload-Metadata", $"filename {Encode(fileName)},length {Encode(length.ToString())}");

        using var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return response.Headers.Location!.ToString();
    }

    public async Task AppendAsync(string location, long offset, byte[] data)
    {
        using var request = CreateRequest(HttpMethod.Patch, location);
        request.Headers.Add("Upload-Offset", offset.ToString());
        request.Content = new ByteArrayContent(data);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/offset+octet-stream");

        using var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }

    public async Task<long> GetOffsetAsync(string location)
    {
        using var request = CreateRequest(HttpMethod.Head, location);
        using var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return long.Parse(response.Headers.GetValues("Upload-Offset").Single());
    }

    public async Task TerminateAsync(string location)
    {
        using var request = CreateRequest(HttpMethod.Delete, location);
        using var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }

    public async Task UploadAsync(string fileName, params byte[][] chunks)
    {
        var location = await CreateUploadAsync(fileName, chunks.Sum(c => (long)c.Length));

        var offset = 0L;
        foreach (var chunk in chunks)
        {
            await AppendAsync(location, offset, chunk);
            offset += chunk.Length;
        }
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _scope.DisposeAsync();
        await _app.DisposeAsync();
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string uri)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Add("Tus-Resumable", "1.0.0");
        return request;
    }

    private static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
}
