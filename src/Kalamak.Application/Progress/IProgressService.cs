using Kalamak.Contracts.Progress;

namespace Kalamak.Application.Progress;

public interface IProgressService
{
    Task<IReadOnlyList<ChildEvaluationResponse>> GetEvaluationsAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default);
    Task<ChildEvaluationResponse> CreateEvaluationAsync(
        Guid childId, Guid specialistUserId, CreateEvaluationRequest request,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TherapyGoalResponse>> GetGoalsAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default);
    Task<TherapyGoalResponse> CreateGoalAsync(
        Guid childId, Guid specialistUserId, CreateGoalRequest request,
        CancellationToken cancellationToken = default);
    Task<TherapyGoalResponse?> UpdateGoalAsync(
        Guid goalId, Guid specialistUserId, UpdateGoalRequest request,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TherapyProgressResponse>> GetProgressAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default);
    Task<TherapyProgressResponse> RecordProgressAsync(
        Guid childId, Guid specialistUserId, RecordProgressRequest request,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SessionReportResponse>> GetReportsAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default);
    Task<SessionReportResponse> CreateReportAsync(
        Guid childId, Guid specialistUserId, CreateSessionReportRequest request,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HomeAssignmentResponse>> GetAssignmentsAsync(
        Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default);
    Task<HomeAssignmentResponse> CreateAssignmentAsync(
        Guid childId, Guid specialistUserId, CreateAssignmentRequest request,
        CancellationToken cancellationToken = default);
    Task<HomeAssignmentResponse?> CompleteAssignmentAsync(
        Guid assignmentId, Guid parentId, CompleteAssignmentRequest request,
        CancellationToken cancellationToken = default);
}
