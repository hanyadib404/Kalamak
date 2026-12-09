using System.Security.Claims;
using Kalamak.Application.Appointments;
using Kalamak.Contracts.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1/appointments")]
[Authorize]
public sealed class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointments;
    public AppointmentsController(IAppointmentService appointments) => _appointments = appointments;

    [Authorize(Policy = "CenterAdminOnly")]
    [HttpPost("available-slots")]
    public async Task<IActionResult> AvailableSlots(
        AvailableSlotsRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        var slots = await _appointments.GetAvailableSlotsAsync(userId.Value, request, cancellationToken);
        return Ok(slots);
    }

    [HttpGet("my")]
    public async Task<IActionResult> My(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        if (from.HasValue && to.HasValue && to <= from) return BadRequest("'to' must be after 'from'.");
        // Center staff manage the whole (single) center, so their calendar holds every appointment.
        if (User.IsInRole("CenterAdmin") || User.IsInRole("Receptionist"))
            return Ok(await _appointments.GetCenterAppointmentsAsync(page, pageSize, from, to, cancellationToken));
        var appointments = await _appointments.GetMyAppointmentsAsync(
            userId.Value, User.IsInRole("Specialist"), page, pageSize, from, to, cancellationToken);
        return Ok(appointments);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var appointment = await _appointments.GetAsync(
                id, userId.Value, User.IsInRole("PlatformAdmin"), cancellationToken);
            return appointment is null ? NotFound() : Ok(appointment);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "APPOINTMENT_ACCESS_DENIED" });
        }
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(
        Guid id,
        CancelAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var isCenterStaff = User.IsInRole("CenterAdmin") ||
                User.IsInRole("Receptionist");
            var appointment = await _appointments.CancelAsync(
                id, userId.Value, isCenterStaff, request, cancellationToken);
            return appointment is null ? NotFound() : Ok(appointment);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "APPOINTMENT_ACCESS_DENIED" });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { code = exception.Message });
        }
    }

    [HttpPost("{id:guid}/reschedule")]
    public async Task<IActionResult> Reschedule(
        Guid id,
        RescheduleAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        try
        {
            var isCenterStaff = User.IsInRole("CenterAdmin") ||
                User.IsInRole("Receptionist");
            var appointment = await _appointments.RescheduleAsync(
                id, userId.Value, isCenterStaff, request, cancellationToken);
            return appointment is null ? NotFound() : Ok(appointment);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { code = exception.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = "APPOINTMENT_ACCESS_DENIED" });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { code = exception.Message });
        }
    }

    [Authorize(Policy = "CenterStaff")]
    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(
        Guid id,
        ConfirmAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        var isCenterStaff = User.IsInRole("CenterAdmin") || User.IsInRole("Receptionist");
        var appointment = await _appointments.ConfirmAsync(
            id, userId.Value, isCenterStaff, request, cancellationToken);
        return appointment is null ? NotFound() : Ok(appointment);
    }

    [Authorize(Policy = "CenterStaff")]
    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> Complete(
        Guid id,
        CompleteAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Unauthorized();
        var isCenterStaff = User.IsInRole("CenterAdmin") || User.IsInRole("Receptionist");
        var appointment = await _appointments.CompleteAsync(
            id, userId.Value, isCenterStaff, request, cancellationToken);
        return appointment is null ? NotFound() : Ok(appointment);
    }

    private Guid? GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
