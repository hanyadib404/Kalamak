using Kalamak.Contracts.Centers;

namespace Kalamak.Application.Centers;

public interface ICenterService
{
    Task<PagedResult<CenterSummaryResponse>> SearchCentersAsync(
        string? query, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<CenterResponse?> GetCenterAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CenterResponse?> ApproveCenterAsync(Guid centerId, CancellationToken cancellationToken = default);
    Task<SpecialistResponse> CreateSpecialistAsync(Guid centerId, Guid userId, bool isPlatformAdmin,
        CreateSpecialistRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<SpecialistResponse>> SearchSpecialistsAsync(
        Guid? centerId, Guid? serviceId, string? query, int page, int pageSize,
        CancellationToken cancellationToken = default);
    Task<SpecialistResponse?> GetSpecialistAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SpecialistServiceResponse>> GetServicesAsync(
        Guid centerId, CancellationToken cancellationToken = default);
    Task<SpecialistServiceResponse> CreateServiceAsync(Guid centerId, Guid userId, bool isPlatformAdmin,
        CreateServiceRequest request, CancellationToken cancellationToken = default);
    Task<SpecialistScheduleResponse> UpsertScheduleAsync(Guid specialistId, Guid userId, bool isPlatformAdmin,
        UpsertScheduleRequest request, CancellationToken cancellationToken = default);
}
