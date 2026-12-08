using Kalamak.Domain.Common;
using Kalamak.Domain.Identity;

namespace Kalamak.Domain.Notifications;

public sealed class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public string TitleAr { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string BodyAr { get; set; } = string.Empty;
    public string BodyEn { get; set; } = string.Empty;
    public string? ActionUrl { get; set; }
    public bool IsRead { get; set; }
    public ApplicationUser User { get; set; } = null!;
}

public sealed class NotificationPreference : BaseEntity
{
    public Guid UserId { get; set; }
    public NotificationChannel Channel { get; set; }
    public bool IsEnabled { get; set; }
    public ApplicationUser User { get; set; } = null!;
}

public sealed class DeviceToken : BaseEntity
{
    public Guid UserId { get; set; }
    public string Token { get; set; } = string.Empty;
    public string Platform { get; set; } = "web";
    public bool IsActive { get; set; } = true;
    public ApplicationUser User { get; set; } = null!;
}

public sealed class NotificationQueueItem : BaseEntity
{
    public Guid? AppointmentId { get; set; }
    public Guid UserId { get; set; }
    public NotificationChannel Channel { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    public NotificationStatus Status { get; set; } = NotificationStatus.Pending;
    public DateTimeOffset ScheduledAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAtUtc { get; set; }
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 5;
    public string? LastError { get; set; }
    public string? ProviderMessageId { get; set; }
    public string IdempotencyKey { get; set; } = Guid.NewGuid().ToString("N");
    public ApplicationUser User { get; set; } = null!;
}

public sealed class NotificationLog : BaseEntity
{
    public Guid QueueItemId { get; set; }
    public NotificationChannel Channel { get; set; }
    public NotificationStatus Status { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? Error { get; set; }
    public NotificationQueueItem QueueItem { get; set; } = null!;
}

public sealed class WhatsAppTemplate : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "ar";
    public string ProviderTemplateName { get; set; } = string.Empty;
    public string TemplateVersion { get; set; } = "1";
    public bool IsApproved { get; set; }
}
