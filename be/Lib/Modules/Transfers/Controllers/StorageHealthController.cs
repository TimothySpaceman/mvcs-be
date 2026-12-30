using Lib.Modules.Storages.Services;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Services;
using Lib.Shared.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Lib.Modules.Transfers.Controllers;

[ApiController]
[Route("api/storages")]
public class StorageHealthController(
    IStorageService storageService,
    ITransferService transferService,
    ICurrentUser currentUser
) : ControllerBase
{
    [HttpGet("{storageId:guid}/health")]
    public async Task<ActionResult<StorageHealthDto>> GetStorageHealth(
        [FromRoute] Guid storageId,
        CancellationToken cancellationToken
    )
    {
        var storage = await storageService.GetRawByIdAsync(storageId);
        var userId = currentUser.IdOrNull;

        if (!storage.CanRead(userId))
        {
            return NotFound(new
            {
                message = "Storage not found"
            });
        }

        var health = await transferService.GetStorageHealthAsync(storage, cancellationToken);
        return Ok(health);
    }
}