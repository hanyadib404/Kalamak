using System.Security.Claims;
using Kalamak.Application.Social;
using Kalamak.Contracts.Social;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class SocialController : ControllerBase
{
    private readonly ISocialService _social;
    public SocialController(ISocialService social) => _social = social;

    [AllowAnonymous]
    [HttpGet("feed")]
    public async Task<IActionResult> Feed(
        [FromQuery] Guid? groupId,
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        return Ok(await _social.GetFeedAsync(userId, groupId, query, page, pageSize, cancellationToken));
    }

    [AllowAnonymous]
    [HttpGet("posts/{id:guid}")]
    public async Task<IActionResult> GetPost(Guid id, CancellationToken cancellationToken)
    {
        var post = await _social.GetPostAsync(id, GetUserId(), cancellationToken);
        return post is null ? NotFound() : Ok(post);
    }

    [Authorize(Policy = "ParentOnly")]
    [HttpPut("posts/{id:guid}")]
    public async Task<IActionResult> UpdatePost(
        Guid id, UpdatePostRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var post = await _social.UpdatePostAsync(id, userId.Value, request, cancellationToken);
            return post is null ? NotFound() : Ok(post);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "POST_EDIT_DENIED" });
        }
    }

    [Authorize]
    [HttpDelete("posts/{id:guid}")]
    public async Task<IActionResult> DeletePost(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            return await _social.DeletePostAsync(
                id, userId.Value, User.IsInRole("PlatformAdmin"), cancellationToken)
                ? NoContent()
                : NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "POST_DELETE_DENIED" });
        }
    }

    [Authorize(Policy = "ParentOnly")]
    [HttpPost("posts/{id:guid}/like")]
    public async Task<IActionResult> ToggleLike(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        var liked = await _social.ToggleLikeAsync(id, userId.Value, cancellationToken);
        return liked ? Ok(new { liked = true }) : Ok(new { liked = false });
    }

    [AllowAnonymous]
    [HttpGet("posts/{id:guid}/comments")]
    public async Task<IActionResult> GetComments(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _social.GetCommentsAsync(id, page, pageSize, cancellationToken));

    [Authorize(Policy = "ParentOnly")]
    [HttpPost("posts/{id:guid}/comments")]
    public async Task<IActionResult> CreateComment(
        Guid id,
        CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var comment = await _social.CreateCommentAsync(id, userId.Value, request, cancellationToken);
            return Ok(comment);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { code = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { code = exception.Message });
        }
    }

    [Authorize(Policy = "ParentOnly")]
    [HttpPut("comments/{id:guid}")]
    public async Task<IActionResult> UpdateComment(
        Guid id,
        UpdateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var comment = await _social.UpdateCommentAsync(id, userId.Value, request, cancellationToken);
            return comment is null ? NotFound() : Ok(comment);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "COMMENT_EDIT_DENIED" });
        }
    }

    [Authorize]
    [HttpDelete("comments/{id:guid}")]
    public async Task<IActionResult> DeleteComment(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            return await _social.DeleteCommentAsync(
                id, userId.Value, User.IsInRole("PlatformAdmin"), cancellationToken)
                ? NoContent()
                : NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "COMMENT_DELETE_DENIED" });
        }
    }

    [AllowAnonymous]
    [HttpGet("groups")]
    public async Task<IActionResult> Groups(
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _social.GetGroupsAsync(query, page, pageSize, cancellationToken));

    [Authorize(Policy = "ParentOnly")]
    [HttpPost("groups/{id:guid}/join")]
    public async Task<IActionResult> JoinGroup(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        var joined = await _social.JoinGroupAsync(id, userId.Value, cancellationToken);
        return joined ? NoContent() : NotFound();
    }

    [Authorize(Policy = "ParentOnly")]
    [HttpPost("groups/{id:guid}/leave")]
    public async Task<IActionResult> LeaveGroup(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        var left = await _social.LeaveGroupAsync(id, userId.Value, cancellationToken);
        return left ? NoContent() : NotFound();
    }

    [Authorize(Policy = "ParentOnly")]
    [HttpPost("posts/{id:guid}/reports")]
    public async Task<IActionResult> ReportPost(
        Guid id,
        ReportPostRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var reportId = await _social.ReportPostAsync(id, userId.Value, request, cancellationToken);
            return Ok(new { id = reportId });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { code = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { code = exception.Message });
        }
    }

    private Guid? GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
