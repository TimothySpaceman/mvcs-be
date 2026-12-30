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
    IProjectAccessService projectAccess,
    IBlobTransferService blobTransferService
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

        var project = await projectAccess.GetReadableAsync(projectId);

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
        var services = httpContext.RequestServices;
        var projectId = GetProjectId(httpContext);
        var userId = services.GetRequiredService<ICurrentUser>().IdOrNull;
        if (projectId is null || userId is null) return null;

        try
        {
            var projectAccess = services.GetRequiredService<IProjectAccessService>();
            var project = await projectAccess.GetForMemberAsync(projectId.Value);
            projectAccess.EnsureCanWrite(project, "You cannot upload files to this project");

            var blobTransferService = services.GetRequiredService<IBlobTransferService>();
            return await blobTransferService.GetTusConfigurationAsync(project, userId.Value);
        }
        catch (Exception ex) when (ex is NotFoundException or ForbiddenException)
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