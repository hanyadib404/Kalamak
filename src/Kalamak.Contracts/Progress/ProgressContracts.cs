namespace Kalamak.Contracts.Progress;

public sealed record ChildEvaluationResponse(
    Guid Id,
    Guid ChildId,
    Guid SpecialistId,
    string Summary,
    string FindingsJson,
    DateTimeOffset CreatedAt,
    string SpecialistName = "");

public sealed record CreateEvaluationRequest(
    string Summary,
    string FindingsJson);

public sealed record TherapyGoalResponse(
    Guid Id,
    Guid ChildId,
    Guid SpecialistId,
    string Title,
    string Description,
    DateOnly? TargetDate,
    bool IsCompleted,
    DateTimeOffset CreatedAt,
    string SpecialistName = "");

public sealed record CreateGoalRequest(
    string Title,
    string Description,
    DateOnly? TargetDate);

public sealed record UpdateGoalRequest(
    string Title,
    string Description,
    DateOnly? TargetDate,
    bool IsCompleted);

public sealed record TherapyProgressResponse(
    Guid Id,
    Guid ChildId,
    Guid SpecialistId,
    Guid? AppointmentId,
    int Score,
    string Notes,
    DateTimeOffset RecordedAt);

public sealed record RecordProgressRequest(
    Guid? AppointmentId,
    int Score,
    string Notes);

public sealed record SessionReportResponse(
    Guid Id,
    Guid ChildId,
    Guid SpecialistId,
    Guid AppointmentId,
    string Summary,
    string? PrivateNotes,
    string? AttachmentUrl,
    DateTimeOffset CreatedAt,
    string SpecialistName = "",
    DateTimeOffset? SessionStartAtUtc = null,
    string? ServiceName = null);

public sealed record CreateSessionReportRequest(
    Guid AppointmentId,
    string Summary,
    string? PrivateNotes,
    string? AttachmentUrl);

public sealed record HomeAssignmentResponse(
    Guid Id,
    Guid ChildId,
    Guid SpecialistId,
    string Title,
    string Instructions,
    DateOnly? DueDate,
    bool IsCompleted,
    DateTimeOffset CreatedAt,
    string SpecialistName = "");

public sealed record CreateAssignmentRequest(
    string Title,
    string Instructions,
    DateOnly? DueDate);

public sealed record CompleteAssignmentRequest(bool IsCompleted);
