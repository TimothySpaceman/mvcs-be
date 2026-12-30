using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using Lib.Modules.Projects.Entities;
using Lib.Modules.Releases.Entities;
using Lib.Modules.Storages.Entities;
using Lib.Modules.Tasks.Entities;
using Tests.Fixtures;

namespace Tests.Access;

[Collection(ApiCollection.Name)]
public class AccessMatrixTests(ApiFixture fixture)
{
    private const string UpdateVariable = "UPDATE_ACCESS_MATRIX";
    private const string BlobId = "00112233445566778899aabbccddeeff";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly Endpoint[] ProjectEndpoints =
    [
        new("GET", "projects/{project}"),
        new("PATCH", "projects/{project}", _ => new { title = "Renamed" }),
        new("DELETE", "projects/{project}"),
        new("GET", "projects/{project}/members"),
        new("PUT", "projects/{project}/access/{target}", _ => new { accessType = "read" }),
        new("DELETE", "projects/{project}/access/{target}"),
        new("GET", "projects/{project}/health"),

        new("GET", "projects/{project}/tasks"),
        new("GET", "projects/{project}/tasks/{task}"),
        new("POST", "projects/{project}/tasks", _ => new { title = "Task", assignedUserIds = Array.Empty<Guid>() }),
        new("PATCH", "projects/{project}/tasks/{task}", _ => new { title = "Renamed" }),
        new("DELETE", "projects/{project}/tasks/{task}"),
        new("POST", "projects/{project}/tasks/{task}/assignments", r => new { userId = r["target"] }),
        new("DELETE", "projects/{project}/tasks/{task}/assignments/{target}"),

        new("GET", "projects/{project}/releases"),
        new("GET", "projects/{project}/releases/latest"),
        new("GET", "projects/{project}/releases/files/{file}"),
        new("POST", "projects/{project}/releases", _ => new { title = "Release", files = Array.Empty<object>() }),
        new("DELETE", "projects/{project}/releases/{release}"),

        new("GET", "projects/{project}/vcs/refs"),
        new("GET", "projects/{project}/vcs/commits?refName=main"),
        new("GET", $"projects/{{project}}/vcs/commits/{BlobId}"),
        new("GET", $"projects/{{project}}/vcs/commits/{BlobId}/info"),
        new("GET", $"projects/{{project}}/vcs/commits/{BlobId}/metadata"),
        new("POST", $"projects/{{project}}/vcs/commits/{BlobId}/metadata", _ => new { data = new { } }),
        new("GET", "projects/{project}/vcs/pull?refName=main"),
        new("GET", "projects/{project}/vcs/snapshot?refName=main"),
        new("POST", "projects/{project}/vcs/push", _ => new { refName = "main", commits = Array.Empty<object>() }),
        new("GET", "projects/{project}/vcs/merge-requests"),
        new("POST", "projects/{project}/vcs/merge-requests", _ => new
        {
            title = "Merge",
            targetRefName = "main",
            sourceRefName = "main",
            expectedTargetHead = BlobId,
            expectedSourceHead = BlobId
        }),
        new("GET", $"projects/{{project}}/blobs/{BlobId}"),
        new("POST", "projects/{project}/blobs/uploads")
    ];

    private static readonly Endpoint[] StorageEndpoints =
    [
        new("GET", "storages/{storage}"),
        new("PATCH", "storages/{storage}", _ => new { name = "Renamed" }),
        new("DELETE", "storages/{storage}"),
        new("GET", "storages/{storage}/config"),
        new("PATCH", "storages/{storage}/config", _ => new
        {
            config = JsonSerializer.Serialize(ApiFixture.StorageConfig)
        }),
        new("GET", "storages/{storage}/members"),
        new("PUT", "storages/{storage}/access/{target}", _ => new { accessType = "write" }),
        new("DELETE", "storages/{storage}/access/{target}"),
        new("GET", "storages/{storage}/health"),
        new("POST", "projects", r => new
        {
            storageId = r["storage"],
            title = "Project",
            description = "",
            isPublic = false
        })
    ];

