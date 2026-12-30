using Lib.Modules.Projects.Entities;
using Lib.Shared.Exceptions;
using Lib.Shared.Identity;

namespace Lib.Modules.Projects.Services;

public class ProjectAccessService(
    IProjectService projectService,
    ICurrentUser currentUser
) : IProjectAccessService
{
    public async Task<Project> GetReadableAsync(Guid projectId)
    {
        var project = await projectService.GetRawByIdAsync(projectId);
        if (!project.CanRead(currentUser.IdOrNull)) throw new NotFoundException("Project not found");
        return project;
    }

    public async Task<Project> GetForMemberAsync(Guid projectId)
    {
        var project = await projectService.GetRawByIdAsync(projectId);
        if (!project.CanReadExplicitly(currentUser.IdOrNull)) throw new NotFoundException("Project not found");
        return project;
    }

    public void EnsureCanWrite(Project project, string message)
    {
        if (!project.CanWrite(currentUser.Id)) throw new ForbiddenException(message);
    }

    public void EnsureOwner(Project project, string message)
    {
        if (project.AuthorId != currentUser.Id) throw new ForbiddenException(message);
    }
}
