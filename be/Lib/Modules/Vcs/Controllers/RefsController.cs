using Lib.Modules.Projects.Services;
using Lib.Modules.Vcs.DTOs;
using Lib.Modules.Vcs.Services;
using Microsoft.AspNetCore.Mvc;

namespace Lib.Modules.Vcs.Controllers;

[ApiController]
[Route("api/projects")]
public class RefsController(
    IProjectAccessService projectAccess,
    IRefService refService
) : ControllerBase
{
    [HttpGet("{projectId:guid}/vcs/refs")]
    public async Task<ActionResult<IEnumerable<RefDto>>> GetRefs(
        [FromRoute] Guid projectId,
        CancellationToken cancellationToken
    )
    {
        await projectAccess.GetReadableAsync(projectId);

        var refs = await refService.GetAllRefsAsync(projectId, cancellationToken);

        return Ok(refs.Select(RefDto.FromEntity));
    }
}