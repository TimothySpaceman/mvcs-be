using Lib.Modules.Storages.DTOs;
using Lib.Modules.Storages.Entities;
using Lib.Modules.Storages.Services;
using Lib.Shared.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lib.Modules.Storages.Controllers;

[Authorize]
[ApiController]
[Route("api/storages")]
public class StorageController(
    IStorageService storageService,
    IStorageAccessService storageAccess,
    ICurrentUser currentUser
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<StorageDto>>> GetAll()
    {
        var userId = currentUser.Id;
        var result = await storageService.GetAllByUserIdAsync(userId);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StorageDto>> GetById(Guid id)
    {
        var storage = await storageAccess.GetReadableAsync(id);
        return Ok(StorageDto.FromStorage(storage, currentUser.Id));
    }

    [HttpPost]
    public async Task<ActionResult<StorageDto>> Create([FromBody] StorageCreateDto dto)
    {
        var userId = currentUser.Id;
        var result = await storageService.CreateAsync(userId, dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<StorageDto>> Update(Guid id, [FromBody] StorageUpdateDto dto)
    {
        var storage = await storageAccess.GetReadableAsync(id);
        var userId = currentUser.Id;
        storageAccess.EnsureOwner(storage, "You cannot edit this storage");

        var updated = await storageService.UpdateAsync(id, dto, userId);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var storage = await storageAccess.GetReadableAsync(id);
        storageAccess.EnsureOwner(storage, "You cannot delete this storage");

        await storageService.DeleteAsync(id);
        return NoContent();
    }

    [HttpGet("{id:guid}/config")]
    public async Task<ActionResult<StorageConfigDto>> GetConfig(Guid id)
    {
        var storage = await storageAccess.GetReadableAsync(id);
        storageAccess.EnsureOwner(storage, "You cannot configure this storage");

        var result = await storageService.GetConfigAsync(id);
        return Ok(result);
    }

    [HttpPatch("{id:guid}/config")]
    public async Task<ActionResult> UpdateConfig(Guid id, [FromBody] StorageUpdateConfigDto dto)
    {
        var storage = await storageAccess.GetReadableAsync(id);
        storageAccess.EnsureOwner(storage, "You cannot configure this storage");

        await storageService.UpdateConfigAsync(id, dto);
        return NoContent();
    }

    [Authorize]
    [HttpGet("{id:guid}/members")]
    public async Task<ActionResult<List<StorageMemberDto>>> GetMembers(
        Guid id,
        [FromQuery] List<StorageAccessLevel>? accessLevels = null
    )
    {
        var storage = await storageAccess.GetReadableAsync(id);

        var members = storage.AccessEntries
            .Select(a => new StorageMemberDto(
                a.UserId,
                a.IsOwner ? StorageAccessLevel.Owner : StorageAccessLevel.Write
            ));

        if (accessLevels is { Count: > 0 })
        {
            members = members.Where(m => accessLevels.Contains(m.AccessLevel));
        }

        return Ok(members.ToList());
    }

    [HttpPut("{id:guid}/access/{targetUserId:guid}")]
    public async Task<ActionResult> GrantAccess(Guid id, Guid targetUserId, [FromBody] StorageGrantAccessDto dto)
    {
        var storage = await storageAccess.GetReadableAsync(id);
        storageAccess.EnsureOwner(storage, "You cannot manage access for this storage");

        await storageService.GrantAccessAsync(id, dto with { UserId = targetUserId });
        return NoContent();
    }

    [HttpDelete("{id:guid}/access/{targetUserId:guid}")]
    public async Task<ActionResult> RevokeAccess(Guid id, Guid targetUserId)
    {
        var storage = await storageAccess.GetReadableAsync(id);
        storageAccess.EnsureOwner(storage, "You cannot manage access for this storage");

        await storageService.RevokeAccessAsync(id, targetUserId);
        return NoContent();
    }
}