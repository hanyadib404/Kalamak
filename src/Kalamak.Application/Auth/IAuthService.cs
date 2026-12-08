using Kalamak.Contracts.Auth;

namespace Kalamak.Application.Auth;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<bool> LogoutAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task<CurrentUserResponse?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ManagedUserResponse>> GetParentAccountsAsync(CancellationToken cancellationToken = default);
    Task<ManagedAccountResponse> CreateParentAccountAsync(
        CreateManagedAccountRequest request, CancellationToken cancellationToken = default);
    Task<ManagedAccountResponse> CreateSpecialistAccountAsync(
        CreateManagedAccountRequest request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
}
