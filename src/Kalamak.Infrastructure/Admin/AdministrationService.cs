using Kalamak.Application.Admin;
using Kalamak.Contracts.Admin;
using Kalamak.Domain;
using Kalamak.Domain.Administration;
using Kalamak.Domain.Audit;
using Kalamak.Domain.Identity;
using Kalamak.Domain.Social;
using Kalamak.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kalamak.Infrastructure.Admin;

public sealed class AdministrationService : IAdministrationService
{
    private readonly KalamakDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<ApplicationRole> _roles;

    public AdministrationService(
        KalamakDbContext db,
        UserManager<ApplicationUser> users,
        RoleManager<ApplicationRole> roles)
    {
        _db = db;
        _users = users;
        _roles = roles;
    }

    public async Task<DashboardResponse> GetPlatformDashboardAsync(
        CancellationToken cancellationToken = default)
    {
        var centerCount = await _db.Centers.AsNoTracking()
            .CountAsync(x => x.IsPrimary, cancellationToken);
        var pendingCenterCount = await _db.Centers.AsNoTracking()
            .CountAsync(x => x.IsPrimary && x.Status == CenterStatus.Pending, cancellationToken);
        var parentCount = (await _users.GetUsersInRoleAsync("Parent")).Count;
        var specialistCount = await _db.Specialists.AsNoTracking()
            .CountAsync(x => x.IsActive, cancellationToken);
        var appointmentCount = await _db.Appointments.AsNoTracking()
            .CountAsync(cancellationToken);
        var openReportCount = await _db.PostReports.AsNoTracking()
            .CountAsync(x => !x.IsResolved, cancellationToken);

        return new DashboardResponse(
            centerCount, pendingCenterCount,
            parentCount, specialistCount, appointmentCount, openReportCount);
    }

    public async Task<CenterDashboardResponse> GetCenterDashboardAsync(
        Guid centerId, Guid userId, CancellationToken cancellationToken = default)
    {
        var authorized = await _db.CenterUsers.AsNoTracking().AnyAsync(x =>
            x.CenterId == centerId &&
            x.UserId == userId &&
            x.IsActive &&
            x.Role == CenterUserRole.CenterAdmin &&
            x.Center.IsPrimary,
            cancellationToken);
        if (!authorized) throw new UnauthorizedAccessException("CENTER_ACCESS_DENIED");

        var todayUtc = DateTimeOffset.UtcNow.Date;
        var tomorrowUtc = todayUtc.AddDays(1);
        var specialistCount = await _db.Specialists.AsNoTracking()
            .CountAsync(x => x.CenterId == centerId && x.IsActive, cancellationToken);
        var serviceCount = await _db.Services.AsNoTracking()
            .CountAsync(x => x.CenterId == centerId && x.IsActive, cancellationToken);
        var pendingCount = await _db.Appointments.AsNoTracking()
            .CountAsync(x => x.CenterId == centerId &&
                            x.Status == AppointmentStatus.Pending,
                cancellationToken);
        var todayCount = await _db.Appointments.AsNoTracking()
            .CountAsync(x => x.CenterId == centerId &&
                            x.StartAtUtc >= todayUtc &&
                            x.StartAtUtc < tomorrowUtc,
                cancellationToken);
        var completedCount = await _db.Appointments.AsNoTracking()
            .CountAsync(x => x.CenterId == centerId &&
                            x.Status == AppointmentStatus.Completed,
                cancellationToken);

        return new CenterDashboardResponse(
            specialistCount, serviceCount,
            pendingCount, todayCount, completedCount);
    }

    public async Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(
        string? query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var users = _users.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = query.Trim();
            users = users.Where(x =>
                x.FullName.Contains(text) ||
                (x.Email != null && x.Email.Contains(text)));
        }

        var items = await users.OrderBy(x => x.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var response = new List<AdminUserResponse>();
        foreach (var user in items)
        {
            var roles = await _users.GetRolesAsync(user);
            response.Add(new AdminUserResponse(
                user.Id,
                user.FullName,
                user.Email ?? string.Empty,
                roles.OrderBy(x => x).ToArray(),
                user.IsDeleted,
                user.CreatedAt));
        }
        return response;
    }

    public async Task<bool> SetUserRolesAsync(
        Guid userId, SetUserRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId.ToString());
        if (user is null) return false;

