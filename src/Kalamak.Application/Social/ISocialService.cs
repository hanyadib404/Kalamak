using Kalamak.Contracts.Social;

namespace Kalamak.Application.Social;

public interface ISocialService
{
    Task<IReadOnlyList<PostResponse>> GetFeedAsync(
        Guid? userId, Guid? groupId, string? query, int page, int pageSize,
        CancellationToken cancellationToken = default);
    Task<PostResponse?> GetPostAsync(Guid postId, Guid? userId, CancellationToken cancellationToken = default);
    Task<PostResponse> CreateCenterAdminPostAsync(
        Guid authorId, CreateCenterAdminPostRequest request, byte[]? imageContent,
        string? imageContentType, CancellationToken cancellationToken = default);
    Task<PostResponse?> UpdatePostAsync(
        Guid postId, Guid userId, UpdatePostRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeletePostAsync(
        Guid postId, Guid userId, bool isPlatformAdmin, CancellationToken cancellationToken = default);
    Task<bool> ToggleLikeAsync(
        Guid postId, Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CommentResponse>> GetCommentsAsync(
        Guid postId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<CommentResponse> CreateCommentAsync(
        Guid postId, Guid authorId, CreateCommentRequest request,
        CancellationToken cancellationToken = default);
    Task<CommentResponse?> UpdateCommentAsync(
        Guid commentId, Guid userId, UpdateCommentRequest request,
        CancellationToken cancellationToken = default);
    Task<bool> DeleteCommentAsync(
        Guid commentId, Guid userId, bool isPlatformAdmin,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroupResponse>> GetGroupsAsync(
        string? query, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> JoinGroupAsync(
        Guid groupId, Guid userId, CancellationToken cancellationToken = default);
    Task<bool> LeaveGroupAsync(
        Guid groupId, Guid userId, CancellationToken cancellationToken = default);
    Task<Guid> ReportPostAsync(
        Guid postId, Guid reporterId, ReportPostRequest request,
        CancellationToken cancellationToken = default);
}
