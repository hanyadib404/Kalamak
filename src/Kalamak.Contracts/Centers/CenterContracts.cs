using Kalamak.Domain;

namespace Kalamak.Contracts.Centers;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record CenterSummaryResponse(
    Guid Id,
    string NameAr,
    string NameEn,
    string? LogoUrl,
    string? Address,
    CenterStatus Status);

public sealed record CenterResponse(
    Guid Id,
    string NameAr,
    string NameEn,
    string DescriptionAr,
    string DescriptionEn,
    string? LogoUrl,
    string? Phone,
    string? Email,
    string? Address,
    CenterStatus Status);

public sealed record SpecialistResponse(
    Guid Id,
    Guid CenterId,
    string FullName,
    string? ProfilePictureUrl,
    string Qualifications,
    int ExperienceYears,
    string BiographyAr,
    string BiographyEn,
    IReadOnlyList<string> Specializations,
    int SessionDurationMinutes,
    decimal SessionPrice,
    bool IsActive);

public sealed record CreateSpecialistRequest(
    Guid UserId,
    string FullName,
    string? ProfilePictureUrl,
    string Qualifications,
    int ExperienceYears,
    string BiographyAr,
    string BiographyEn,
    IReadOnlyList<string>? Specializations,
    int SessionDurationMinutes,
    decimal SessionPrice);

public sealed record CreateManagedSpecialistRequest(
    string FullName,
    string Email,
    string? PhoneNumber,
    string? ProfilePictureUrl,
    string Qualifications,
    int ExperienceYears,
    string BiographyAr,
    string BiographyEn,
    IReadOnlyList<string>? Specializations,
    int SessionDurationMinutes,
    decimal SessionPrice);

public sealed record CreatedSpecialistResponse(
    SpecialistResponse Specialist,
    Kalamak.Contracts.Auth.ManagedAccountResponse Account);

public sealed record SpecialistServiceResponse(
    Guid Id,
    string NameAr,
    string NameEn,
    int DurationMinutes,
    decimal Price,
    bool IsActive);

public sealed record CreateServiceRequest(
    string NameAr,
    string NameEn,
    int DurationMinutes,
    decimal Price);


public sealed record UpdateServiceRequest(
    string NameAr,
    string NameEn,
    int DurationMinutes,
    decimal Price,
    bool IsActive);

public sealed record SpecialistScheduleResponse(
    Guid Id,
    Guid SpecialistId,
    byte DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BufferMinutes);

public sealed record UpsertScheduleRequest(
    byte DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BufferMinutes);
