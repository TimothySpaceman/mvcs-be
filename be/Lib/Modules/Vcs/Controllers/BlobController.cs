using Lib.Modules.Projects.Services;
using Lib.Modules.Transfers.Adapters;
using Lib.Modules.Vcs.Helpers;
using Lib.Modules.Vcs.Services;
using Lib.Shared.Exceptions;
using Lib.Shared.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using tusdotnet.Models;

namespace Lib.Modules.Vcs.Controllers;

[ApiController]
[Route("api/projects")]
public class BlobController(
    IProjectService projectService,
    IBlobTransferService blobTransferService,
    ICurrentUser currentUser
) : ControllerBase
{
    [HttpGet("{projectId:guid}/blobs/{blobId}")]
    public async Task DownloadFileAsync(
        [FromRoute] Guid projectId,
        [FromRoute] string blobId,
        [FromQuery] string? fileName,
        CancellationToken cancellationToken
    )
    {
        var blobHashId = HashIdHelper.Parse(blobId);

        var userId = currentUser.IdOrNull;
        var project = await projectService.GetRawByIdAsync(projectId);
        if (!project.CanRead(userId)) throw new NotFoundException("Project not found");

        ByteRange? range = null;
        if (Request.Headers.TryGetValue("Range", out var rangeHeader))
        {
            range = ByteRange.FromHeaderValue(rangeHeader!);
        }

        var (stream, totalLength, clampedRange) = await blobTransferService.GetBlobAsync(
            project,
            blobHashId,
            range,
            cancellationToken
        );
        var responseLength = clampedRange.End - clampedRange.Start + 1;

        await using (stream)
        {
            var bufferingFeature = HttpContext.Features.Get<IHttpResponseBodyFeature>();
            bufferingFeature?.DisableBuffering();

            Response.StatusCode = range is null ? 200 : 206;
            Response.Headers.Append("Accept-Ranges", "bytes");
            Response.Headers.Append("Content-Type", "application/octet-stream");
            Response.Headers.Append("Content-Length", responseLength.ToString());
            if (range is not null)
            {
                Response.Headers.Append(
                    "Content-Range",
                    $"bytes {clampedRange.Start}-{clampedRange.End}/{totalLength}"
                );
            }
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                var encodedFileName = Uri.EscapeDataString(fileName);
                Response.Headers.Append(
                    "Content-Disposition",
                    $"attachment; filename*=UTF-8''{encodedFileName}"
                );
            }

            await stream.CopyToAsync(Response.Body, cancellationToken);
        }
    }

    public static async Task<DefaultTusConfiguration?> BlobUploads(HttpContext httpContext)
    {
        var projectId = GetProjectId(httpContext);
        var userId = httpContext.RequestServices.GetRequiredService<ICurrentUser>().IdOrNull;
        if (projectId is null || userId is null) return null;

        var projectService = httpContext.RequestServices.GetRequiredService<IProjectService>();
        try
        {
            var project = await projectService.GetRawByIdAsync(projectId.Value);
            if (!project.CanWrite(userId.Value)) return null;
            var blobTransferService = httpContext.RequestServices.GetRequiredService<IBlobTransferService>();
            return await blobTransferService.GetTusConfigurationAsync(project, userId.Value);
        }
        catch (NotFoundException)
        {
            return null;
        }
    }

    private static Guid? GetProjectId(HttpContext httpContext)
    {
        var projectIdStr = httpContext.GetRouteValue("projectId")?.ToString();
        return Guid.TryParse(projectIdStr, out var projectId) ? projectId : null;
    }
}