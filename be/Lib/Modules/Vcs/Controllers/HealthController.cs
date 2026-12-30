using Lib.Modules.Projects.Services;
using Lib.Modules.Storages.Services;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Services;
using Lib.Shared.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Lib.Modules.Vcs.Controllers;

[ApiController]
[Route("api/projects")]
public class HealthController(
    IProjectService projectService,
    IStorageService storageService,
    ITransferService transferService,
    ICurrentUser currentUser
) : ControllerBase
{
    [HttpGet("{projectId:guid}/health")]
    public async Task<ActionResult<StorageHealthDto>> GetStorageHealth(
        [FromRoute] Guid projectId,
        CancellationToken cancellationToken
    )
    {
        var project = await projectService.GetRawByIdAsync(projectId);
        var userId = currentUser.IdOrNull;
        if (!project.CanRead(userId))
        {
            return NotFound(new
            {
                message = "Project not found"
            });
        }
        
        var storage = await storageService.GetRawByIdAsync(project.StorageId);

        var health = await transferService.GetStorageHealthAsync(storage, cancellationToken);
        return Ok(health);
    }
}