using Core.Exceptions;
using Lib.Modules.Projects.Services;
using Lib.Modules.Vcs.DTOs;
using Lib.Modules.Vcs.Helpers;
using Lib.Modules.Vcs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lib.Modules.Vcs.Controllers;

[ApiController]
[Route("api/projects")]
public class SnapshotMetadataController(
    IProjectAccessService projectAccess,
    ISnapshotMetadataService snapshotMetadataService
) : ControllerBase
{
    [HttpGet("{projectId:guid}/vcs/commits/{commitId}/metadata")]
    public async Task<ActionResult<SnapshotMetadataDto>> GetMetadata(
        [FromRoute] Guid projectId,
        [FromRoute] string commitId,
        CancellationToken cancellationToken = default
    )
    {
        await projectAccess.GetReadableAsync(projectId);

        var commitIdValue = HashIdHelper.ParseNullable(commitId);
        if (commitIdValue is null)
        {
            return BadRequest(new { message = "Invalid commit id" });
        }

        var metadata = await snapshotMetadataService.GetAsync(commitIdValue.Value, projectId, cancellationToken);
        if (metadata is null)
        {
            return NotFound(new { message = "Metadata not found" });
        }

        return Ok(SnapshotMetadataDto.FromEntity(metadata));
    }

    [Authorize]
    [HttpPost("{projectId:guid}/vcs/commits/{commitId}/metadata")]
    public async Task<ActionResult> SubmitMetadata(
        [FromRoute] Guid projectId,
        [FromRoute] string commitId,
        [FromBody] SubmitSnapshotMetadataDto bodyDto,
        CancellationToken cancellationToken = default
    )
    {
        var project = await projectAccess.GetReadableAsync(projectId);
        projectAccess.EnsureCanWrite(project, "You cannot write metadata for this project");

        var commitIdValue = HashIdHelper.ParseNullable(commitId);
        if (commitIdValue is null)
        {
            return BadRequest(new { message = "Invalid commit id" });
        }

        try
        {
            await snapshotMetadataService.SubmitAsync(commitIdValue.Value, projectId, bodyDto.Data, cancellationToken);
        }
        catch (CommitNotFoundException)
        {
            return NotFound(new { message = "Commit not found" });
        }

        return NoContent();
    }
}