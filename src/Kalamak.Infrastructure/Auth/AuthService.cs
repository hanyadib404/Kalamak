using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Kalamak.Application.Auth;
using Kalamak.Contracts.Auth;
using Kalamak.Domain.Identity;
using Kalamak.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Kalamak.Infrastructure.Auth;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly KalamakDbContext _db;
    private readonly IConfiguration _configuration;

    public AuthService(UserManager<ApplicationUser> users, KalamakDbContext db, IConfiguration configuration)
    {
        _users = users;
        _db = db;
        _configuration = configuration;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByEmailAsync(request.Email.Trim());
        if (user is null || user.IsDeleted || !await _users.CheckPasswordAsync(user, request.Password))
            throw new UnauthorizedAccessException("INVALID_CREDENTIALS");

        return await IssueTokensAsync(user, ipAddress, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var hash = HashToken(request.RefreshToken);
        var current = await _db.RefreshTokens
            .Include(x => x.User)
            .SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);

        if (current is null || current.RevokedAt.HasValue || current.ExpiresAt <= DateTimeOffset.UtcNow)
            throw new UnauthorizedAccessException("INVALID_REFRESH_TOKEN");

        var (replacement, replacementPlainText) = CreateRefreshToken(current.UserId, ipAddress);
        current.RevokedAt = DateTimeOffset.UtcNow;
        current.ReplacedByTokenHash = replacement.TokenHash;
        _db.RefreshTokens.Add(replacement);
        await _db.SaveChangesAsync(cancellationToken);

        return await IssueAccessAndRefreshAsync(current.User, replacement, replacementPlainText, cancellationToken);
    }

    public async Task<bool> LogoutAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = HashToken(refreshToken);
        var token = await _db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (token is null) return false;

        token.RevokedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<CurrentUserResponse?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId.ToString());
        if (user is null || user.IsDeleted) return null;
        var roles = await _users.GetRolesAsync(user);

        return new CurrentUserResponse(user.Id, user.FullName, user.Email ?? string.Empty,
            roles.OrderBy(x => x).ToArray(), user.PreferredLanguage, user.TimeZone);
    }

    public async Task<IReadOnlyList<ManagedUserResponse>> GetParentAccountsAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var users = await _users.GetUsersInRoleAsync("Parent");
        return users
            .Where(user => !user.IsDeleted)
            .OrderBy(user => user.FullName)
            .Select(user => new ManagedUserResponse(
                user.Id, user.FullName, user.Email ?? string.Empty))
            .ToList();
    }

    public Task<ManagedAccountResponse> CreateParentAccountAsync(
        CreateManagedAccountRequest request, CancellationToken cancellationToken = default)
        => CreateManagedAccountAsync(request, "Parent", cancellationToken);

    public Task<ManagedAccountResponse> CreateSpecialistAccountAsync(
        CreateManagedAccountRequest request, CancellationToken cancellationToken = default)
        => CreateManagedAccountAsync(request, "Specialist", cancellationToken);

    public async Task ChangePasswordAsync(
        Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await _users.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException("USER_NOT_FOUND");
        var result = await _users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("|", result.Errors.Select(error => error.Code)));
    }

    private async Task<ManagedAccountResponse> CreateManagedAccountAsync(
        CreateManagedAccountRequest request, string role, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new ArgumentException("FULL_NAME_REQUIRED");
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ArgumentException("EMAIL_REQUIRED");

        var email = request.Email.Trim();
        if (await _users.FindByEmailAsync(email) is not null)
            throw new InvalidOperationException("EMAIL_ALREADY_EXISTS");

        var temporaryPassword = GenerateTemporaryPassword();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = email,
            UserName = email,
            PhoneNumber = request.PhoneNumber?.Trim(),
            PreferredLanguage = request.PreferredLanguage is "en" ? "en" : "ar"
        };

        var createResult = await _users.CreateAsync(user, temporaryPassword);
        if (!createResult.Succeeded)
            throw new InvalidOperationException(string.Join("|", createResult.Errors.Select(error => error.Code)));

        var roleResult = await _users.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            var deleteResult = await _users.DeleteAsync(user);
            var errors = roleResult.Errors.Select(error => error.Code).ToList();
            if (!deleteResult.Succeeded)
                errors.AddRange(deleteResult.Errors.Select(error => $"CLEANUP_{error.Code}"));
            throw new InvalidOperationException(string.Join("|", errors));
        }

        return new ManagedAccountResponse(user.Id, user.FullName, email, temporaryPassword);
    }

    private static string GenerateTemporaryPassword()
    {
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string digits = "23456789";
        const string symbols = "!@$%*-_?";
        var all = lower + upper + digits + symbols;
        var password = new char[20];
        password[0] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        password[1] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        password[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        password[3] = symbols[RandomNumberGenerator.GetInt32(symbols.Length)];
        for (var index = 4; index < password.Length; index++)
            password[index] = all[RandomNumberGenerator.GetInt32(all.Length)];

        for (var index = password.Length - 1; index > 0; index--)
        {
            var swapIndex = RandomNumberGenerator.GetInt32(index + 1);
            (password[index], password[swapIndex]) = (password[swapIndex], password[index]);
        }

        return new string(password);
    }

    private async Task<AuthResponse> IssueTokensAsync(ApplicationUser user, string? ipAddress, CancellationToken cancellationToken)
    {
        var (refresh, plainText) = CreateRefreshToken(user.Id, ipAddress);
        _db.RefreshTokens.Add(refresh);
        await _db.SaveChangesAsync(cancellationToken);
        return await IssueAccessAndRefreshAsync(user, refresh, plainText, cancellationToken);
    }

    private async Task<AuthResponse> IssueAccessAndRefreshAsync(
        ApplicationUser user,
        RefreshToken refresh,
        string refreshPlainText,
        CancellationToken cancellationToken)
    {
        var roles = await _users.GetRolesAsync(user);
        var accessMinutes = int.TryParse(_configuration["Jwt:AccessTokenMinutes"], out var minutes) ? minutes : 15;
        var expires = DateTimeOffset.UtcNow.AddMinutes(accessMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _configuration["Jwt:SigningKey"] ?? throw new InvalidOperationException("JWT_SIGNING_KEY_NOT_CONFIGURED")));

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expires.UtcDateTime,
            Issuer = _configuration["Jwt:Issuer"],
            Audience = _configuration["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };
        var handler = new JwtSecurityTokenHandler();
        var accessToken = handler.WriteToken(handler.CreateToken(descriptor));
        await Task.CompletedTask;

        return new AuthResponse(accessToken, expires,
            refreshPlainText, refresh.ExpiresAt);
    }

    private (RefreshToken Token, string PlainText) CreateRefreshToken(Guid userId, string? ipAddress)
    {
        var plainText = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var days = int.TryParse(_configuration["Jwt:RefreshTokenDays"], out var value) ? value : 14;
        var token = new RefreshToken
        {
            UserId = userId,
            TokenHash = HashToken(plainText),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(days),
            CreatedByIp = ipAddress,
            ReplacedByTokenHash = null
        };
        return (token, plainText);
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
