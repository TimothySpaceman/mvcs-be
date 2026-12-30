using Lib.Modules.Projects.Entities;

namespace Lib.Modules.Projects.Services;

public interface IProjectAccessService
{
    public Task<Project> GetReadableAsync(Guid projectId);
    public Task<Project> GetForMemberAsync(Guid projectId);
    public void EnsureCanWrite(Project project, string message);
    public void EnsureOwner(Project project, string message);
}
