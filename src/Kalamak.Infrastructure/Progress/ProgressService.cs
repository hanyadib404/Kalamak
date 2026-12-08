using Kalamak.Application.Progress;
using Kalamak.Contracts.Progress;
using Kalamak.Domain;
using Kalamak.Domain.Appointments;
using Kalamak.Domain.Children;
using Kalamak.Domain.Audit;
using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kalamak.Infrastructure.Progress;

public sealed class ProgressService : IProgressService
{
    private readonly KalamakDbContext _db;
    public ProgressService(KalamakDbContext db) => _db = db;

    public async Task<IReadOnlyList<ChildEvaluationResponse>> GetEvaluationsAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default)
    {
        await EnsureReadAccessAsync(childId, userId, isPlatformAdmin, isSpecialist, cancellationToken);
        var items = await _db.ChildEvaluations.AsNoTracking()
            .Where(x => x.ChildId == childId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        await LogClinicalAccessAsync(userId, childId, "evaluations", "view", cancellationToken);
        var names = await SpecialistNamesAsync(items.Select(x => x.SpecialistId), cancellationToken);
        return items.Select(x => new ChildEvaluationResponse(
            x.Id, x.ChildId, x.SpecialistId, x.Summary, x.FindingsJson, x.CreatedAt,
            names.GetValueOrDefault(x.SpecialistId, string.Empty))).ToList();
    }

    public async Task<ChildEvaluationResponse> CreateEvaluationAsync(
        Guid childId, Guid specialistUserId, CreateEvaluationRequest request,
        CancellationToken cancellationToken = default)
    {
        var specialistId = await EnsureAssignedSpecialistAsync(
            childId, specialistUserId, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Summary))
            throw new ArgumentException("EVALUATION_SUMMARY_REQUIRED");
        try { System.Text.Json.JsonDocument.Parse(request.FindingsJson); }
        catch { throw new ArgumentException("INVALID_FINDINGS_JSON"); }

        var evaluation = new ChildEvaluation
        {
            ChildId = childId,
            SpecialistId = specialistId,
            Summary = request.Summary.Trim(),
            FindingsJson = request.FindingsJson
        };
        _db.ChildEvaluations.Add(evaluation);
        await _db.SaveChangesAsync(cancellationToken);
        await LogClinicalAccessAsync(specialistUserId, childId, "evaluations", "create", cancellationToken);
        var specialistName = (await SpecialistNamesAsync(new[] { specialistId }, cancellationToken))
            .GetValueOrDefault(specialistId, string.Empty);
        return new ChildEvaluationResponse(
            evaluation.Id, evaluation.ChildId, evaluation.SpecialistId,
            evaluation.Summary, evaluation.FindingsJson, evaluation.CreatedAt, specialistName);
    }

    public async Task<IReadOnlyList<TherapyGoalResponse>> GetGoalsAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default)
    {
        await EnsureReadAccessAsync(childId, userId, isPlatformAdmin, isSpecialist, cancellationToken);
        var items = await _db.TherapyGoals.AsNoTracking()
            .Where(x => x.ChildId == childId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        await LogClinicalAccessAsync(userId, childId, "goals", "view", cancellationToken);
        var names = await SpecialistNamesAsync(items.Select(x => x.SpecialistId), cancellationToken);
        return items.Select(x => new TherapyGoalResponse(
            x.Id, x.ChildId, x.SpecialistId, x.Title, x.Description,
            x.TargetDate, x.IsCompleted, x.CreatedAt,
            names.GetValueOrDefault(x.SpecialistId, string.Empty))).ToList();
    }

    public async Task<TherapyGoalResponse> CreateGoalAsync(
        Guid childId, Guid specialistUserId, CreateGoalRequest request,
        CancellationToken cancellationToken = default)
    {
        var specialistId = await EnsureAssignedSpecialistAsync(
            childId, specialistUserId, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentException("GOAL_TITLE_REQUIRED");

        var goal = new TherapyGoal
        {
            ChildId = childId,
            SpecialistId = specialistId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            TargetDate = request.TargetDate,
            IsCompleted = false
        };
        _db.TherapyGoals.Add(goal);
        await _db.SaveChangesAsync(cancellationToken);
        await LogClinicalAccessAsync(specialistUserId, childId, "goals", "create", cancellationToken);
        var goalSpecialist = (await SpecialistNamesAsync(new[] { specialistId }, cancellationToken))
            .GetValueOrDefault(specialistId, string.Empty);
        return new TherapyGoalResponse(
            goal.Id, goal.ChildId, goal.SpecialistId, goal.Title,
            goal.Description, goal.TargetDate, goal.IsCompleted, goal.CreatedAt, goalSpecialist);
    }

    public async Task<TherapyGoalResponse?> UpdateGoalAsync(
        Guid goalId, Guid specialistUserId, UpdateGoalRequest request,
        CancellationToken cancellationToken = default)
    {
        var goal = await _db.TherapyGoals.FirstOrDefaultAsync(x => x.Id == goalId, cancellationToken);
        if (goal is null) return null;
        await EnsureSpecialistOwnsRecordAsync(goal.ChildId, goal.SpecialistId, specialistUserId, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentException("GOAL_TITLE_REQUIRED");

        goal.Title = request.Title.Trim();
        goal.Description = request.Description.Trim();
        goal.TargetDate = request.TargetDate;
        goal.IsCompleted = request.IsCompleted;
        goal.MarkUpdated();
        await _db.SaveChangesAsync(cancellationToken);
        await LogClinicalAccessAsync(specialistUserId, goal.ChildId, "goals", "update", cancellationToken);
        return new TherapyGoalResponse(
            goal.Id, goal.ChildId, goal.SpecialistId, goal.Title,
            goal.Description, goal.TargetDate, goal.IsCompleted, goal.CreatedAt);
    }

    public async Task<IReadOnlyList<TherapyProgressResponse>> GetProgressAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default)
    {
        await EnsureReadAccessAsync(childId, userId, isPlatformAdmin, isSpecialist, cancellationToken);
        var items = await _db.TherapyProgress.AsNoTracking()
            .Where(x => x.ChildId == childId)
            .OrderByDescending(x => x.RecordedAt)
            .ToListAsync(cancellationToken);
        await LogClinicalAccessAsync(userId, childId, "progress", "view", cancellationToken);
        return items.Select(x => new TherapyProgressResponse(
            x.Id, x.ChildId, x.SpecialistId, x.AppointmentId,
            x.Score, x.Notes, x.RecordedAt)).ToList();
    }

    public async Task<TherapyProgressResponse> RecordProgressAsync(
        Guid childId, Guid specialistUserId, RecordProgressRequest request,
        CancellationToken cancellationToken = default)
    {
        var specialistId = await EnsureAssignedSpecialistAsync(
            childId, specialistUserId, cancellationToken);
        if (request.Score is < 0 or > 100)
            throw new ArgumentException("INVALID_PROGRESS_SCORE");

        if (request.AppointmentId.HasValue)
        {
            var validAppointment = await _db.Appointments.AsNoTracking().AnyAsync(x =>
                x.Id == request.AppointmentId.Value &&
                x.ChildId == childId &&
                x.SpecialistId == specialistId &&
                x.Status == AppointmentStatus.Completed,
                cancellationToken);
            if (!validAppointment) throw new InvalidOperationException("INVALID_PROGRESS_APPOINTMENT");
        }

        var progress = new TherapyProgress
        {
            ChildId = childId,
            SpecialistId = specialistId,
            AppointmentId = request.AppointmentId,
            Score = request.Score,
            Notes = request.Notes.Trim()
        };
        _db.TherapyProgress.Add(progress);
        await _db.SaveChangesAsync(cancellationToken);
        await LogClinicalAccessAsync(specialistUserId, childId, "progress", "create", cancellationToken);
        return new TherapyProgressResponse(
            progress.Id, progress.ChildId, progress.SpecialistId, progress.AppointmentId,
            progress.Score, progress.Notes, progress.RecordedAt);
    }

    public async Task<IReadOnlyList<SessionReportResponse>> GetReportsAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default)
    {
        await EnsureReadAccessAsync(childId, userId, isPlatformAdmin, isSpecialist, cancellationToken);
        var items = await _db.SessionReports.AsNoTracking()
            .Where(x => x.ChildId == childId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        await LogClinicalAccessAsync(userId, childId, "reports", "view", cancellationToken);
        var names = await SpecialistNamesAsync(items.Select(x => x.SpecialistId), cancellationToken);
        var appointmentIds = items.Select(x => x.AppointmentId).Distinct().ToList();
        var sessions = await _db.Appointments.AsNoTracking()
            .Where(x => appointmentIds.Contains(x.Id))
            .Select(x => new { x.Id, x.StartAtUtc, ServiceName = x.Service.NameAr })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        return items.Select(x =>
        {
            var session = sessions.GetValueOrDefault(x.AppointmentId);
            return new SessionReportResponse(
                x.Id, x.ChildId, x.SpecialistId, x.AppointmentId, x.Summary,
                // Private notes are for clinicians only; guardians never receive them.
                isPlatformAdmin || isSpecialist ? x.PrivateNotes : null,
                x.AttachmentUrl, x.CreatedAt,
                names.GetValueOrDefault(x.SpecialistId, string.Empty),
                session?.StartAtUtc, session?.ServiceName);
        }).ToList();
    }

    public async Task<SessionReportResponse> CreateReportAsync(
        Guid childId, Guid specialistUserId, CreateSessionReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var specialistId = await EnsureAssignedSpecialistAsync(
            childId, specialistUserId, cancellationToken);
        var validAppointment = await _db.Appointments.AsNoTracking().AnyAsync(x =>
            x.Id == request.AppointmentId &&
            x.ChildId == childId &&
            x.SpecialistId == specialistId &&
            x.Status == AppointmentStatus.Completed,
            cancellationToken);
        if (!validAppointment) throw new InvalidOperationException("INVALID_SESSION_APPOINTMENT");
        if (string.IsNullOrWhiteSpace(request.Summary))
            throw new ArgumentException("REPORT_SUMMARY_REQUIRED");
        // One report per session.
        if (await _db.SessionReports.AnyAsync(x => x.AppointmentId == request.AppointmentId, cancellationToken))
            throw new InvalidOperationException("SESSION_REPORT_EXISTS");

        var report = new SessionReport
        {
            ChildId = childId,
            SpecialistId = specialistId,
            AppointmentId = request.AppointmentId,
            Summary = request.Summary.Trim(),
            PrivateNotes = request.PrivateNotes?.Trim(),
            AttachmentUrl = request.AttachmentUrl
        };
        _db.SessionReports.Add(report);
        await _db.SaveChangesAsync(cancellationToken);
        await LogClinicalAccessAsync(specialistUserId, childId, "reports", "create", cancellationToken);
        var reportSpecialistName = (await SpecialistNamesAsync(new[] { specialistId }, cancellationToken))
            .GetValueOrDefault(specialistId, string.Empty);
        var reportSession = await _db.Appointments.AsNoTracking()
            .Where(x => x.Id == report.AppointmentId)
            .Select(x => new { x.StartAtUtc, ServiceName = x.Service.NameAr })
            .FirstOrDefaultAsync(cancellationToken);
        return new SessionReportResponse(
            report.Id, report.ChildId, report.SpecialistId, report.AppointmentId,
            report.Summary, report.PrivateNotes, report.AttachmentUrl, report.CreatedAt,
            reportSpecialistName, reportSession?.StartAtUtc, reportSession?.ServiceName);
    }

    public async Task<IReadOnlyList<HomeAssignmentResponse>> GetAssignmentsAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default)
    {
        await EnsureReadAccessAsync(childId, userId, isPlatformAdmin, isSpecialist, cancellationToken);
        var items = await _db.HomeAssignments.AsNoTracking()
            .Where(x => x.ChildId == childId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        await LogClinicalAccessAsync(userId, childId, "assignments", "view", cancellationToken);
        var names = await SpecialistNamesAsync(items.Select(x => x.SpecialistId), cancellationToken);
        return items.Select(x => new HomeAssignmentResponse(
            x.Id, x.ChildId, x.SpecialistId, x.Title, x.Instructions,
            x.DueDate, x.IsCompleted, x.CreatedAt,
            names.GetValueOrDefault(x.SpecialistId, string.Empty))).ToList();
    }

    public async Task<HomeAssignmentResponse> CreateAssignmentAsync(
        Guid childId, Guid specialistUserId, CreateAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var specialistId = await EnsureAssignedSpecialistAsync(
            childId, specialistUserId, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentException("ASSIGNMENT_TITLE_REQUIRED");

        var assignment = new HomeAssignment
        {
            ChildId = childId,
            SpecialistId = specialistId,
            Title = request.Title.Trim(),
            Instructions = request.Instructions.Trim(),
            DueDate = request.DueDate,
            IsCompleted = false
        };
        _db.HomeAssignments.Add(assignment);
        await _db.SaveChangesAsync(cancellationToken);
        await LogClinicalAccessAsync(specialistUserId, childId, "assignments", "create", cancellationToken);
        var assignmentSpecialist = (await SpecialistNamesAsync(new[] { specialistId }, cancellationToken))
            .GetValueOrDefault(specialistId, string.Empty);
        return new HomeAssignmentResponse(
            assignment.Id, assignment.ChildId, assignment.SpecialistId,
            assignment.Title, assignment.Instructions, assignment.DueDate,
            assignment.IsCompleted, assignment.CreatedAt, assignmentSpecialist);
    }

    public async Task<HomeAssignmentResponse?> CompleteAssignmentAsync(
        Guid assignmentId, Guid parentId, CompleteAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var assignment = await _db.HomeAssignments
            .FirstOrDefaultAsync(x => x.Id == assignmentId, cancellationToken);
        if (assignment is null) return null;
        var authorized = await _db.ChildGuardians.AsNoTracking().AnyAsync(x =>
            x.ChildId == assignment.ChildId &&
            x.UserId == parentId &&
            x.CanViewReports,
            cancellationToken);
        if (!authorized) throw new UnauthorizedAccessException("CHILD_ACCESS_DENIED");

        assignment.IsCompleted = request.IsCompleted;
        assignment.MarkUpdated();
        await _db.SaveChangesAsync(cancellationToken);
        await LogClinicalAccessAsync(parentId, assignment.ChildId, "assignments", "complete", cancellationToken);
        return new HomeAssignmentResponse(
            assignment.Id, assignment.ChildId, assignment.SpecialistId,
            assignment.Title, assignment.Instructions, assignment.DueDate,
            assignment.IsCompleted, assignment.CreatedAt);
    }

    private async Task EnsureReadAccessAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken)
    {
        if (isPlatformAdmin) return;
        var guardian = await _db.ChildGuardians.AsNoTracking().AnyAsync(x =>
            x.ChildId == childId && x.UserId == userId && x.CanViewReports,
            cancellationToken);
        var assigned = isSpecialist && await _db.Appointments.AsNoTracking().AnyAsync(x =>
            x.ChildId == childId &&
            x.Specialist != null &&
            x.Specialist.UserId == userId &&
            x.Status != AppointmentStatus.CancelledByParent &&
            x.Status != AppointmentStatus.CancelledByCenter,
            cancellationToken);
        if (!guardian && !assigned)
            throw new UnauthorizedAccessException("CHILD_ACCESS_DENIED");
    }

    private async Task<Guid> EnsureAssignedSpecialistAsync(
        Guid childId, Guid specialistUserId, CancellationToken cancellationToken)
    {
        var specialist = await _db.Specialists.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == specialistUserId && x.IsActive, cancellationToken);
        if (specialist is null) throw new UnauthorizedAccessException("SPECIALIST_NOT_FOUND");
        var assigned = await _db.Appointments.AsNoTracking().AnyAsync(x =>
            x.ChildId == childId &&
            x.SpecialistId == specialist.Id &&
            x.Status != AppointmentStatus.CancelledByParent &&
            x.Status != AppointmentStatus.CancelledByCenter,
            cancellationToken);
        if (!assigned) throw new UnauthorizedAccessException("CHILD_NOT_ASSIGNED");
        return specialist.Id;
    }

    private async Task EnsureSpecialistOwnsRecordAsync(
        Guid childId, Guid specialistId, Guid specialistUserId,
        CancellationToken cancellationToken)
    {
        var specialist = await _db.Specialists.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == specialistId && x.UserId == specialistUserId,
                cancellationToken);
        if (specialist is null)
            throw new UnauthorizedAccessException("CLINICAL_RECORD_DENIED");
    }

    private async Task<Dictionary<Guid, string>> SpecialistNamesAsync(
        IEnumerable<Guid> specialistIds, CancellationToken cancellationToken)
    {
        var ids = specialistIds.Distinct().ToList();
        return await _db.Specialists.AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.FullName, cancellationToken);
    }

    private async Task LogClinicalAccessAsync(
        Guid userId, Guid childId, string resource, string action,
        CancellationToken cancellationToken)
    {
        _db.SensitiveDataAccessLogs.Add(new SensitiveDataAccessLog
        {
            ActorUserId = userId,
            ChildId = childId,
            Resource = $"children/{resource}",
            Action = action
        });
        await _db.SaveChangesAsync(cancellationToken);
    }
}
