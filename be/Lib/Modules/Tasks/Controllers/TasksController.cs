using Lib.Modules.Projects.Services;
using Lib.Modules.Tasks.DTOs;
using Lib.Modules.Tasks.Repositories;
using Lib.Modules.Tasks.Services;
using Lib.Shared.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lib.Modules.Tasks.Controllers;

[Authorize]
[ApiController]
[Route("api/projects")]
public class TasksController(
    IProjectAccessService projectAccess,
    ITaskService taskService,
    ICurrentUser currentUser
) : ControllerBase
{
    [HttpGet("{projectId:guid}/tasks")]
    public async Task<ActionResult<List<TaskDto>>> GetAll(
        [FromRoute] Guid projectId,
        [FromQuery] Guid? assignedUserId,
        [FromQuery] Entities.TaskStatus? status
    )
    {
        await projectAccess.GetForMemberAsync(projectId);

        var tasks = await taskService.GetAllAsync(new TaskFilter
        {
            ProjectId = projectId,
            AssignedUserId = assignedUserId,
            Status = status
        });

        return Ok(tasks);
    }

    [HttpGet("{projectId:guid}/tasks/{taskId:guid}")]
    public async Task<ActionResult<TaskDto>> GetById(
        [FromRoute] Guid projectId,
        [FromRoute] Guid taskId
    )
    {
        await projectAccess.GetForMemberAsync(projectId);
        return Ok(await taskService.GetByIdAsync(projectId, taskId));
    }

    [HttpPost("{projectId:guid}/tasks")]
    public async Task<ActionResult<TaskDto>> Create(
        [FromRoute] Guid projectId,
        [FromBody] CreateTaskDto dto
    )
    {
        await EnsureCanManageTasksAsync(projectId);
        return Ok(await taskService.CreateAsync(projectId, currentUser.Id, dto));
    }

    [HttpPatch("{projectId:guid}/tasks/{taskId:guid}")]
    public async Task<ActionResult<TaskDto>> Update(
        [FromRoute] Guid projectId,
        [FromRoute] Guid taskId,
        [FromBody] UpdateTaskDto dto
    )
    {
        await EnsureCanManageTasksAsync(projectId);
        return Ok(await taskService.UpdateAsync(projectId, taskId, dto));
    }

    [HttpPost("{projectId:guid}/tasks/{taskId:guid}/assignments")]
    public async Task<ActionResult> Assign(
        [FromRoute] Guid projectId,
        [FromRoute] Guid taskId,
        [FromBody] TaskAssignmentDto dto
    )
    {
        await EnsureCanManageTasksAsync(projectId);
        await taskService.AssignUserAsync(projectId, taskId, dto.UserId);
        return NoContent();
    }

    [HttpDelete("{projectId:guid}/tasks/{taskId:guid}/assignments/{userId:guid}")]
    public async Task<ActionResult> Unassign(
        [FromRoute] Guid projectId,
        [FromRoute] Guid taskId,
        [FromRoute] Guid userId
    )
    {
        await EnsureCanManageTasksAsync(projectId);
        await taskService.UnassignUserAsync(projectId, taskId, userId);
        return NoContent();
    }

    [HttpDelete("{projectId:guid}/tasks/{taskId:guid}")]
    public async Task<ActionResult> Delete(
        [FromRoute] Guid projectId,
        [FromRoute] Guid taskId
    )
    {
        await EnsureCanManageTasksAsync(projectId);
        await taskService.DeleteAsync(projectId, taskId);
        return NoContent();
    }

    private async Task EnsureCanManageTasksAsync(Guid projectId)
    {
        var project = await projectAccess.GetForMemberAsync(projectId);
        projectAccess.EnsureCanWrite(project, "You cannot manage tasks for this project");
    }
}
