using Lib.Modules.Projects.Services;
using Lib.Modules.Storages.Services;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Services;
using Microsoft.AspNetCore.Mvc;

namespace Lib.Modules.Vcs.Controllers;

[ApiController]
[Route("api/projects")]
public class HealthController(
    IProjectAccessService projectAccess,
    IStorageService storageService,
    ITransferService transferService
) : ControllerBase
{
    [HttpGet("{projectId:guid}/health")]
    public async Task<ActionResult<StorageHealthDto>> GetStorageHealth(
        [FromRoute] Guid projectId,
        CancellationToken cancellationToken
    )
    {
        var project = await projectAccess.GetReadableAsync(projectId);
        
        var storage = await storageService.GetRawByIdAsync(project.StorageId);

        var health = await transferService.GetStorageHealthAsync(storage, cancellationToken);
        return Ok(health);
    }
}