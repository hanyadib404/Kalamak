using Kalamak.Domain;

namespace Kalamak.Contracts.Children;

public sealed record CreateChildRequest(
    string FullName,
    DateOnly DateOfBirth,
    Gender Gender,
    string? ProfilePictureUrl,
    string? ParentNotes,
    string? MedicalHistory,
    bool ConsentAccepted,
    string PreferredLanguage = "ar");

public sealed record UpdateChildRequest(
    string FullName,
    DateOnly DateOfBirth,
    Gender Gender,
    string? ProfilePictureUrl,
    string? ParentNotes,
    string? MedicalHistory);

public sealed record ChildResponse(
    Guid Id,
    string FullName,
    DateOnly DateOfBirth,
    Gender Gender,
    string? ProfilePictureUrl,
    string? ParentNotes,
    string PreferredLanguage,
    bool ConsentCaptured,
    DateTimeOffset? ConsentCapturedAt);

public sealed record AddGuardianRequest(
    Guid UserId,
    GuardianRelation Relation,
    bool CanBookAppointments,
    bool CanViewReports);

public sealed record ChildGuardianResponse(
    Guid Id,
    Guid UserId,
    GuardianRelation Relation,
    bool CanBookAppointments,
    bool CanViewReports);
