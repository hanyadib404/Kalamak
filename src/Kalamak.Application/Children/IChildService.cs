using Kalamak.Contracts.Children;

namespace Kalamak.Application.Children;

public interface IChildService
{
    Task<ChildResponse> CreateAsync(Guid parentId, CreateChildRequest request, CancellationToken cancellationToken = default);
    Task<ChildResponse> CreateForParentAsync(
        Guid actorId, Guid parentId, CreateChildRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ChildResponse>> GetMyChildrenAsync(Guid parentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ChildResponse>> GetChildrenForParentAsync(
        Guid actorId, Guid parentId, CancellationToken cancellationToken = default);
    Task<ChildResponse?> GetAsync(Guid childId, Guid userId, bool isPlatformAdmin, bool isSpecialist,
        CancellationToken cancellationToken = default);
    Task<ChildResponse?> UpdateAsync(Guid childId, Guid parentId, UpdateChildRequest request,
        CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid childId, Guid parentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ChildGuardianResponse>> GetGuardiansAsync(Guid childId, Guid parentId,
        CancellationToken cancellationToken = default);
    Task<ChildGuardianResponse?> AddGuardianAsync(Guid childId, Guid parentId, AddGuardianRequest request,
        CancellationToken cancellationToken = default);
}
