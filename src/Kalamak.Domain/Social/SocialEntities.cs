using Kalamak.Domain.Common;
using Kalamak.Domain.Centers;
using Kalamak.Domain.Identity;

namespace Kalamak.Domain.Social;

public sealed class Post : BaseEntity
{
    public Guid AuthorId { get; set; }
    public Guid? GroupId { get; set; }
    public Guid? CenterId { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? WhatsAppNumber { get; set; }
    public PostVisibility Visibility { get; set; } = PostVisibility.Parents;
    public bool IsApproved { get; set; } = true;
    public ApplicationUser Author { get; set; } = null!;
    public ParentGroup? Group { get; set; }
    public Center? Center { get; set; }
    public ICollection<PostMedia> Media { get; set; } = new List<PostMedia>();
    public ICollection<PostLike> Likes { get; set; } = new List<PostLike>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}

public sealed class PostMedia : BaseEntity
{
    public Guid PostId { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string MediaType { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public long FileSizeBytes { get; set; }
    public Post Post { get; set; } = null!;
}

public sealed class PostLike : BaseEntity
{
    public Guid PostId { get; set; }
    public Guid UserId { get; set; }
    public Post Post { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}

public sealed class Comment : BaseEntity
{
    public Guid PostId { get; set; }
    public Guid AuthorId { get; set; }
    public Guid? ParentCommentId { get; set; }
    public string Text { get; set; } = string.Empty;
    public Post Post { get; set; } = null!;
    public ApplicationUser Author { get; set; } = null!;
}

public sealed class ParentGroup : BaseEntity
{
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public ICollection<GroupMember> Members { get; set; } = new List<GroupMember>();
    public ICollection<Post> Posts { get; set; } = new List<Post>();
}

public sealed class GroupMember : BaseEntity
{
    public Guid GroupId { get; set; }
    public Guid UserId { get; set; }
    public bool IsModerator { get; set; }
    public ParentGroup Group { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}
