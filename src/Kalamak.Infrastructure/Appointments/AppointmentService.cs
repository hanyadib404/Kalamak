using Kalamak.Application.Appointments;
using Kalamak.Contracts.Appointments;
using Kalamak.Domain;
using Kalamak.Domain.Appointments;
using Kalamak.Domain.Centers;
using Kalamak.Domain.Children;
using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;

namespace Kalamak.Infrastructure.Appointments;

public sealed class AppointmentService : IAppointmentService
{
    private readonly KalamakDbContext _db;

    public AppointmentService(KalamakDbContext db) => _db = db;

    public async Task<IReadOnlyList<AvailableSlotResponse>> GetAvailableSlotsAsync(
        Guid userId,
        AvailableSlotsRequest request,
        CancellationToken cancellationToken = default)
    {
        var specialist = await _db.Specialists.AsNoTracking()
            .Include(x => x.Center)
            .FirstOrDefaultAsync(x => x.Id == request.SpecialistId && x.IsActive &&
                x.Center.IsPrimary && x.Center.Status == CenterStatus.Approved,
                cancellationToken)
            ?? throw new KeyNotFoundException("SPECIALIST_NOT_FOUND");

        var service = await _db.Services.AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == request.ServiceId &&
                x.CenterId == specialist.CenterId &&
                x.IsActive,
                cancellationToken)
            ?? throw new KeyNotFoundException("SERVICE_NOT_FOUND");

        var centerTimeZone = TimeZoneInfo.FindSystemTimeZoneById("E. Africa Standard Time");
        var localStart = TimeZoneInfo.ConvertTime(
            new DateTimeOffset(request.Date.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(2)),
            centerTimeZone);
        var dayStartUtc = localStart.ToUniversalTime();
        var dayEndUtc = dayStartUtc.AddDays(1);

        var schedules = await _db.SpecialistSchedules.AsNoTracking()
            .Where(x => x.SpecialistId == request.SpecialistId)
            .ToListAsync(cancellationToken);

        var timeOff = await _db.SpecialistTimeOffs.AsNoTracking()
            .Where(x =>
                x.SpecialistId == request.SpecialistId &&
                x.StartAtUtc < dayEndUtc &&
                x.EndAtUtc > dayStartUtc)
            .ToListAsync(cancellationToken);

        var appointments = await _db.Appointments.AsNoTracking()
            .Where(x =>
                x.SpecialistId == request.SpecialistId &&
                x.StartAtUtc < dayEndUtc &&
                x.EndAtUtc > dayStartUtc &&
                x.Status != AppointmentStatus.CancelledByParent &&
                x.Status != AppointmentStatus.CancelledByCenter &&
                x.Status != AppointmentStatus.NoShow)
            .ToListAsync(cancellationToken);

        var dayOfWeek = (byte)request.Date.DayOfWeek;
        var schedule = schedules.FirstOrDefault(x => x.DayOfWeek == dayOfWeek);
        if (schedule is null) return Array.Empty<AvailableSlotResponse>();

        var slots = new List<AvailableSlotResponse>();
        var cursor = new DateTimeOffset(
            request.Date.ToDateTime(schedule.StartTime),
            centerTimeZone.GetUtcOffset(request.Date.ToDateTime(schedule.StartTime)));
        var dayEndLocal = new DateTimeOffset(
            request.Date.ToDateTime(schedule.EndTime),
            centerTimeZone.GetUtcOffset(request.Date.ToDateTime(schedule.EndTime)));

        while (cursor.AddMinutes(service.DurationMinutes) <= dayEndLocal)
        {
            var startUtc = cursor.ToUniversalTime();
            var endUtc = startUtc.AddMinutes(service.DurationMinutes);
            var overlapsLeave = timeOff.Any(x => startUtc < x.EndAtUtc && endUtc > x.StartAtUtc);
            var overlapsAppointment = appointments.Any(x =>
                startUtc < x.EndAtUtc.AddMinutes(schedule.BufferMinutes) &&
                endUtc.AddMinutes(schedule.BufferMinutes) > x.StartAtUtc);

            if (!overlapsLeave && !overlapsAppointment && startUtc > DateTimeOffset.UtcNow)
            {
                slots.Add(new AvailableSlotResponse(
                    startUtc, endUtc, request.SpecialistId, request.ServiceId));
            }

            cursor = cursor.AddMinutes(service.DurationMinutes + schedule.BufferMinutes);
        }

