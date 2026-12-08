using Kalamak.Domain;
using Kalamak.Domain.Social;

namespace Kalamak.Contracts.Social;

public sealed record CreateCenterAdminPostRequest(
    string Text,
    string WhatsAppNumber);

public sealed record UpdatePostRequest(string Text);

public sealed record PostMediaResponse(
    Guid Id,
    string MediaType,
    string? FileName,
    long FileSizeBytes,
    string Url);

public sealed record PostResponse(
    Guid Id,
    Guid AuthorId,
    Guid? GroupId,
    Guid? CenterId,
    string Text,
    string? WhatsAppNumber,
    PostVisibility Visibility,
    bool IsApproved,
    int LikeCount,
    int CommentCount,
    IReadOnlyList<PostMediaResponse> Media,
    DateTimeOffset CreatedAt);

public sealed record CommentResponse(
    Guid Id,
    Guid AuthorId,
    Guid? ParentCommentId,
    string Text,
    DateTimeOffset CreatedAt);

public sealed record CreateCommentRequest(
    string Text,
    Guid? ParentCommentId = null);

public sealed record UpdateCommentRequest(string Text);

public sealed record GroupResponse(
    Guid Id,
    string NameAr,
    string NameEn,
    string DescriptionAr,
    string DescriptionEn,
    bool IsActive,
    int MemberCount);

public sealed record CreateGroupRequest(
    string NameAr,
    string NameEn,
    string DescriptionAr,
    string DescriptionEn);

public sealed record ReportPostRequest(string Reason);
