namespace Kalamak.Contracts.Admin;

public sealed record DashboardResponse(
    int CenterCount,
    int PendingCenterCount,
    int ParentCount,
    int SpecialistCount,
    int AppointmentCount,
    int OpenReportCount);

public sealed record CenterDashboardResponse(
    int SpecialistCount,
    int ServiceCount,
    int PendingAppointmentCount,
    int TodayAppointmentCount,
    int CompletedAppointmentCount);

public sealed record AdminUserResponse(
    Guid Id,
    string FullName,
    string Email,
    IReadOnlyList<string> Roles,
    bool IsDeleted,
    DateTimeOffset CreatedAt);

public sealed record SetUserRolesRequest(IReadOnlyList<string> Roles);

public sealed record ModerationPostResponse(
    Guid Id,
    Guid AuthorId,
    string Text,
    bool IsApproved,
    int ReportCount,
    DateTimeOffset CreatedAt);

public sealed record ResolvePostReportRequest(bool RemovePost);

public sealed record SystemSettingResponse(string Key, string Value, bool IsPublic);

public sealed record UpdateSystemSettingRequest(string Value, bool IsPublic);

public sealed record AuditLogResponse(
    Guid Id,
    Guid? ActorUserId,
    string Action,
    string EntityName,
    string? EntityId,
    DateTimeOffset CreatedAt);