        return slots;
    }

    public async Task<AppointmentResponse> CreateAsync(
        Guid parentId,
        CreateAppointmentRequest request,
        CancellationToken cancellationToken = default)
        => await CreateCoreAsync(parentId, parentId, false, request, cancellationToken);

    public async Task<AppointmentResponse> CreateForParentAsync(
        Guid actorId,
        Guid parentId,
        CreateAppointmentRequest request,
        CancellationToken cancellationToken = default)
        => await CreateCoreAsync(actorId, parentId, true, request, cancellationToken);

    private async Task<AppointmentResponse> CreateCoreAsync(
        Guid actorId,
        Guid parentId,
        bool scheduledByCenterAdmin,
        CreateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.StartAtUtc <= DateTimeOffset.UtcNow)
            throw new ArgumentException("APPOINTMENT_IN_PAST");

        if (request.IdempotencyKey.HasValue)
        {
            var existing = await _db.Appointments.AsNoTracking()
                .FirstOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey.Value,
                    cancellationToken);
            if (existing is not null)
            {
                if (existing.ParentId != parentId ||
                    existing.ChildId != request.ChildId ||
                    existing.SpecialistId != request.SpecialistId ||
                    existing.ServiceId != request.ServiceId ||
                    existing.StartAtUtc != request.StartAtUtc.ToUniversalTime())
                    throw new InvalidOperationException("IDEMPOTENCY_KEY_REUSED");
                return Map(existing);
            }
        }

        if (scheduledByCenterAdmin)
            await EnsureCenterAdminCanBookAsync(parentId, request.ChildId, cancellationToken);
        else
            await EnsureGuardianCanBookAsync(parentId, request.ChildId, cancellationToken);

        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        try
        {
            var specialist = await _db.Specialists.AsNoTracking()
                .Include(x => x.Center)
                .FirstOrDefaultAsync(x => x.Id == request.SpecialistId && x.IsActive &&
                    x.Center.IsPrimary && x.Center.Status == CenterStatus.Approved,
                    cancellationToken)
                ?? throw new KeyNotFoundException("SPECIALIST_NOT_FOUND");

            var service = await _db.Services.AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Id == request.ServiceId &&
                    x.CenterId == specialist.CenterId &&
                    x.IsActive,
                    cancellationToken)
                ?? throw new KeyNotFoundException("SERVICE_NOT_FOUND");

            var endUtc = request.StartAtUtc.ToUniversalTime().AddMinutes(service.DurationMinutes);
            await ValidateWorkingTimeAsync(
                request.SpecialistId,
                request.StartAtUtc.ToUniversalTime(),
                endUtc,
                specialist,
                cancellationToken);

            var hasSpecialistConflict = await _db.Appointments.AnyAsync(x =>
                x.SpecialistId == request.SpecialistId &&
                x.Status != AppointmentStatus.CancelledByParent &&
                x.Status != AppointmentStatus.CancelledByCenter &&
                x.Status != AppointmentStatus.NoShow &&
                x.Status != AppointmentStatus.Completed &&
                request.StartAtUtc.ToUniversalTime() < x.EndAtUtc &&
                endUtc > x.StartAtUtc,
                cancellationToken);
            if (hasSpecialistConflict)
                throw new InvalidOperationException("SPECIALIST_ALREADY_BOOKED");

            if (request.RoomId.HasValue)
            {
                var room = await _db.TherapyRooms.AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.Id == request.RoomId.Value &&
                        x.IsActive,
                        cancellationToken);
                if (room is null) throw new KeyNotFoundException("THERAPY_ROOM_NOT_FOUND");

                var hasRoomConflict = await _db.Appointments.AnyAsync(x =>
                    x.RoomId == request.RoomId.Value &&
                    x.Status != AppointmentStatus.CancelledByParent &&
                    x.Status != AppointmentStatus.CancelledByCenter &&
                    x.Status != AppointmentStatus.NoShow &&
                    x.Status != AppointmentStatus.Completed &&
                    request.StartAtUtc.ToUniversalTime() < x.EndAtUtc &&
                    endUtc > x.StartAtUtc,
                    cancellationToken);
                if (hasRoomConflict)
                    throw new InvalidOperationException("THERAPY_ROOM_ALREADY_BOOKED");
            }

            var appointment = new Appointment
            {
                ParentId = parentId,
                ChildId = request.ChildId,
                CenterId = specialist.CenterId,
                SpecialistId = request.SpecialistId,
                ServiceId = request.ServiceId,
                RoomId = request.RoomId,
                IdempotencyKey = request.IdempotencyKey,
                StartAtUtc = request.StartAtUtc.ToUniversalTime(),
                EndAtUtc = endUtc,
                Status = AppointmentStatus.Pending,
                ParentNotes = request.ParentNotes?.Trim()
            };
            _db.Appointments.Add(appointment);
            _db.AppointmentStatusHistories.Add(new AppointmentStatusHistory
            {
                AppointmentId = appointment.Id,
                FromStatus = AppointmentStatus.Pending,
                ToStatus = AppointmentStatus.Pending,
                ChangedByUserId = actorId,
                Reason = scheduledByCenterAdmin ? "Scheduled by center administrator" : "Appointment created"
            });
            CreateReminders(appointment);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Map(appointment);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<AppointmentResponse?> GetAsync(
        Guid appointmentId,
        Guid userId,
        bool isPlatformAdmin,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _db.Appointments.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == appointmentId, cancellationToken);
        if (appointment is null) return null;

        if (!isPlatformAdmin &&
            appointment.ParentId != userId &&
            !await _db.Specialists.AsNoTracking().AnyAsync(x =>
                x.Id == appointment.SpecialistId && x.UserId == userId, cancellationToken))
            throw new UnauthorizedAccessException("APPOINTMENT_ACCESS_DENIED");

        return Map(appointment);
    }

    public async Task<PagedAppointmentsResponse> GetMyAppointmentsAsync(
        Guid userId,
        bool includeSpecialistAppointments,
        int page,
        int pageSize,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _db.Appointments.AsNoTracking().Where(x =>
            x.ParentId == userId ||
            (includeSpecialistAppointments && x.Specialist != null && x.Specialist.UserId == userId));
        // Optional window (calendar views): keep appointments that overlap [from, to).
        if (from.HasValue) query = query.Where(x => x.EndAtUtc > from.Value);
        if (to.HasValue) query = query.Where(x => x.StartAtUtc < to.Value);
        var total = await query.CountAsync(cancellationToken);
        var ordered = from.HasValue || to.HasValue
            ? query.OrderBy(x => x.StartAtUtc)
            : query.OrderByDescending(x => x.StartAtUtc);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(appointment => new MyAppointmentResponse(
                appointment.Id,
                appointment.ChildId,
                appointment.Child.FullName,
                appointment.SpecialistId,
                appointment.Specialist.FullName,
                appointment.ServiceId,
                appointment.Service.NameAr,
                appointment.StartAtUtc,
                appointment.EndAtUtc,
                appointment.Status,
                null))
            .ToListAsync(cancellationToken);
        return new PagedAppointmentsResponse(items, page, pageSize, total);
    }

    public async Task<PagedAppointmentsResponse> GetCenterAppointmentsAsync(
        int page,
        int pageSize,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 500);
        var query = _db.Appointments.AsNoTracking();
        if (from.HasValue) query = query.Where(x => x.EndAtUtc > from.Value);
        if (to.HasValue) query = query.Where(x => x.StartAtUtc < to.Value);
        var total = await query.CountAsync(cancellationToken);
        var ordered = from.HasValue || to.HasValue
            ? query.OrderBy(x => x.StartAtUtc)
            : query.OrderByDescending(x => x.StartAtUtc);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(appointment => new MyAppointmentResponse(
                appointment.Id,
                appointment.ChildId,
                appointment.Child.FullName,
                appointment.SpecialistId,
                appointment.Specialist.FullName,
                appointment.ServiceId,
                appointment.Service.NameAr,
                appointment.StartAtUtc,
                appointment.EndAtUtc,
                appointment.Status,
                _db.Users.Where(u => u.Id == appointment.ParentId).Select(u => u.FullName).FirstOrDefault()))
            .ToListAsync(cancellationToken);
        return new PagedAppointmentsResponse(items, page, pageSize, total);
    }

    public async Task<AppointmentResponse?> CancelAsync(
        Guid appointmentId,
        Guid userId,
        bool isCenterStaff,
        CancelAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _db.Appointments.FirstOrDefaultAsync(x => x.Id == appointmentId, cancellationToken);
        if (appointment is null) return null;
        if (!isCenterStaff && appointment.ParentId != userId)
            throw new UnauthorizedAccessException("APPOINTMENT_ACCESS_DENIED");
        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.CancelledByParent or AppointmentStatus.CancelledByCenter)
            throw new InvalidOperationException("APPOINTMENT_CANNOT_BE_CANCELLED");
        if (!isCenterStaff && appointment.StartAtUtc - DateTimeOffset.UtcNow < TimeSpan.FromHours(24))
            throw new InvalidOperationException("CANCELLATION_WINDOW_EXPIRED");

        var from = appointment.Status;
        appointment.Status = isCenterStaff
            ? AppointmentStatus.CancelledByCenter
            : AppointmentStatus.CancelledByParent;
        appointment.MarkUpdated();
        await InvalidateRemindersAsync(appointment.Id, cancellationToken);
        _db.AppointmentStatusHistories.Add(new AppointmentStatusHistory
        {
            AppointmentId = appointment.Id,
            FromStatus = from,
            ToStatus = appointment.Status,
            ChangedByUserId = userId,
            Reason = request.Reason
        });
        await _db.SaveChangesAsync(cancellationToken);
        return Map(appointment);
    }

    public async Task<AppointmentResponse?> RescheduleAsync(
        Guid appointmentId,
        Guid userId,
        bool isCenterStaff,
        RescheduleAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _db.Appointments.FirstOrDefaultAsync(x => x.Id == appointmentId, cancellationToken);
        if (appointment is null) return null;
        if (!isCenterStaff && appointment.ParentId != userId)
            throw new UnauthorizedAccessException("APPOINTMENT_ACCESS_DENIED");
        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.CancelledByParent or AppointmentStatus.CancelledByCenter)
            throw new InvalidOperationException("APPOINTMENT_CANNOT_BE_RESCHEDULED");
        if (!isCenterStaff && appointment.StartAtUtc - DateTimeOffset.UtcNow < TimeSpan.FromHours(24))
            throw new InvalidOperationException("RESCHEDULE_WINDOW_EXPIRED");

        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        try
        {
            var service = await _db.Services.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == appointment.ServiceId, cancellationToken)
                ?? throw new KeyNotFoundException("SERVICE_NOT_FOUND");
            // Only center staff may hand the appointment to another specialist of the same center.
            var specialistId = isCenterStaff && request.SpecialistId.HasValue
                ? request.SpecialistId.Value
                : appointment.SpecialistId;
            var specialist = await _db.Specialists.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == specialistId, cancellationToken)
                ?? throw new KeyNotFoundException("SPECIALIST_NOT_FOUND");
            if (specialistId != appointment.SpecialistId &&
                (!specialist.IsActive || specialist.CenterId != appointment.CenterId))
                throw new KeyNotFoundException("SPECIALIST_NOT_FOUND");

            var startUtc = request.StartAtUtc.ToUniversalTime();
            if (startUtc <= DateTimeOffset.UtcNow)
                throw new InvalidOperationException("APPOINTMENT_IN_PAST");
            var endUtc = startUtc.AddMinutes(service.DurationMinutes);
            await ValidateWorkingTimeAsync(
                specialistId, startUtc, endUtc, specialist, cancellationToken);

            var conflict = await _db.Appointments.AnyAsync(x =>
                x.Id != appointment.Id &&
                x.SpecialistId == specialistId &&
                x.Status != AppointmentStatus.CancelledByParent &&
                x.Status != AppointmentStatus.CancelledByCenter &&
                x.Status != AppointmentStatus.NoShow &&
                x.Status != AppointmentStatus.Completed &&
                startUtc < x.EndAtUtc &&
                endUtc > x.StartAtUtc,
                cancellationToken);
            if (conflict) throw new InvalidOperationException("SPECIALIST_ALREADY_BOOKED");

            var from = appointment.Status;
            appointment.RoomId = request.RoomId ?? appointment.RoomId;
            appointment.SpecialistId = specialistId;
            appointment.StartAtUtc = startUtc;
            appointment.EndAtUtc = endUtc;
            appointment.Status = AppointmentStatus.Rescheduled;
            appointment.MarkUpdated();

            await InvalidateRemindersAsync(appointment.Id, cancellationToken);
            CreateReminders(appointment);
            _db.AppointmentStatusHistories.Add(new AppointmentStatusHistory
            {
                AppointmentId = appointment.Id,
                FromStatus = from,
                ToStatus = AppointmentStatus.Rescheduled,
                ChangedByUserId = userId,
                Reason = request.Reason
            });
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Map(appointment);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<AppointmentResponse?> ConfirmAsync(
        Guid appointmentId,
        Guid userId,
        bool isCenterStaff,
        ConfirmAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _db.Appointments.FirstOrDefaultAsync(x => x.Id == appointmentId, cancellationToken);
        if (appointment is null) return null;
        if (!isCenterStaff && !await IsAssignedSpecialistAsync(appointment.SpecialistId, userId, cancellationToken))
            throw new UnauthorizedAccessException("APPOINTMENT_CONFIRMATION_DENIED");

        var from = appointment.Status;
        appointment.Status = AppointmentStatus.Confirmed;
        appointment.MarkUpdated();
        _db.AppointmentStatusHistories.Add(new AppointmentStatusHistory
        {
            AppointmentId = appointment.Id,
            FromStatus = from,
            ToStatus = AppointmentStatus.Confirmed,
            ChangedByUserId = userId,
            Reason = request.Notes
        });
        await _db.SaveChangesAsync(cancellationToken);
        return Map(appointment);
    }

    public async Task<AppointmentResponse?> CompleteAsync(
        Guid appointmentId,
        Guid userId,
        bool isCenterStaff,
        CompleteAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _db.Appointments.FirstOrDefaultAsync(x => x.Id == appointmentId, cancellationToken);
        if (appointment is null) return null;
        if (!isCenterStaff && !await IsAssignedSpecialistAsync(appointment.SpecialistId, userId, cancellationToken))
            throw new UnauthorizedAccessException("APPOINTMENT_COMPLETION_DENIED");

        var from = appointment.Status;
        appointment.Status = AppointmentStatus.Completed;
        appointment.MarkUpdated();
        await InvalidateRemindersAsync(appointment.Id, cancellationToken);
        _db.AppointmentStatusHistories.Add(new AppointmentStatusHistory
        {
            AppointmentId = appointment.Id,
            FromStatus = from,
            ToStatus = AppointmentStatus.Completed,
            ChangedByUserId = userId,
            Reason = request.Notes
        });
        await _db.SaveChangesAsync(cancellationToken);
        return Map(appointment);
    }

    private async Task EnsureGuardianCanBookAsync(
        Guid parentId, Guid childId, CancellationToken cancellationToken)
    {
        var authorized = await _db.ChildGuardians.AsNoTracking().AnyAsync(x =>
            x.ChildId == childId &&
            x.UserId == parentId &&
            x.CanBookAppointments,
            cancellationToken);
        if (!authorized) throw new UnauthorizedAccessException("CHILD_BOOKING_DENIED");

        var consentCaptured = await _db.Children.AsNoTracking()
            .AnyAsync(x => x.Id == childId && x.ConsentCaptured, cancellationToken);
        if (!consentCaptured) throw new InvalidOperationException("CHILD_CONSENT_REQUIRED");
    }

    private async Task EnsureCenterAdminCanBookAsync(
        Guid parentId, Guid childId, CancellationToken cancellationToken)
    {
        var authorized = await _db.ChildGuardians.AsNoTracking().AnyAsync(x =>
            x.ChildId == childId &&
            x.UserId == parentId,
            cancellationToken);
        if (!authorized) throw new UnauthorizedAccessException("CHILD_BOOKING_DENIED");

        var consentCaptured = await _db.Children.AsNoTracking()
            .AnyAsync(x => x.Id == childId && x.ConsentCaptured, cancellationToken);
        if (!consentCaptured) throw new InvalidOperationException("CHILD_CONSENT_REQUIRED");
    }

    private Task<bool> IsAssignedSpecialistAsync(
        Guid specialistId, Guid userId, CancellationToken cancellationToken)
        => _db.Specialists.AsNoTracking().AnyAsync(
            specialist => specialist.Id == specialistId && specialist.UserId == userId,
            cancellationToken);

    private async Task ValidateWorkingTimeAsync(
        Guid specialistId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        Specialist specialist,
        CancellationToken cancellationToken)
    {
        if (startUtc < DateTimeOffset.UtcNow)
            throw new ArgumentException("APPOINTMENT_IN_PAST");

        var centerTimeZone = TimeZoneInfo.FindSystemTimeZoneById("E. Africa Standard Time");
        var localStart = TimeZoneInfo.ConvertTime(startUtc, centerTimeZone);
        var localEnd = TimeZoneInfo.ConvertTime(endUtc, centerTimeZone);
        var schedule = await _db.SpecialistSchedules.AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.SpecialistId == specialistId &&
                x.DayOfWeek == (byte)localStart.DayOfWeek,
                cancellationToken);
        if (schedule is null ||
            localStart.TimeOfDay < schedule.StartTime.ToTimeSpan() ||
            localEnd.TimeOfDay > schedule.EndTime.ToTimeSpan())
            throw new InvalidOperationException("OUTSIDE_SPECIALIST_WORKING_HOURS");

        var leaveConflict = await _db.SpecialistTimeOffs.AsNoTracking().AnyAsync(x =>
            x.SpecialistId == specialistId &&
            startUtc < x.EndAtUtc &&
            endUtc > x.StartAtUtc,
            cancellationToken);
        if (leaveConflict) throw new InvalidOperationException("SPECIALIST_ON_TIME_OFF");
    }

    private void CreateReminders(Appointment appointment)
    {
        var egyptTimeZone = TimeZoneInfo.FindSystemTimeZoneById("E. Africa Standard Time");
        var local = TimeZoneInfo.ConvertTime(appointment.StartAtUtc, egyptTimeZone);
        var appointmentDay = new DateTimeOffset(
            local.Date.AddHours(9),
            egyptTimeZone.GetUtcOffset(local.Date.AddHours(9))).ToUniversalTime();

        _db.AppointmentReminders.AddRange(
            new AppointmentReminder
            {
                AppointmentId = appointment.Id,
                Type = ReminderType.Immediate,
                ScheduledAtUtc = DateTimeOffset.UtcNow
            },
            new AppointmentReminder
            {
                AppointmentId = appointment.Id,
                Type = ReminderType.AppointmentDay,
                ScheduledAtUtc = appointmentDay < DateTimeOffset.UtcNow
                    ? DateTimeOffset.UtcNow
                    : appointmentDay
            },
            new AppointmentReminder
            {
                AppointmentId = appointment.Id,
                Type = ReminderType.BeforeStart,
                ScheduledAtUtc = appointment.StartAtUtc.AddHours(-1)
            });
    }

    private async Task InvalidateRemindersAsync(Guid appointmentId, CancellationToken cancellationToken)
    {
        var reminders = await _db.AppointmentReminders
            .Where(x => x.AppointmentId == appointmentId && !x.IsCancelled && x.SentAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var reminder in reminders)
        {
            reminder.IsCancelled = true;
            reminder.MarkUpdated();
        }
    }

    private static AppointmentResponse Map(Appointment appointment)
        => new(
            appointment.Id,
            appointment.ParentId,
            appointment.ChildId,
            appointment.CenterId,
            appointment.SpecialistId,
            appointment.ServiceId,
            appointment.RoomId,
            appointment.StartAtUtc,
            appointment.EndAtUtc,
            appointment.Status,
            appointment.ParentNotes);
}
