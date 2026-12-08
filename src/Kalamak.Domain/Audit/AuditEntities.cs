using Kalamak.Domain.Common;
using Kalamak.Domain.Identity;

namespace Kalamak.Domain.Audit;

public sealed class AuditLog : BaseEntity
{
    public Guid? ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? IpAddress { get; set; }
    public ApplicationUser? Actor { get; set; }
}

public sealed class SensitiveDataAccessLog : BaseEntity
{
    public Guid ActorUserId { get; set; }
    public Guid? ChildId { get; set; }
    public string Resource { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public ApplicationUser Actor { get; set; } = null!;
}
