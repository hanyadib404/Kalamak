using Kalamak.Contracts.Appointments;

namespace Kalamak.Application.Appointments;

public interface IAppointmentService
{
    Task<IReadOnlyList<AvailableSlotResponse>> GetAvailableSlotsAsync(
        Guid userId, AvailableSlotsRequest request, CancellationToken cancellationToken = default);
    Task<AppointmentResponse> CreateAsync(
        Guid parentId, CreateAppointmentRequest request, CancellationToken cancellationToken = default);
    Task<AppointmentResponse> CreateForParentAsync(
        Guid actorId, Guid parentId, CreateAppointmentRequest request, CancellationToken cancellationToken = default);
    Task<AppointmentResponse?> GetAsync(
        Guid appointmentId, Guid userId, bool isPlatformAdmin,
        CancellationToken cancellationToken = default);
    Task<PagedAppointmentsResponse> GetMyAppointmentsAsync(
        Guid userId, bool includeSpecialistAppointments, int page, int pageSize,
        DateTimeOffset? from = null, DateTimeOffset? to = null,
        CancellationToken cancellationToken = default);
    /// <summary>All of the center's appointments, for center staff (single-center deployment).</summary>
    Task<PagedAppointmentsResponse> GetCenterAppointmentsAsync(
        int page, int pageSize, DateTimeOffset? from = null, DateTimeOffset? to = null,
        CancellationToken cancellationToken = default);
    Task<AppointmentResponse?> CancelAsync(
        Guid appointmentId, Guid userId, bool isCenterStaff, CancelAppointmentRequest request,
        CancellationToken cancellationToken = default);
    Task<AppointmentResponse?> RescheduleAsync(
        Guid appointmentId, Guid userId, bool isCenterStaff, RescheduleAppointmentRequest request,
        CancellationToken cancellationToken = default);
    Task<AppointmentResponse?> ConfirmAsync(
        Guid appointmentId, Guid userId, bool isCenterStaff, ConfirmAppointmentRequest request,
        CancellationToken cancellationToken = default);
    Task<AppointmentResponse?> CompleteAsync(
        Guid appointmentId, Guid userId, bool isCenterStaff, CompleteAppointmentRequest request,
        CancellationToken cancellationToken = default);
}
