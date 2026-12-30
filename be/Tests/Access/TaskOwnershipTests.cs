using System.Net;
using System.Net.Http.Json;
using Lib.Modules.Tasks.Entities;
using Microsoft.EntityFrameworkCore;
using Tests.Fixtures;

namespace Tests.Access;

[Collection(ApiCollection.Name)]
public class TaskOwnershipTests(ApiFixture fixture)
{
    [Fact]
    public async Task TaskOfAnotherProjectIsNotAccessible()
    {
        var victim = await fixture.CreateUserAsync();
        var victimStorage = await fixture.CreateStorageAsync(victim);
        var victimProject = await fixture.CreateProjectAsync(victim, victimStorage.Id);
        var task = ProjectTask.Create(victimProject.Id, victim.Id, "Private task", null, null);
        await fixture.UseDbAsync(db =>
        {
            db.AddRange(task, TaskAssignment.Create(task.Id, victim.Id));
            return db.SaveChangesAsync();
        });

        var stranger = await fixture.CreateUserAsync();
        var strangerStorage = await fixture.CreateStorageAsync(stranger);
        var strangerProject = await fixture.CreateProjectAsync(stranger, strangerStorage.Id);
        using var client = fixture.CreateClient(stranger);
        var url = $"/api/projects/{strangerProject.Id}/tasks/{task.Id}";

        HttpResponseMessage[] responses =
        [
            await client.GetAsync(url),
            await client.PatchAsJsonAsync(url, new { title = "Changed" }),
            await client.PostAsJsonAsync($"{url}/assignments", new { userId = stranger.Id }),
            await client.DeleteAsync($"{url}/assignments/{victim.Id}"),
            await client.DeleteAsync(url)
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));

        var stored = await fixture.UseDbAsync(db => db.Set<ProjectTask>()
            .Include(t => t.Assignments)
            .SingleOrDefaultAsync(t => t.Id == task.Id));
        Assert.Equal("Private task", stored?.Title);
        Assert.Equal([victim.Id], stored!.Assignments.Select(a => a.UserId));
    }
}