        var allowedRoles = new[] {
            "Parent", "CenterAdmin", "Specialist", "Receptionist", "PlatformAdmin"
        };
        if (request.Roles.Any(role => !allowedRoles.Contains(role)))
            throw new ArgumentException("INVALID_ROLE");
        if (request.Roles.Distinct(StringComparer.Ordinal).Count() != request.Roles.Count)
            throw new ArgumentException("DUPLICATE_ROLE");

        var existing = await _users.GetRolesAsync(user);
        var remove = await _users.RemoveFromRolesAsync(user, existing);
        if (!remove.Succeeded) throw new InvalidOperationException("ROLE_REMOVAL_FAILED");
        var add = await _users.AddToRolesAsync(user, request.Roles);
        if (!add.Succeeded) throw new InvalidOperationException("ROLE_ASSIGNMENT_FAILED");
        await LogAsync(userId, "admin.users.roles", "User", userId.ToString(), cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<ModerationPostResponse>> GetModerationQueueAsync(
        CancellationToken cancellationToken = default)
    {
        var posts = await _db.PostReports.AsNoTracking()
            .Where(x => !x.IsResolved)
            .GroupBy(x => x.PostId)
            .Select(x => new
            {
                PostId = x.Key,
                ReportCount = x.Count()
            })
            .ToListAsync(cancellationToken);

        var postIds = posts.Select(x => x.PostId).ToArray();
        var postEntities = await _db.Posts.AsNoTracking()
            .Where(x => postIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        var result = new List<ModerationPostResponse>();
        foreach (var item in postEntities)
        {
            var count = posts.First(x => x.PostId == item.Id).ReportCount;
            result.Add(new ModerationPostResponse(
                item.Id, item.AuthorId, item.Text, item.IsApproved,
                count, item.CreatedAt));
        }
        return result.OrderByDescending(x => x.ReportCount).ToList();
    }

    public async Task<bool> ResolvePostReportAsync(
        Guid reportId, Guid reviewerId, ResolvePostReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var report = await _db.PostReports
            .Include(x => x.Post)
            .FirstOrDefaultAsync(x => x.Id == reportId, cancellationToken);
        if (report is null) return false;

        report.IsResolved = true;
        report.ReviewedByUserId = reviewerId;
        report.MarkUpdated();
        if (request.RemovePost)
        {
            report.Post.SoftDelete();
            report.Post.IsApproved = false;
        }
        await _db.SaveChangesAsync(cancellationToken);
        await LogAsync(reviewerId, "admin.moderation.resolve", "PostReport",
            reportId.ToString(), cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<SystemSettingResponse>> GetSettingsAsync(
        CancellationToken cancellationToken = default)
    {
        var settings = await _db.SystemSettings.AsNoTracking()
            .OrderBy(x => x.Key)
            .ToListAsync(cancellationToken);
        return settings.Select(x => new SystemSettingResponse(
            x.Key, x.Value, x.IsPublic)).ToList();
    }

    public async Task<SystemSettingResponse?> UpdateSettingAsync(
        string key, Guid actorId, UpdateSystemSettingRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("SETTING_KEY_REQUIRED");
        var setting = await _db.SystemSettings
            .FirstOrDefaultAsync(x => x.Key == key.Trim(), cancellationToken);
        if (setting is null)
        {
            setting = new SystemSetting
            {
                Key = key.Trim(),
                Value = request.Value,
                IsPublic = request.IsPublic
            };
            _db.SystemSettings.Add(setting);
        }
        else
        {
            setting.Value = request.Value;
            setting.IsPublic = request.IsPublic;
            setting.MarkUpdated();
        }
        await _db.SaveChangesAsync(cancellationToken);
        await LogAsync(actorId, "admin.settings.update", "SystemSetting",
            key.Trim(), cancellationToken);
        return new SystemSettingResponse(setting.Key, setting.Value, setting.IsPublic);
    }

    public async Task<IReadOnlyList<AuditLogResponse>> GetAuditLogsAsync(
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var logs = await _db.AuditLogs.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return logs.Select(x => new AuditLogResponse(
            x.Id, x.ActorUserId, x.Action, x.EntityName,
            x.EntityId, x.CreatedAt)).ToList();
    }

    private async Task LogAsync(
        Guid actorId, string action, string entityName, string entityId,
        CancellationToken cancellationToken)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId
        });
        await _db.SaveChangesAsync(cancellationToken);
    }
}
