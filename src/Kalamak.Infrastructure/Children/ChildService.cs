using Kalamak.Application.Children;
using Kalamak.Contracts.Children;
using Kalamak.Domain;
using Kalamak.Domain.Audit;
using Kalamak.Domain.Children;
using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kalamak.Infrastructure.Children;

public sealed class ChildService : IChildService
{
    private readonly KalamakDbContext _db;

    public ChildService(KalamakDbContext db) => _db = db;

    public async Task<ChildResponse> CreateAsync(
        Guid parentId, CreateChildRequest request, CancellationToken cancellationToken = default)
        => await CreateCoreAsync(parentId, parentId, request, cancellationToken);

    public async Task<ChildResponse> CreateForParentAsync(
        Guid actorId, Guid parentId, CreateChildRequest request, CancellationToken cancellationToken = default)
    {
        if (!await IsParentAccountAsync(parentId, cancellationToken))
            throw new KeyNotFoundException("PARENT_ACCOUNT_NOT_FOUND");
        return await CreateCoreAsync(actorId, parentId, request, cancellationToken);
    }

    public async Task<IReadOnlyList<ChildResponse>> GetChildrenForParentAsync(
        Guid actorId, Guid parentId, CancellationToken cancellationToken = default)
    {
        if (!await IsParentAccountAsync(parentId, cancellationToken))
            throw new KeyNotFoundException("PARENT_ACCOUNT_NOT_FOUND");

        var children = await _db.Children
            .AsNoTracking()
            .Include(child => child.Profiles)
            .Where(child => child.PrimaryGuardianId == parentId ||
                child.Guardians.Any(guardian => guardian.UserId == parentId))
            .OrderBy(child => child.FullName)
            .ToListAsync(cancellationToken);

        foreach (var child in children)
            AddSensitiveAccessLog(actorId, child.Id, "children/admin", "view");
        if (children.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);

        return children.Select(Map).ToList();
    }

    private async Task<ChildResponse> CreateCoreAsync(
        Guid actorId, Guid parentId, CreateChildRequest request, CancellationToken cancellationToken)
    {
        if (!request.ConsentAccepted)
            throw new InvalidOperationException("CHILD_CONSENT_REQUIRED");
        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new ArgumentException("CHILD_NAME_REQUIRED");
        if (request.DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow))
            throw new ArgumentException("INVALID_CHILD_DATE_OF_BIRTH");

