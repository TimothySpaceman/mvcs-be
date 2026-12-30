using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lib.Modules.Storages.Entities;
using Microsoft.EntityFrameworkCore;
using Tests.Fixtures;

namespace Tests.Storages;

[Collection(ApiCollection.Name)]
public class StorageApiTests(ApiFixture fixture)
{
    [Fact]
    public async Task RenameIsSaved()
    {
        var owner = await fixture.CreateUserAsync();
        var storage = await fixture.CreateStorageAsync(owner);
        using var client = fixture.CreateClient(owner);

        var response = await client.PatchAsJsonAsync($"/api/storages/{storage.Id}", new { name = "Renamed" });

        response.EnsureSuccessStatusCode();
        Assert.Equal("Renamed", (await GetStorageAsync(storage.Id)).Name);
    }

    [Fact]
    public async Task SavingConfigReceivedFromApiKeepsPasswords()
    {
        var owner = await fixture.CreateUserAsync();
        var storage = await fixture.CreateStorageAsync(owner);
        using var client = fixture.CreateClient(owner);

        var config = (await client.GetFromJsonAsync<JsonObject>($"/api/storages/{storage.Id}/config"))!["config"]!;
        Assert.Null(config["password"]);
        config["host"] = "files.example.com";
        var response = await UpdateConfigAsync(client, storage.Id, config);

        response.EnsureSuccessStatusCode();
        var saved = JsonNode.Parse((await GetStorageAsync(storage.Id)).Config)!;
        Assert.Equal("files.example.com", (string?)saved["host"]);
        Assert.Equal("tests", (string?)saved["password"]);
    }

    [Fact]
    public async Task ClearedOptionalFieldsFallBackToDefaults()
    {
        var owner = await fixture.CreateUserAsync();
        var storage = await fixture.CreateStorageAsync(owner);
        using var client = fixture.CreateClient(owner);

        var config = JsonSerializer.SerializeToNode(ApiFixture.StorageConfig)!;
        config["rootPath"] = null;
        config["ftpEncryption"] = null;
        (await UpdateConfigAsync(client, storage.Id, config)).EnsureSuccessStatusCode();

        var health = await client.GetAsync($"/api/storages/{storage.Id}/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"host": "a", "host": "b", "port": 21, "username": "user"}""")]
    [InlineData("""{"port": 21, "username": "user"}""")]
    [InlineData("""{"host": "", "port": 21, "username": "user"}""")]
    [InlineData("""{"host": "localhost", "port": "21", "username": "user"}""")]
    [InlineData("""{"host": "localhost", "port": 70000, "username": "user"}""")]
    [InlineData("""{"host": "localhost", "port": 21.5, "username": "user"}""")]
    [InlineData("""{"host": "localhost", "port": 21, "username": "user", "ssh": "yes"}""")]
    [InlineData("""{"host": "localhost", "port": 21, "username": "user", "ftpEncryption": "unknown"}""")]
    public async Task InvalidConfigIsRejected(string config)
    {
        var owner = await fixture.CreateUserAsync();
        var storage = await fixture.CreateStorageAsync(owner);
        using var client = fixture.CreateClient(owner);

        var created = await CreateAsync(client, storage.StorageTypeId, config);
        var updated = await client.PatchAsJsonAsync($"/api/storages/{storage.Id}/config", new { config });

        Assert.Equal(HttpStatusCode.BadRequest, created.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, updated.StatusCode);
        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse(storage.Config),
            JsonNode.Parse((await GetStorageAsync(storage.Id)).Config)
        ));
    }

    [Fact]
    public async Task ValidConfigIsAccepted()
    {
        var owner = await fixture.CreateUserAsync();
        var storage = await fixture.CreateStorageAsync(owner);
        using var client = fixture.CreateClient(owner);

        var response = await CreateAsync(
            client,
            storage.StorageTypeId,
            """{"host": "localhost", "port": 21, "username": "user", "ftpEncryption": "none"}"""
        );

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task UnknownStorageTypeIsRejected()
    {
        using var client = fixture.CreateClient(await fixture.CreateUserAsync());

        var response = await CreateAsync(client, Guid.NewGuid(), "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, Guid typeId, string config)
    {
        return client.PostAsJsonAsync("/api/storages", new { name = "Storage", storageTypeId = typeId, config });
    }

    private static Task<HttpResponseMessage> UpdateConfigAsync(HttpClient client, Guid id, JsonNode config)
    {
        return client.PatchAsJsonAsync($"/api/storages/{id}/config", new { config = config.ToJsonString() });
    }

    private Task<Storage> GetStorageAsync(Guid id)
    {
        return fixture.UseDbAsync(db => db.Set<Storage>().AsNoTracking().SingleAsync(s => s.Id == id));
    }
}
