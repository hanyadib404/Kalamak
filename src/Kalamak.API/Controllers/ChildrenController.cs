using System.Security.Claims;
using Kalamak.Application.Children;
using Kalamak.Contracts.Children;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1/children")]
[Authorize]
public sealed class ChildrenController : ControllerBase
{
    private readonly IChildService _children;
    public ChildrenController(IChildService children) => _children = children;

    [Authorize(Policy = "ParentOnly")]
    [HttpGet]
    public async Task<IActionResult> GetMyChildren(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        var children = await _children.GetMyChildrenAsync(userId.Value, cancellationToken);
        return Ok(children);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ChildResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var child = await _children.GetAsync(
                id,
                userId.Value,
                User.IsInRole("PlatformAdmin"),
                User.IsInRole("Specialist"),
                cancellationToken);
            return child is null ? NotFound() : Ok(child);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "CHILD_ACCESS_DENIED" });
        }
    }

    [Authorize(Policy = "ParentOnly")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateChildRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var child = await _children.UpdateAsync(id, userId.Value, request, cancellationToken);
            return child is null ? NotFound() : Ok(child);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "CHILD_ACCESS_DENIED" });
        }
    }

    [Authorize(Policy = "ParentOnly")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            return await _children.DeleteAsync(id, userId.Value, cancellationToken)
                ? NoContent()
                : NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "CHILD_ACCESS_DENIED" });
        }
    }

    [Authorize(Policy = "ParentOnly")]
    [HttpGet("{id:guid}/guardians")]
    public async Task<IActionResult> GetGuardians(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var guardians = await _children.GetGuardiansAsync(id, userId.Value, cancellationToken);
            return Ok(guardians);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "CHILD_ACCESS_DENIED" });
        }
    }

    [Authorize(Policy = "ParentOnly")]
    [HttpPost("{id:guid}/guardians")]
    public async Task<IActionResult> AddGuardian(Guid id, AddGuardianRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var guardian = await _children.AddGuardianAsync(id, userId.Value, request, cancellationToken);
            return guardian is null ? NotFound() : Ok(guardian);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "CHILD_ACCESS_DENIED" });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { code = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { code = exception.Message });
        }
    }

    private Guid? GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
