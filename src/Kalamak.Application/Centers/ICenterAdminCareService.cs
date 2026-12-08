using Kalamak.Contracts.Appointments;
using Kalamak.Contracts.Auth;
using Kalamak.Contracts.Centers;
using Kalamak.Contracts.Children;

namespace Kalamak.Application.Centers;

public interface ICenterAdminCareService
{
    Task<IReadOnlyList<ManagedUserResponse>> GetParentsAsync(CancellationToken cancellationToken = default);
    Task<ManagedAccountResponse> CreateParentAsync(
        CreateManagedAccountRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ChildResponse>> GetChildrenForParentAsync(
        Guid actorId, Guid parentId, CancellationToken cancellationToken = default);
    Task<ChildResponse> CreateChildAsync(
        Guid actorId, Guid parentId, CreateChildRequest request, CancellationToken cancellationToken = default);
    Task<CreatedSpecialistResponse> CreateSpecialistAsync(
        Guid centerId, Guid actorId, CreateManagedSpecialistRequest request,
        CancellationToken cancellationToken = default);
    Task<AppointmentResponse> ScheduleAppointmentAsync(
        Guid actorId, ScheduleAppointmentRequest request, CancellationToken cancellationToken = default);
}
