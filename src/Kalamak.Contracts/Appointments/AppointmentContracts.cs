using Kalamak.Domain;

namespace Kalamak.Contracts.Appointments;

public sealed record AvailableSlotResponse(
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    Guid SpecialistId,
    Guid ServiceId);

public sealed record AvailableSlotsRequest(
    Guid SpecialistId,
    Guid ServiceId,
    DateOnly Date);

public sealed record CreateAppointmentRequest(
    Guid SpecialistId,
    Guid ServiceId,
    Guid ChildId,
    Guid? RoomId,
    DateTimeOffset StartAtUtc,
    Guid? IdempotencyKey,
    string? ParentNotes);

public sealed record ScheduleAppointmentRequest(
    Guid ParentId,
    CreateAppointmentRequest Appointment);

public sealed record AppointmentResponse(
    Guid Id,
    Guid ParentId,
    Guid ChildId,
    Guid CenterId,
    Guid SpecialistId,
    Guid ServiceId,
    Guid? RoomId,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    AppointmentStatus Status,
    string? ParentNotes);

public sealed record CancelAppointmentRequest(string? Reason);

public sealed record RescheduleAppointmentRequest(
    Guid? RoomId,
    DateTimeOffset StartAtUtc,
    string? Reason,
    /// <summary>Center staff only: move the appointment to another specialist.</summary>
    Guid? SpecialistId = null);

public sealed record ConfirmAppointmentRequest(string? Notes);

public sealed record CompleteAppointmentRequest(string? Notes);

public sealed record PagedAppointmentsResponse(
    IReadOnlyList<MyAppointmentResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record MyAppointmentResponse(
    Guid Id,
    Guid ChildId,
    string ChildName,
    Guid SpecialistId,
    string SpecialistName,
    Guid ServiceId,
    string ServiceName,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    AppointmentStatus Status,
    /// <summary>Filled for center staff, who see every family's appointments.</summary>
    string? ParentName = null);
