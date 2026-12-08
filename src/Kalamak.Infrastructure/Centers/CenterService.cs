using System.Text.Json;
using Kalamak.Application.Centers;
using Kalamak.Contracts.Centers;
using Kalamak.Domain;
using Kalamak.Domain.Centers;
using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kalamak.Infrastructure.Centers;

public sealed class CenterService : ICenterService
{
    private readonly KalamakDbContext _db;

    public CenterService(KalamakDbContext db) => _db = db;

    public async Task<PagedResult<CenterSummaryResponse>> SearchCentersAsync(
        string? query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var centers = _db.Centers
            .AsNoTracking()
            .Where(x => x.IsPrimary && x.Status == CenterStatus.Approved);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var normalizedQuery = query.Trim();
            centers = centers.Where(x =>
                x.NameAr.Contains(normalizedQuery) ||
                x.NameEn.Contains(normalizedQuery));
        }

        var total = await centers.CountAsync(cancellationToken);
        var items = await centers
            .OrderBy(x => x.NameAr)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CenterSummaryResponse(
                x.Id, x.NameAr, x.NameEn, x.LogoUrl, x.Address, x.Status))
            .ToListAsync(cancellationToken);

        return new PagedResult<CenterSummaryResponse>(items, page, pageSize, total);
    }

    public async Task<CenterResponse?> GetCenterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var center = await _db.Centers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsPrimary && x.Status == CenterStatus.Approved,
                cancellationToken);
        return center is null ? null : MapCenter(center);
    }

    public async Task<CenterResponse?> ApproveCenterAsync(Guid centerId, CancellationToken cancellationToken = default)
    {
        var center = await _db.Centers
            .FirstOrDefaultAsync(x => x.Id == centerId && x.IsPrimary, cancellationToken);
        if (center is null) return null;

        center.Status = CenterStatus.Approved;
        center.MarkUpdated();
        await _db.SaveChangesAsync(cancellationToken);
        return MapCenter(center);
    }

    public async Task<SpecialistResponse> CreateSpecialistAsync(
        Guid centerId, Guid userId, bool isPlatformAdmin, CreateSpecialistRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureCenterAccessAsync(centerId, userId, isPlatformAdmin, cancellationToken);
        if (request.SessionDurationMinutes < 15 || request.SessionDurationMinutes > 240)
            throw new ArgumentException("INVALID_SESSION_DURATION");
        if (request.SessionPrice < 0)
            throw new ArgumentException("INVALID_SESSION_PRICE");

        var specialist = new Specialist
        {
            CenterId = centerId,
            UserId = request.UserId,
            FullName = request.FullName.Trim(),
            ProfilePictureUrl = request.ProfilePictureUrl,
            Qualifications = request.Qualifications.Trim(),
            ExperienceYears = Math.Max(0, request.ExperienceYears),
            BiographyAr = request.BiographyAr.Trim(),
            BiographyEn = request.BiographyEn.Trim(),
            Specializations = JsonSerializer.Serialize(request.Specializations ?? Array.Empty<string>()),
            SessionDurationMinutes = request.SessionDurationMinutes,
            SessionPrice = request.SessionPrice,
            IsActive = true
        };
        _db.Specialists.Add(specialist);
        await _db.SaveChangesAsync(cancellationToken);
        return MapSpecialist(specialist);
    }

    public async Task<PagedResult<SpecialistResponse>> SearchSpecialistsAsync(
        Guid? centerId, Guid? serviceId, string? query, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var specialists = _db.Specialists
            .AsNoTracking()
            .Include(x => x.Center)
            .Where(x => x.IsActive && x.Center.IsPrimary && x.Center.Status == CenterStatus.Approved);

        if (centerId.HasValue) specialists = specialists.Where(x => x.CenterId == centerId.Value);
        if (serviceId.HasValue)
            specialists = specialists.Where(x => _db.SpecialistServices.Any(s =>
                s.SpecialistId == x.Id && s.ServiceId == serviceId.Value));
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = query.Trim();
            specialists = specialists.Where(x =>
                x.FullName.Contains(text) ||
                x.Specializations.Contains(text));
        }

        var total = await specialists.CountAsync(cancellationToken);
        var items = await specialists
            .OrderBy(x => x.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<SpecialistResponse>(
            items.Select(MapSpecialist).ToList(), page, pageSize, total);
    }

    public async Task<SpecialistResponse?> GetSpecialistAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var specialist = await _db.Specialists.AsNoTracking()
            .Include(x => x.Center)
            .FirstOrDefaultAsync(x => x.Id == id && x.IsActive && x.Center.IsPrimary &&
                x.Center.Status == CenterStatus.Approved, cancellationToken);
        return specialist is null ? null : MapSpecialist(specialist);
    }

    public async Task<IReadOnlyList<SpecialistServiceResponse>> GetServicesAsync(
        Guid centerId, CancellationToken cancellationToken = default)
    {
        var exists = await _db.Centers.AsNoTracking()
            .AnyAsync(center => center.Id == centerId && center.IsPrimary &&
                center.Status == CenterStatus.Approved, cancellationToken);
        if (!exists) throw new KeyNotFoundException("CENTER_NOT_FOUND");

        var services = await _db.Services.AsNoTracking()
            .Where(service => service.CenterId == centerId && service.IsActive)
            .OrderBy(service => service.NameAr)
            .ToListAsync(cancellationToken);
        return services.Select(MapService).ToList();
    }

    public async Task<SpecialistServiceResponse> CreateServiceAsync(
        Guid centerId, Guid userId, bool isPlatformAdmin, CreateServiceRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureCenterAccessAsync(centerId, userId, isPlatformAdmin, cancellationToken);
        if (request.DurationMinutes < 15 || request.DurationMinutes > 240)
            throw new ArgumentException("INVALID_SERVICE_DURATION");
        if (request.Price < 0) throw new ArgumentException("INVALID_SERVICE_PRICE");

        var service = new Service
        {
            CenterId = centerId,
            NameAr = request.NameAr.Trim(),
            NameEn = request.NameEn.Trim(),
            DurationMinutes = request.DurationMinutes,
            Price = request.Price,
            IsActive = true
        };
        _db.Services.Add(service);
        await _db.SaveChangesAsync(cancellationToken);
        return MapService(service);
    }

    public async Task<SpecialistScheduleResponse> UpsertScheduleAsync(
        Guid specialistId, Guid userId, bool isPlatformAdmin, UpsertScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        var specialist = await _db.Specialists
            .FirstOrDefaultAsync(x => x.Id == specialistId, cancellationToken)
            ?? throw new KeyNotFoundException("SPECIALIST_NOT_FOUND");
        await EnsureCenterAccessAsync(specialist.CenterId, userId, isPlatformAdmin, cancellationToken);
        if (request.DayOfWeek > 6) throw new ArgumentException("INVALID_DAY_OF_WEEK");
        if (request.EndTime <= request.StartTime) throw new ArgumentException("INVALID_SCHEDULE_TIME");

        var schedule = await _db.SpecialistSchedules.FirstOrDefaultAsync(x =>
            x.SpecialistId == specialistId && x.DayOfWeek == request.DayOfWeek, cancellationToken);

        if (schedule is null)
        {
            schedule = new SpecialistSchedule
            {
                SpecialistId = specialistId,
                DayOfWeek = request.DayOfWeek,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                BufferMinutes = Math.Max(0, request.BufferMinutes)
            };
            _db.SpecialistSchedules.Add(schedule);
        }
        else
        {
            schedule.StartTime = request.StartTime;
            schedule.EndTime = request.EndTime;
            schedule.BufferMinutes = Math.Max(0, request.BufferMinutes);
            schedule.MarkUpdated();
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new SpecialistScheduleResponse(schedule.Id, schedule.SpecialistId,
            schedule.DayOfWeek, schedule.StartTime, schedule.EndTime, schedule.BufferMinutes);
    }

    private async Task EnsureCenterAccessAsync(
        Guid centerId, Guid userId, bool isPlatformAdmin, CancellationToken cancellationToken)
    {
        var isPrimaryCenter = await _db.Centers.AsNoTracking()
            .AnyAsync(x => x.Id == centerId && x.IsPrimary, cancellationToken);
        if (!isPrimaryCenter) throw new KeyNotFoundException("CENTER_NOT_FOUND");
        if (isPlatformAdmin) return;

        var hasAccess = await _db.CenterUsers.AsNoTracking().AnyAsync(x =>
            x.CenterId == centerId &&
            x.UserId == userId &&
            x.IsActive &&
            x.Role == CenterUserRole.CenterAdmin,
            cancellationToken);
        if (!hasAccess) throw new UnauthorizedAccessException("CENTER_ACCESS_DENIED");
    }

    private static CenterResponse MapCenter(Center center)
        => new(center.Id, center.NameAr, center.NameEn, center.DescriptionAr, center.DescriptionEn,
            center.LogoUrl, center.Phone, center.Email, center.Address, center.Status);

    private static SpecialistResponse MapSpecialist(Specialist specialist)
    {
        IReadOnlyList<string> specializations;
        try { specializations = JsonSerializer.Deserialize<List<string>>(specialist.Specializations) ?? []; }
        catch { specializations = []; }
        return new SpecialistResponse(specialist.Id, specialist.CenterId, specialist.FullName,
            specialist.ProfilePictureUrl, specialist.Qualifications, specialist.ExperienceYears,
            specialist.BiographyAr, specialist.BiographyEn, specializations,
            specialist.SessionDurationMinutes, specialist.SessionPrice, specialist.IsActive);
    }

    private static SpecialistServiceResponse MapService(Service service)
        => new(service.Id, service.NameAr, service.NameEn, service.DurationMinutes, service.Price, service.IsActive);
}
