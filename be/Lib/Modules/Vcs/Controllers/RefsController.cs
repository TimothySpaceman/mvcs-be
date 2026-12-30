using Lib.Modules.Projects.Services;
using Lib.Modules.Vcs.DTOs;
using Lib.Modules.Vcs.Services;
using Lib.Shared.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Lib.Modules.Vcs.Controllers;

[ApiController]
[Route("api/projects")]
public class RefsController(
    IProjectService projectService,
    IRefService refService,
    ICurrentUser currentUser
) : ControllerBase
{
    [HttpGet("{projectId:guid}/vcs/refs")]
    public async Task<ActionResult<IEnumerable<RefDto>>> GetRefs(
        [FromRoute] Guid projectId,
        CancellationToken cancellationToken
    )
    {
        var project = await projectService.GetRawByIdAsync(projectId);
        var userId = currentUser.IdOrNull;
        if (!project.CanRead(userId))
        {
            return NotFound(new { message = "Project not found" });
        }

        var refs = await refService.GetAllRefsAsync(projectId, cancellationToken);

        return Ok(refs.Select(RefDto.FromEntity));
    }
}