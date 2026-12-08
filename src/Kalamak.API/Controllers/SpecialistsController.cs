using Kalamak.Application.Centers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1/specialists")]
public sealed class SpecialistsController : ControllerBase
{
    private readonly ICenterService _centers;
    public SpecialistsController(ICenterService centers) => _centers = centers;

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] Guid? centerId,
        [FromQuery] Guid? serviceId,
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _centers.SearchSpecialistsAsync(
            centerId, serviceId, query, page, pageSize, cancellationToken));

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var specialist = await _centers.GetSpecialistAsync(id, cancellationToken);
        return specialist is null ? NotFound() : Ok(specialist);
    }
}
