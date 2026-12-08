using Kalamak.Application.Social;
using Kalamak.Contracts.Social;
using Kalamak.Domain;
using Kalamak.Domain.Audit;
using Kalamak.Domain.Social;
using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kalamak.Infrastructure.Social;

public sealed class SocialService : ISocialService
{
    private readonly KalamakDbContext _db;
    private readonly IPostImageStorage _imageStorage;

    public SocialService(KalamakDbContext db, IPostImageStorage imageStorage)
    {
        _db = db;
        _imageStorage = imageStorage;
    }

    public async Task<IReadOnlyList<PostResponse>> GetFeedAsync(
        Guid? userId,
        Guid? groupId,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var posts = _db.Posts.AsNoTracking()
            .Include(x => x.Media)
            .Include(x => x.Likes)
            .Include(x => x.Comments)
            .Where(x => x.IsApproved);
        // Visitors who are not signed in only see public posts.
        if (!userId.HasValue)
            posts = posts.Where(x => x.Visibility == PostVisibility.Public);

        if (groupId.HasValue)
            posts = posts.Where(x => x.GroupId == groupId.Value);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = query.Trim();
            posts = posts.Where(x => x.Text.Contains(text));
        }

        var items = await posts
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return items.Select(MapPost).ToList();
    }

    public async Task<PostResponse?> GetPostAsync(
        Guid postId, Guid? userId, CancellationToken cancellationToken = default)
    {
        var post = await _db.Posts.AsNoTracking()
            .Include(x => x.Media)
            .Include(x => x.Likes)
            .Include(x => x.Comments)
            .FirstOrDefaultAsync(x => x.Id == postId && x.IsApproved &&
                (userId.HasValue || x.Visibility == PostVisibility.Public), cancellationToken);
        return post is null ? null : MapPost(post);
    }

    public async Task<PostResponse> CreateCenterAdminPostAsync(
        Guid authorId,
        CreateCenterAdminPostRequest request,
        byte[]? imageContent,
        string? imageContentType,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            throw new ArgumentException("POST_TEXT_REQUIRED");
        if (request.Text.Trim().Length > 5000)
            throw new ArgumentException("POST_TEXT_TOO_LONG");

        var rawWhatsAppNumber = request.WhatsAppNumber?.Trim() ?? string.Empty;
        if (rawWhatsAppNumber.Any(character =>
                !(character is >= '0' and <= '9' or '+' or ' ' or '-' or '(' or ')')) ||
            rawWhatsAppNumber.Count(character => character == '+') > 1 ||
            (rawWhatsAppNumber.Contains('+') && rawWhatsAppNumber[0] != '+'))
            throw new ArgumentException("INVALID_WHATSAPP_NUMBER");

        var whatsappNumber = new string(rawWhatsAppNumber
            .Where(character => character is >= '0' and <= '9')
            .ToArray());
        if (whatsappNumber.Length is < 8 or > 15 || whatsappNumber[0] == '0')
            throw new ArgumentException("INVALID_WHATSAPP_NUMBER");
        if (imageContent is not null && string.IsNullOrWhiteSpace(imageContentType))
            throw new ArgumentException("INVALID_POST_IMAGE");

        var post = new Post
        {
            AuthorId = authorId,
            Text = request.Text.Trim(),
            WhatsAppNumber = whatsappNumber,
            // Center posts appear on the public home feed.
            Visibility = PostVisibility.Public,
            IsApproved = true
        };

        string? storageKey = null;
        if (imageContent is not null)
        {
            storageKey = await _imageStorage.SaveAsync(
                imageContent, imageContentType!, cancellationToken);
            post.Media.Add(new PostMedia
            {
                StorageKey = storageKey,
                MediaType = imageContentType!,
                FileName = Path.GetFileName(storageKey),
                FileSizeBytes = imageContent.LongLength
            });
        }

        _db.Posts.Add(post);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (storageKey is not null)
                await _imageStorage.DeleteAsync(storageKey, CancellationToken.None);
            throw;
        }
        await LogModerationAsync(authorId, post.Id, "post.create", cancellationToken);
        return MapPost(post);
    }

    public async Task<PostResponse?> UpdatePostAsync(
        Guid postId, Guid userId, UpdatePostRequest request,
        CancellationToken cancellationToken = default)
    {
        var post = await _db.Posts
            .Include(x => x.Media).Include(x => x.Likes).Include(x => x.Comments)
            .FirstOrDefaultAsync(x => x.Id == postId, cancellationToken);
        if (post is null) return null;
        if (post.AuthorId != userId)
            throw new UnauthorizedAccessException("POST_EDIT_DENIED");
        if (string.IsNullOrWhiteSpace(request.Text))
            throw new ArgumentException("POST_TEXT_REQUIRED");

        post.Text = request.Text.Trim();
        post.MarkUpdated();
        await _db.SaveChangesAsync(cancellationToken);
        return MapPost(post);
    }

    public async Task<bool> DeletePostAsync(
        Guid postId, Guid userId, bool isPlatformAdmin,
        CancellationToken cancellationToken = default)
    {
        var post = await _db.Posts.FirstOrDefaultAsync(x => x.Id == postId, cancellationToken);
        if (post is null) return false;
        if (!isPlatformAdmin && post.AuthorId != userId)
            throw new UnauthorizedAccessException("POST_DELETE_DENIED");
        post.SoftDelete();
        await _db.SaveChangesAsync(cancellationToken);
        await LogModerationAsync(userId, post.Id, "post.delete", cancellationToken);
        return true;
    }

    public async Task<bool> ToggleLikeAsync(
        Guid postId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (!await _db.Posts.AsNoTracking().AnyAsync(x => x.Id == postId && x.IsApproved, cancellationToken))
            return false;

        var like = await _db.PostLikes.FirstOrDefaultAsync(x =>
            x.PostId == postId && x.UserId == userId, cancellationToken);
        if (like is null)
        {
            _db.PostLikes.Add(new PostLike { PostId = postId, UserId = userId });
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        like.SoftDelete();
        await _db.SaveChangesAsync(cancellationToken);
        return false;
    }

    public async Task<IReadOnlyList<CommentResponse>> GetCommentsAsync(
        Guid postId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var comments = await _db.Comments.AsNoTracking()
            .Where(x => x.PostId == postId)
            .OrderBy(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return comments.Select(x => new CommentResponse(
            x.Id, x.AuthorId, x.ParentCommentId, x.Text, x.CreatedAt)).ToList();
    }

    public async Task<CommentResponse> CreateCommentAsync(
        Guid postId, Guid authorId, CreateCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await _db.Posts.AsNoTracking().AnyAsync(x => x.Id == postId && x.IsApproved, cancellationToken))
            throw new KeyNotFoundException("POST_NOT_FOUND");
        if (string.IsNullOrWhiteSpace(request.Text))
            throw new ArgumentException("COMMENT_TEXT_REQUIRED");
        if (request.Text.Trim().Length > 2000)
            throw new ArgumentException("COMMENT_TEXT_TOO_LONG");

        if (request.ParentCommentId.HasValue)
        {
            var parent = await _db.Comments.AsNoTracking().FirstOrDefaultAsync(x =>
                x.Id == request.ParentCommentId.Value && x.PostId == postId, cancellationToken);
            if (parent is null) throw new KeyNotFoundException("PARENT_COMMENT_NOT_FOUND");
        }

        var comment = new Comment
        {
            PostId = postId,
            AuthorId = authorId,
            ParentCommentId = request.ParentCommentId,
            Text = request.Text.Trim()
        };
        _db.Comments.Add(comment);
        await _db.SaveChangesAsync(cancellationToken);
        return new CommentResponse(comment.Id, comment.AuthorId, comment.ParentCommentId,
            comment.Text, comment.CreatedAt);
    }

    public async Task<CommentResponse?> UpdateCommentAsync(
        Guid commentId, Guid userId, UpdateCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        var comment = await _db.Comments.FirstOrDefaultAsync(x => x.Id == commentId, cancellationToken);
        if (comment is null) return null;
        if (comment.AuthorId != userId)
            throw new UnauthorizedAccessException("COMMENT_EDIT_DENIED");
        if (string.IsNullOrWhiteSpace(request.Text))
            throw new ArgumentException("COMMENT_TEXT_REQUIRED");
        comment.Text = request.Text.Trim();
        comment.MarkUpdated();
        await _db.SaveChangesAsync(cancellationToken);
        return new CommentResponse(comment.Id, comment.AuthorId, comment.ParentCommentId,
            comment.Text, comment.CreatedAt);
    }

    public async Task<bool> DeleteCommentAsync(
        Guid commentId, Guid userId, bool isPlatformAdmin,
        CancellationToken cancellationToken = default)
    {
        var comment = await _db.Comments.FirstOrDefaultAsync(x => x.Id == commentId, cancellationToken);
        if (comment is null) return false;
        if (!isPlatformAdmin && comment.AuthorId != userId)
            throw new UnauthorizedAccessException("COMMENT_DELETE_DENIED");
        comment.SoftDelete();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<GroupResponse>> GetGroupsAsync(
        string? query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var groups = _db.ParentGroups.AsNoTracking()
            .Include(x => x.Members)
            .Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = query.Trim();
            groups = groups.Where(x =>
                x.NameAr.Contains(text) ||
                x.NameEn.Contains(text) ||
                x.DescriptionAr.Contains(text) ||
                x.DescriptionEn.Contains(text));
        }
        var items = await groups.OrderBy(x => x.NameAr)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return items.Select(x => new GroupResponse(
            x.Id, x.NameAr, x.NameEn, x.DescriptionAr, x.DescriptionEn,
            x.IsActive, x.Members.Count)).ToList();
    }

    public async Task<bool> JoinGroupAsync(
        Guid groupId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (!await _db.ParentGroups.AsNoTracking().AnyAsync(x => x.Id == groupId && x.IsActive, cancellationToken))
            return false;
        if (await _db.GroupMembers.AnyAsync(x => x.GroupId == groupId && x.UserId == userId, cancellationToken))
            return true;
        _db.GroupMembers.Add(new GroupMember
        {
            GroupId = groupId,
            UserId = userId,
            IsModerator = false
        });
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> LeaveGroupAsync(
        Guid groupId, Guid userId, CancellationToken cancellationToken = default)
    {
        var membership = await _db.GroupMembers
            .FirstOrDefaultAsync(x => x.GroupId == groupId && x.UserId == userId, cancellationToken);
        if (membership is null) return false;
        membership.SoftDelete();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<Guid> ReportPostAsync(
        Guid postId, Guid reporterId, ReportPostRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await _db.Posts.AsNoTracking().AnyAsync(x => x.Id == postId, cancellationToken))
            throw new KeyNotFoundException("POST_NOT_FOUND");
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException("REPORT_REASON_REQUIRED");
        var report = new PostReport
        {
            PostId = postId,
            ReporterId = reporterId,
            Reason = request.Reason.Trim(),
            IsResolved = false
        };
        _db.PostReports.Add(report);
        await _db.SaveChangesAsync(cancellationToken);
        return report.Id;
    }

    private static PostResponse MapPost(Post post)
        => new(
            post.Id,
            post.AuthorId,
            post.GroupId,
            post.CenterId,
            post.Text,
            post.WhatsAppNumber,
            post.Visibility,
            post.IsApproved,
            post.Likes.Count,
            post.Comments.Count,
            post.Media.Select(x => new PostMediaResponse(
                x.Id, x.MediaType, x.FileName, x.FileSizeBytes, x.StorageKey)).ToList(),
            post.CreatedAt);

    private async Task LogModerationAsync(
        Guid userId, Guid postId, string action,
        CancellationToken cancellationToken)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = userId,
            Action = action,
            EntityName = "Post",
            EntityId = postId.ToString()
        });
        await _db.SaveChangesAsync(cancellationToken);
    }
}
