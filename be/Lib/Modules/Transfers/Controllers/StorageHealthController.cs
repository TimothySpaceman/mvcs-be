using Lib.Modules.Storages.Services;
using Lib.Modules.Transfers.DTOs;
using Lib.Modules.Transfers.Services;
using Microsoft.AspNetCore.Mvc;

namespace Lib.Modules.Transfers.Controllers;

[ApiController]
[Route("api/storages")]
public class StorageHealthController(
    IStorageAccessService storageAccess,
    ITransferService transferService
) : ControllerBase
{
    [HttpGet("{storageId:guid}/health")]
    public async Task<ActionResult<StorageHealthDto>> GetStorageHealth(
        [FromRoute] Guid storageId,
        CancellationToken cancellationToken
    )
    {
        var storage = await storageAccess.GetReadableAsync(storageId);

        var health = await transferService.GetStorageHealthAsync(storage, cancellationToken);
        return Ok(health);
    }
}