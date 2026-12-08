using Kalamak.Domain.Common;
using Kalamak.Domain.Identity;

namespace Kalamak.Domain.Social;

public sealed class GroupPost : BaseEntity
{
    public Guid GroupId { get; set; }
    public Guid PostId { get; set; }
    public ParentGroup Group { get; set; } = null!;
    public Post Post { get; set; } = null!;
}

public sealed class PostReport : BaseEntity
{
    public Guid PostId { get; set; }
    public Guid ReporterId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool IsResolved { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public Post Post { get; set; } = null!;
    public ApplicationUser Reporter { get; set; } = null!;
}

public sealed class CenterPost : BaseEntity
{
    public Guid CenterId { get; set; }
    public Guid PostId { get; set; }
    public bool IsOfficial { get; set; } = true;
    public Post Post { get; set; } = null!;
}
