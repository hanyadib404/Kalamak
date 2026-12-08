using Kalamak.Application.Centers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1/admin/centers")]
[Authorize(Policy = "PlatformAdminOnly")]
public sealed class AdminCentersController : ControllerBase
{
    private readonly ICenterService _centers;
    public AdminCentersController(ICenterService centers) => _centers = centers;

    [HttpPost("{centerId:guid}/approve")]
    public async Task<IActionResult> Approve(Guid centerId, CancellationToken cancellationToken)
    {
        var center = await _centers.ApproveCenterAsync(centerId, cancellationToken);
        return center is null ? NotFound() : Ok(center);
    }
}
