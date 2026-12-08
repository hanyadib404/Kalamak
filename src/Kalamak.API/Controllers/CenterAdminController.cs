using System.Security.Claims;
using Kalamak.Application.Centers;
using Kalamak.Application.Social;
using Kalamak.Contracts.Appointments;
using Kalamak.Contracts.Auth;
using Kalamak.Contracts.Centers;
using Kalamak.Contracts.Children;
using Kalamak.Contracts.Social;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1/center-admin")]
[Authorize(Policy = "CenterAdminOnly")]
public sealed class CenterAdminController : ControllerBase
{
    private readonly ICenterService _centers;
    private readonly ICenterAdminCareService _care;
    private readonly ISocialService _social;
    public CenterAdminController(
        ICenterService centers, ICenterAdminCareService care, ISocialService social)
    {
        _centers = centers;
        _care = care;
        _social = social;
    }

    [HttpPost("posts")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6_000_000)]
    [ProducesResponseType<PostResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreatePost(
        [FromForm] string text,
        [FromForm] string whatsappNumber,
        [FromForm] IFormFile? image,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        if (image is { Length: > 5_242_880 })
            return BadRequest(new { code = "INVALID_POST_IMAGE_SIZE" });

        byte[]? imageContent = null;
        if (image is not null)
        {
            await using var memoryStream = new MemoryStream();
            await image.CopyToAsync(memoryStream, cancellationToken);
            imageContent = memoryStream.ToArray();
        }

        try
        {
            var post = await _social.CreateCenterAdminPostAsync(
                userId.Value,
                new CreateCenterAdminPostRequest(text, whatsappNumber),
                imageContent,
                image?.ContentType,
                cancellationToken);
            return Created($"/api/v1/posts/{post.Id}", post);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { code = exception.Message });
        }
    }

    [HttpGet("parents")]
    public async Task<IActionResult> GetParents(CancellationToken cancellationToken)
        => Ok(await _care.GetParentsAsync(cancellationToken));

    [HttpPost("parents")]
    [ProducesResponseType<ManagedAccountResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateParent(
        CreateManagedAccountRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var account = await _care.CreateParentAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetParents), account);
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

    [HttpGet("parents/{parentId:guid}/children")]
    public async Task<IActionResult> GetChildren(
        Guid parentId, CancellationToken cancellationToken)
    {
        var actorId = GetUserId();
        if (!actorId.HasValue) return Unauthorized();
        try
        {
            return Ok(await _care.GetChildrenForParentAsync(actorId.Value, parentId, cancellationToken));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { code = exception.Message });
        }
    }

    [HttpPost("parents/{parentId:guid}/children")]
    [ProducesResponseType<ChildResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateChild(
        Guid parentId, CreateChildRequest request, CancellationToken cancellationToken)
    {
        var actorId = GetUserId();
        if (!actorId.HasValue) return Unauthorized();
        try
        {
            var child = await _care.CreateChildAsync(actorId.Value, parentId, request, cancellationToken);
            return CreatedAtAction(nameof(GetChildren), new { parentId }, child);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { code = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new { code = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { code = exception.Message });
        }
    }

    [HttpPost("{centerId:guid}/specialists")]
    public async Task<IActionResult> CreateSpecialist(
        Guid centerId, CreateManagedSpecialistRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var specialist = await _care.CreateSpecialistAsync(
                centerId, userId.Value, request, cancellationToken);
            return Created($"/api/v1/specialists/{specialist.Specialist.Id}", specialist);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { code = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { code = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { code = exception.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "CENTER_ACCESS_DENIED" });
        }
    }

    [HttpPost("{centerId:guid}/services")]
    public async Task<IActionResult> CreateService(
        Guid centerId, CreateServiceRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        var service = await _centers.CreateServiceAsync(
            centerId, userId.Value, false, request, cancellationToken);
        return Ok(service);
    }

    [HttpPut("schedules/{specialistId:guid}")]
    public async Task<IActionResult> UpsertSchedule(
        Guid specialistId, UpsertScheduleRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var schedule = await _centers.UpsertScheduleAsync(
                specialistId, userId.Value, false, request, cancellationToken);
            return Ok(schedule);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { code = exception.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "CENTER_ACCESS_DENIED" });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { code = exception.Message });
        }
    }

    [HttpPost("appointments")]
    [ProducesResponseType<AppointmentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ScheduleAppointment(
        ScheduleAppointmentRequest request, CancellationToken cancellationToken)
    {
        var actorId = GetUserId();
        if (!actorId.HasValue) return Unauthorized();
        try
        {
            var appointment = await _care.ScheduleAppointmentAsync(actorId.Value, request, cancellationToken);
            return Created($"/api/v1/appointments/{appointment.Id}", appointment);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "CHILD_BOOKING_DENIED" });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { code = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { code = exception.Message });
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