    [Fact]
    public async Task ResponsesMatchRecordedMatrix()
    {
        var actual = new SortedDictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        foreach (var isPublic in new[] { false, true })
        {
            await RecordAsync(actual, ProjectEndpoints, ["reader", "writer"], isPublic, PrepareProjectAsync);
            await RecordAsync(actual, StorageEndpoints, ["member"], isPublic, PrepareStorageAsync);
        }

        var json = JsonSerializer.Serialize(actual, JsonOptions);
        if (Environment.GetEnvironmentVariable(UpdateVariable) is not null)
        {
            await File.WriteAllTextAsync(GetSourcePath(), json + "\n");
            return;
        }

        Assert.Equal((await File.ReadAllTextAsync("Access/accessMatrix.json")).Trim(), json);
    }

    private async Task RecordAsync(
        SortedDictionary<string, Dictionary<string, string>> matrix,
        Endpoint[] endpoints,
        string[] memberRoles,
        bool isPublic,
        Func<Dictionary<string, TestUser>, bool, Task<Dictionary<string, Guid>>> prepare
    )
    {
        var users = new Dictionary<string, TestUser>();
        foreach (var role in (string[])["stranger", .. memberRoles, "owner", "target"])
        {
            users[role] = await fixture.CreateUserAsync();
        }

        foreach (var endpoint in endpoints)
        {
            var results = new Dictionary<string, string>();
            foreach (var role in (string[])["anonymous", "stranger", .. memberRoles, "owner"])
            {
                var route = await prepare(users, isPublic);
                using var client = fixture.CreateClient(users.GetValueOrDefault(role));
                results[role] = await SendAsync(client, endpoint, route);
            }

            matrix[$"{endpoint.Path} {endpoint.Method} ({(isPublic ? "public" : "private")})"] = results;
        }
    }

    private async Task<Dictionary<string, Guid>> PrepareProjectAsync(Dictionary<string, TestUser> users, bool isPublic)
    {
        var storage = await fixture.CreateStorageAsync(users["owner"]);
        var project = await fixture.CreateProjectAsync(
            users["owner"],
            storage.Id,
            users["reader"],
            users["writer"],
            isPublic
        );

        return await fixture.UseDbAsync(async db =>
        {
            var target = users["target"].Id;
            var task = ProjectTask.Create(project.Id, project.AuthorId, "Task", null, null);
            var release = Release.Create(project.Id, project.AuthorId, "Release");
            release.AddFile("file.wav", BlobId);

            db.AddRange(task, TaskAssignment.Create(task.Id, target), release);
            db.Add(ProjectAccess.Create(project.Id, target, ProjectAccessType.Read));
            await db.SaveChangesAsync();

            return new Dictionary<string, Guid>
            {
                ["project"] = project.Id,
                ["task"] = task.Id,
                ["release"] = release.Id,
                ["file"] = release.Files.Single().Id,
                ["target"] = target
            };
        });
    }

    private async Task<Dictionary<string, Guid>> PrepareStorageAsync(Dictionary<string, TestUser> users, bool isPublic)
    {
        var storage = await fixture.CreateStorageAsync(users["owner"], users["member"], isPublic);
        var target = users["target"].Id;
        await fixture.UseDbAsync(db =>
        {
            db.Add(StorageAccess.Create(storage.Id, target, StorageAccessType.Write));
            return db.SaveChangesAsync();
        });

        return new Dictionary<string, Guid> { ["storage"] = storage.Id, ["target"] = target };
    }

    private static async Task<string> SendAsync(HttpClient client, Endpoint endpoint, Dictionary<string, Guid> route)
    {
        var path = route.Aggregate(endpoint.Path, (current, r) => current.Replace($"{{{r.Key}}}", r.Value.ToString()));
        using var request = new HttpRequestMessage(new HttpMethod(endpoint.Method), $"/api/{path}");
        if (endpoint.Body is not null) request.Content = JsonContent.Create(endpoint.Body(route));
        if (path.EndsWith("/uploads"))
        {
            request.Headers.Add("Tus-Resumable", "1.0.0");
            request.Headers.Add("Upload-Length", "10");
        }

        using var response = await client.SendAsync(request);
        var status = ((int)response.StatusCode).ToString();
        if (response.IsSuccessStatusCode) return status;

        var body = await response.Content.ReadAsStringAsync();
        return body.StartsWith('{') && JsonDocument.Parse(body).RootElement.TryGetProperty("message", out var message)
            ? $"{status} {message.GetString()}"
            : status;
    }

    private static string GetSourcePath([CallerFilePath] string path = "")
    {
        return Path.Combine(Path.GetDirectoryName(path)!, "accessMatrix.json");
    }

    private record Endpoint(string Method, string Path, Func<Dictionary<string, Guid>, object>? Body = null);
}
