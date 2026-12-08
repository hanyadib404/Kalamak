using System.Security.Claims;
using Kalamak.Application.Progress;
using Kalamak.Contracts.Progress;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kalamak.API.Controllers;

[ApiController]
[Route("api/v1/children/{childId:guid}")]
[Authorize]
public sealed class ProgressController : ControllerBase
{
    private readonly IProgressService _progress;
    public ProgressController(IProgressService progress) => _progress = progress;

    [HttpGet("evaluations")]
    public async Task<IActionResult> Evaluations(Guid childId, CancellationToken cancellationToken)
        => await Access(() => _progress.GetEvaluationsAsync(
            childId, GetUserId()!.Value, User.IsInRole("PlatformAdmin"),
            User.IsInRole("Specialist"), cancellationToken));

    [Authorize(Policy = "SpecialistOnly")]
    [HttpPost("evaluations")]
    public async Task<IActionResult> CreateEvaluation(
        Guid childId, CreateEvaluationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _progress.CreateEvaluationAsync(
                childId, GetUserId()!.Value, request, cancellationToken);
            return Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException exception) { return BadRequest(new { code = exception.Message }); }
    }

    [HttpGet("progress")]
    public async Task<IActionResult> Progress(Guid childId, CancellationToken cancellationToken)
        => await Access(() => _progress.GetProgressAsync(
            childId, GetUserId()!.Value, User.IsInRole("PlatformAdmin"),
            User.IsInRole("Specialist"), cancellationToken));

    [Authorize(Policy = "SpecialistOnly")]
    [HttpPost("progress")]
    public async Task<IActionResult> RecordProgress(
        Guid childId, RecordProgressRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _progress.RecordProgressAsync(
                childId, GetUserId()!.Value, request, cancellationToken);
            return Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException exception) { return Conflict(new { code = exception.Message }); }
        catch (ArgumentException exception) { return BadRequest(new { code = exception.Message }); }
    }

    [HttpGet("goals")]
    public async Task<IActionResult> Goals(Guid childId, CancellationToken cancellationToken)
        => await Access(() => _progress.GetGoalsAsync(
            childId, GetUserId()!.Value, User.IsInRole("PlatformAdmin"),
            User.IsInRole("Specialist"), cancellationToken));

    [Authorize(Policy = "SpecialistOnly")]
    [HttpPost("goals")]
    public async Task<IActionResult> CreateGoal(
        Guid childId, CreateGoalRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _progress.CreateGoalAsync(
                childId, GetUserId()!.Value, request, cancellationToken);
            return Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException exception) { return BadRequest(new { code = exception.Message }); }
    }

    /// <summary>The goal's own specialist edits it or marks it achieved.</summary>
    [Authorize(Policy = "SpecialistOnly")]
    [HttpPut("/api/v1/goals/{goalId:guid}")]
    public async Task<IActionResult> UpdateGoal(
        Guid goalId, UpdateGoalRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _progress.UpdateGoalAsync(
                goalId, GetUserId()!.Value, request, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException exception) { return BadRequest(new { code = exception.Message }); }
    }

    [HttpGet("reports")]
    public async Task<IActionResult> Reports(Guid childId, CancellationToken cancellationToken)
        => await Access(() => _progress.GetReportsAsync(
            childId, GetUserId()!.Value, User.IsInRole("PlatformAdmin"),
            User.IsInRole("Specialist"), cancellationToken));

    [Authorize(Policy = "SpecialistOnly")]
    [HttpPost("reports")]
    public async Task<IActionResult> CreateReport(
        Guid childId, CreateSessionReportRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _progress.CreateReportAsync(
                childId, GetUserId()!.Value, request, cancellationToken);
            return Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException exception) { return Conflict(new { code = exception.Message }); }
        catch (ArgumentException exception) { return BadRequest(new { code = exception.Message }); }
    }

    [HttpGet("assignments")]
    public async Task<IActionResult> Assignments(Guid childId, CancellationToken cancellationToken)
        => await Access(() => _progress.GetAssignmentsAsync(
            childId, GetUserId()!.Value, User.IsInRole("PlatformAdmin"),
            User.IsInRole("Specialist"), cancellationToken));

    [Authorize(Policy = "SpecialistOnly")]
    [HttpPost("assignments")]
    public async Task<IActionResult> CreateAssignment(
        Guid childId, CreateAssignmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _progress.CreateAssignmentAsync(
                childId, GetUserId()!.Value, request, cancellationToken);
            return Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException exception) { return BadRequest(new { code = exception.Message }); }
    }

    [Authorize(Policy = "ParentOnly")]
    [HttpPost("/api/v1/assignments/{assignmentId:guid}/complete")]
    public async Task<IActionResult> CompleteAssignment(
        Guid assignmentId, CompleteAssignmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _progress.CompleteAssignmentAsync(
                assignmentId, GetUserId()!.Value, request, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    private async Task<IActionResult> Access<T>(Func<Task<IReadOnlyList<T>>> operation)
    {
        try { return Ok(await operation()); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    private Guid? GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
