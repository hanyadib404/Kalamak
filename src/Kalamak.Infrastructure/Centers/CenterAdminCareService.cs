using Kalamak.Application.Appointments;
using Kalamak.Application.Auth;
using Kalamak.Application.Centers;
using Kalamak.Application.Children;
using Kalamak.Contracts.Appointments;
using Kalamak.Contracts.Auth;
using Kalamak.Contracts.Centers;
using Kalamak.Contracts.Children;
using Kalamak.Infrastructure.Persistence;

namespace Kalamak.Infrastructure.Centers;

public sealed class CenterAdminCareService : ICenterAdminCareService
{
    private readonly KalamakDbContext _db;
    private readonly IAuthService _auth;
    private readonly IChildService _children;
    private readonly ICenterService _centers;
    private readonly IAppointmentService _appointments;

    public CenterAdminCareService(
        KalamakDbContext db,
        IAuthService auth,
        IChildService children,
        ICenterService centers,
        IAppointmentService appointments)
    {
        _db = db;
        _auth = auth;
        _children = children;
        _centers = centers;
        _appointments = appointments;
    }

    public Task<IReadOnlyList<ManagedUserResponse>> GetParentsAsync(
        CancellationToken cancellationToken = default)
        => _auth.GetParentAccountsAsync(cancellationToken);

    public Task<ManagedAccountResponse> CreateParentAsync(
        CreateManagedAccountRequest request, CancellationToken cancellationToken = default)
        => _auth.CreateParentAccountAsync(request, cancellationToken);

    public Task<IReadOnlyList<ChildResponse>> GetChildrenForParentAsync(
        Guid actorId, Guid parentId, CancellationToken cancellationToken = default)
        => _children.GetChildrenForParentAsync(actorId, parentId, cancellationToken);

    public Task<ChildResponse> CreateChildAsync(
        Guid actorId, Guid parentId, CreateChildRequest request,
        CancellationToken cancellationToken = default)
        => _children.CreateForParentAsync(actorId, parentId, request, cancellationToken);

    public async Task<CreatedSpecialistResponse> CreateSpecialistAsync(
        Guid centerId, Guid actorId, CreateManagedSpecialistRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var account = await _auth.CreateSpecialistAccountAsync(
            new CreateManagedAccountRequest(request.FullName, request.Email, request.PhoneNumber),
            cancellationToken);
        var specialist = await _centers.CreateSpecialistAsync(
            centerId,
            actorId,
            false,
            new CreateSpecialistRequest(
                account.UserId,
                request.FullName,
                request.ProfilePictureUrl,
                request.Qualifications,
                request.ExperienceYears,
                request.BiographyAr,
                request.BiographyEn,
                request.Specializations,
                request.SessionDurationMinutes,
                request.SessionPrice),
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new CreatedSpecialistResponse(specialist, account);
    }

    public Task<AppointmentResponse> ScheduleAppointmentAsync(
        Guid actorId, ScheduleAppointmentRequest request, CancellationToken cancellationToken = default)
        => _appointments.CreateForParentAsync(
            actorId, request.ParentId, request.Appointment, cancellationToken);
}
