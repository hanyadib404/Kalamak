namespace Kalamak.Contracts.Auth;

public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);
public sealed record CreateManagedAccountRequest(
    string FullName,
    string Email,
    string? PhoneNumber = null,
    string PreferredLanguage = "ar");
public sealed record ManagedAccountResponse(
    Guid UserId,
    string FullName,
    string Email,
    string TemporaryPassword);
public sealed record ManagedUserResponse(Guid UserId, string FullName, string Email);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
public sealed record CurrentUserResponse(Guid Id, string FullName, string Email, IReadOnlyList<string> Roles,
    string PreferredLanguage, string TimeZone);
