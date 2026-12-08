using Kalamak.Contracts.Admin;

namespace Kalamak.Application.Admin;

public interface IAdministrationService
{
    Task<DashboardResponse> GetPlatformDashboardAsync(CancellationToken cancellationToken = default);
    Task<CenterDashboardResponse> GetCenterDashboardAsync(
        Guid centerId, Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(
        string? query, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> SetUserRolesAsync(
        Guid userId, SetUserRolesRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ModerationPostResponse>> GetModerationQueueAsync(
        CancellationToken cancellationToken = default);
    Task<bool> ResolvePostReportAsync(
        Guid reportId, Guid reviewerId, ResolvePostReportRequest request,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SystemSettingResponse>> GetSettingsAsync(
        CancellationToken cancellationToken = default);
    Task<SystemSettingResponse?> UpdateSettingAsync(
        string key, Guid actorId, UpdateSystemSettingRequest request,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditLogResponse>> GetAuditLogsAsync(
        int page, int pageSize, CancellationToken cancellationToken = default);
}
