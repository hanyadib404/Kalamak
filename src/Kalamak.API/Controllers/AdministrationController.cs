using System.Security.Claims;
using Kalamak.Application.Admin;
using Kalamak.Contracts.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = "PlatformAdminOnly")]
public sealed class AdministrationController : ControllerBase
{
    private readonly IAdministrationService _admin;
    public AdministrationController(IAdministrationService admin) => _admin = admin;

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
        => Ok(await _admin.GetPlatformDashboardAsync(cancellationToken));

    [HttpGet("users")]
    public async Task<IActionResult> Users(
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _admin.GetUsersAsync(query, page, pageSize, cancellationToken));

    [HttpPut("users/{userId:guid}/roles")]
    public async Task<IActionResult> SetRoles(
        Guid userId,
        SetUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _admin.SetUserRolesAsync(userId, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { code = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { code = exception.Message });
        }
    }

    [HttpGet("moderation")]
    public async Task<IActionResult> Moderation(CancellationToken cancellationToken)
        => Ok(await _admin.GetModerationQueueAsync(cancellationToken));

    [HttpPost("moderation/reports/{reportId:guid}/resolve")]
    public async Task<IActionResult> ResolveReport(
        Guid reportId,
        ResolvePostReportRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        var resolved = await _admin.ResolvePostReportAsync(
            reportId, userId.Value, request, cancellationToken);
        return resolved ? NoContent() : NotFound();
    }

    [HttpGet("settings")]
    public async Task<IActionResult> Settings(CancellationToken cancellationToken)
        => Ok(await _admin.GetSettingsAsync(cancellationToken));

    [HttpPut("settings/{key}")]
    public async Task<IActionResult> UpdateSetting(
        string key,
        UpdateSystemSettingRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var setting = await _admin.UpdateSettingAsync(
                key, userId.Value, request, cancellationToken);
            return setting is null ? NotFound() : Ok(setting);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { code = exception.Message });
        }
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> AuditLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
        => Ok(await _admin.GetAuditLogsAsync(page, pageSize, cancellationToken));

    private Guid? GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