        var child = new Child
        {
            PrimaryGuardianId = parentId,
            FullName = request.FullName.Trim(),
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            ProfilePictureUrl = request.ProfilePictureUrl,
            ParentNotes = request.ParentNotes?.Trim(),
            MedicalHistory = request.MedicalHistory?.Trim(),
            ConsentCaptured = true,
            ConsentCapturedAt = DateTimeOffset.UtcNow
        };
        _db.Children.Add(child);
        _db.ChildGuardians.Add(new ChildGuardian
        {
            ChildId = child.Id,
            UserId = parentId,
            Relation = GuardianRelation.Parent,
            CanBookAppointments = true,
            CanViewReports = true
        });
        _db.ChildProfiles.Add(new ChildProfile
        {
            ChildId = child.Id,
            PreferredLanguage = request.PreferredLanguage is "en" ? "en" : "ar"
        });
        AddSensitiveAccessLog(actorId, child.Id, "children", "create");
        await _db.SaveChangesAsync(cancellationToken);
        return Map(child);
    }

    private Task<bool> IsParentAccountAsync(Guid parentId, CancellationToken cancellationToken)
        => (from userRole in _db.UserRoles
            join role in _db.Roles on userRole.RoleId equals role.Id
            where userRole.UserId == parentId && role.Name == "Parent"
            select userRole.UserId).AnyAsync(cancellationToken);

    public async Task<IReadOnlyList<ChildResponse>> GetMyChildrenAsync(
        Guid parentId, CancellationToken cancellationToken = default)
    {
        var children = await _db.Children
            .AsNoTracking()
            .Include(x => x.Profiles)
            .Where(x =>
                x.PrimaryGuardianId == parentId ||
                x.Guardians.Any(g => g.UserId == parentId))
            .OrderBy(x => x.FullName)
            .ToListAsync(cancellationToken);

        foreach (var child in children)
            await LogSensitiveAccessAsync(parentId, child.Id, "children", "list", cancellationToken);

        return children.Select(Map).ToList();
    }

    public async Task<ChildResponse?> GetAsync(
        Guid childId,
        Guid userId,
        bool isPlatformAdmin,
        bool isSpecialist,
        CancellationToken cancellationToken = default)
    {
        var child = await _db.Children
            .AsNoTracking()
            .Include(x => x.Profiles)
            .FirstOrDefaultAsync(x => x.Id == childId, cancellationToken);
        if (child is null) return null;

        var isAuthorizedGuardian = await _db.ChildGuardians.AsNoTracking().AnyAsync(x =>
            x.ChildId == childId && x.UserId == userId && x.CanViewReports, cancellationToken);
        var isAssignedSpecialist = isSpecialist && await _db.Appointments.AsNoTracking().AnyAsync(x =>
            x.ChildId == childId &&
            x.Specialist != null &&
            x.Specialist.UserId == userId &&
            x.Status != Kalamak.Domain.AppointmentStatus.CancelledByParent &&
            x.Status != Kalamak.Domain.AppointmentStatus.CancelledByCenter, cancellationToken);
        var isAssignedFromClinicalRecord = isSpecialist && await _db.ChildEvaluations.AsNoTracking().AnyAsync(x =>
            x.ChildId == childId &&
            _db.Specialists.Any(s => s.Id == x.SpecialistId && s.UserId == userId), cancellationToken);

        if (!isPlatformAdmin && !isAuthorizedGuardian && !isAssignedSpecialist && !isAssignedFromClinicalRecord)
            throw new UnauthorizedAccessException("CHILD_ACCESS_DENIED");

        await LogSensitiveAccessAsync(userId, child.Id,
            isPlatformAdmin ? "children/admin" : "children", "view", cancellationToken);
        return Map(child);
    }

    public async Task<ChildResponse?> UpdateAsync(
        Guid childId, Guid parentId, UpdateChildRequest request,
        CancellationToken cancellationToken = default)
    {
        var isGuardian = await _db.ChildGuardians.AsNoTracking().AnyAsync(x =>
            x.ChildId == childId && x.UserId == parentId && x.Relation == GuardianRelation.Parent,
            cancellationToken);
        if (!isGuardian) throw new UnauthorizedAccessException("CHILD_ACCESS_DENIED");

        var child = await _db.Children.FirstOrDefaultAsync(x => x.Id == childId, cancellationToken);
        if (child is null) return null;
        if (string.IsNullOrWhiteSpace(request.FullName)) throw new ArgumentException("CHILD_NAME_REQUIRED");

        child.FullName = request.FullName.Trim();
        child.DateOfBirth = request.DateOfBirth;
        child.Gender = request.Gender;
        child.ProfilePictureUrl = request.ProfilePictureUrl;
        child.ParentNotes = request.ParentNotes?.Trim();
        child.MedicalHistory = request.MedicalHistory?.Trim();
        await _db.SaveChangesAsync(cancellationToken);
        await LogSensitiveAccessAsync(parentId, child.Id, "children", "update", cancellationToken);
        return Map(child);
    }

    public async Task<bool> DeleteAsync(
        Guid childId, Guid parentId, CancellationToken cancellationToken = default)
    {
        var isPrimaryGuardian = await _db.Children.AsNoTracking().AnyAsync(x =>
            x.Id == childId && x.PrimaryGuardianId == parentId, cancellationToken);
        if (!isPrimaryGuardian) throw new UnauthorizedAccessException("CHILD_ACCESS_DENIED");

        var child = await _db.Children.FirstOrDefaultAsync(x => x.Id == childId, cancellationToken);
        if (child is null) return false;
        child.SoftDelete();
        await _db.SaveChangesAsync(cancellationToken);
        await LogSensitiveAccessAsync(parentId, child.Id, "children", "delete", cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<ChildGuardianResponse>> GetGuardiansAsync(
        Guid childId, Guid parentId, CancellationToken cancellationToken = default)
    {
        var isGuardian = await _db.ChildGuardians.AsNoTracking().AnyAsync(x =>
            x.ChildId == childId && x.UserId == parentId, cancellationToken);
        if (!isGuardian) throw new UnauthorizedAccessException("CHILD_ACCESS_DENIED");

        var guardians = await _db.ChildGuardians.AsNoTracking()
            .Where(x => x.ChildId == childId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        await LogSensitiveAccessAsync(parentId, childId, "children/guardians", "view", cancellationToken);
        return guardians.Select(x => new ChildGuardianResponse(
            x.Id, x.UserId, x.Relation, x.CanBookAppointments, x.CanViewReports)).ToList();
    }

    public async Task<ChildGuardianResponse?> AddGuardianAsync(
        Guid childId, Guid parentId, AddGuardianRequest request,
        CancellationToken cancellationToken = default)
    {
        var isPrimaryGuardian = await _db.Children.AsNoTracking().AnyAsync(x =>
            x.Id == childId && x.PrimaryGuardianId == parentId, cancellationToken);
        if (!isPrimaryGuardian) throw new UnauthorizedAccessException("CHILD_ACCESS_DENIED");

        if (!await _db.Users.AnyAsync(x => x.Id == request.UserId, cancellationToken))
            throw new KeyNotFoundException("GUARDIAN_USER_NOT_FOUND");
        if (await _db.ChildGuardians.AnyAsync(x =>
            x.ChildId == childId && x.UserId == request.UserId, cancellationToken))
            throw new InvalidOperationException("GUARDIAN_ALREADY_EXISTS");

        var guardian = new ChildGuardian
        {
            ChildId = childId,
            UserId = request.UserId,
            Relation = request.Relation,
            CanBookAppointments = request.CanBookAppointments,
            CanViewReports = request.CanViewReports
        };
        _db.ChildGuardians.Add(guardian);
        await _db.SaveChangesAsync(cancellationToken);
        await LogSensitiveAccessAsync(parentId, childId, "children/guardians", "add", cancellationToken);
        return new ChildGuardianResponse(
            guardian.Id, guardian.UserId, guardian.Relation,
            guardian.CanBookAppointments, guardian.CanViewReports);
    }

    private static ChildResponse Map(Child child)
    {
        var profile = child.Profiles.FirstOrDefault();
        return new ChildResponse(
            child.Id,
            child.FullName,
            child.DateOfBirth,
            child.Gender,
            child.ProfilePictureUrl,
            child.ParentNotes,
            profile?.PreferredLanguage ?? "ar",
            child.ConsentCaptured,
            child.ConsentCapturedAt);
    }

    private async Task LogSensitiveAccessAsync(
        Guid userId, Guid childId, string resource, string action,
        CancellationToken cancellationToken)
    {
        AddSensitiveAccessLog(userId, childId, resource, action);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private void AddSensitiveAccessLog(Guid userId, Guid childId, string resource, string action)
    {
        _db.SensitiveDataAccessLogs.Add(new SensitiveDataAccessLog
        {
            ActorUserId = userId,
            ChildId = childId,
            Resource = resource,
            Action = action,
            IpAddress = null
        });
    }
}
