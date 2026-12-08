using Kalamak.Application.Centers;
using Kalamak.Contracts.Centers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1/centers")]
public sealed class CentersController : ControllerBase
{
    private readonly ICenterService _centers;
    public CentersController(ICenterService centers) => _centers = centers;

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _centers.SearchCentersAsync(query, page, pageSize, cancellationToken));

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var center = await _centers.GetCenterAsync(id, cancellationToken);
        return center is null ? NotFound() : Ok(center);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/services")]
    public async Task<IActionResult> GetServices(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _centers.GetServicesAsync(id, cancellationToken));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

}
