using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tests.Fixtures;

namespace Tests.Access;

[Collection(ApiCollection.Name)]
public class CurrentUserTests(ApiFixture fixture)
{
    [Fact]
    public async Task ReturnsUserFromToken()
    {
        var user = await fixture.CreateUserAsync();
        using var client = fixture.CreateClient(user);

        var body = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");

        Assert.Equal(user.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/sessions")).StatusCode);
    }

    [Fact]
    public async Task AllowsEditingOnlyOwnProfile()
    {
        var user = await fixture.CreateUserAsync();
        var other = await fixture.CreateUserAsync();
        using var client = fixture.CreateClient(user);

        var own = await client.PatchAsJsonAsync($"/api/users/{user.Id}", new { displayName = "Renamed" });
        var foreign = await client.PatchAsJsonAsync($"/api/users/{other.Id}", new { displayName = "Renamed" });

        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);
    }
}
