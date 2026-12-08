using Kalamak.Domain.Common;

namespace Kalamak.Domain.Identity;

public sealed class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? ReplacedByTokenHash { get; set; }
    public string? CreatedByIp { get; set; }
    public ApplicationUser User { get; set; } = null!;
}

public sealed class UserPreference : BaseEntity
{
    public Guid UserId { get; set; }
    public string Language { get; set; } = "ar";
    public string TimeZone { get; set; } = "Africa/Cairo";
    public bool WhatsAppOptIn { get; set; }
    public bool PushOptIn { get; set; } = true;
    public bool InAppOptIn { get; set; } = true;
    public ApplicationUser User { get; set; } = null!;
}

public sealed class UserConsent : BaseEntity
{
    public Guid UserId { get; set; }
    public string ConsentType { get; set; } = string.Empty;
    public string Version { get; set; } = "1";
    public bool Accepted { get; set; }
    public DateTimeOffset AcceptedAt { get; set; }
    public ApplicationUser User { get; set; } = null!;
}
