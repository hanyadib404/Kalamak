using System.Security.Claims;
using Kalamak.Application.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1/center-admin")]
[Authorize(Policy = "CenterAdminOnly")]
public sealed class CenterAdministrationController : ControllerBase
{
    private readonly IAdministrationService _admin;
    public CenterAdministrationController(IAdministrationService admin) => _admin = admin;

    [HttpGet("{centerId:guid}/dashboard")]
    public async Task<IActionResult> Dashboard(Guid centerId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var dashboard = await _admin.GetCenterDashboardAsync(
                centerId, userId.Value, cancellationToken);
            return Ok(dashboard);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "CENTER_ACCESS_DENIED" });
        }
    }

    [HttpGet("{centerId:guid}/reports")]
    public async Task<IActionResult> Reports(Guid centerId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var dashboard = await _admin.GetCenterDashboardAsync(
                centerId, userId.Value, cancellationToken);
            return Ok(dashboard);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "CENTER_ACCESS_DENIED" });
        }
    }

    private Guid? GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
