using Kalamak.Domain;

namespace Kalamak.Contracts.Notifications;

public sealed record NotificationResponse(
    Guid Id,
    string Title,
    string Body,
    string? ActionUrl,
    bool IsRead,
    DateTimeOffset CreatedAt);

public sealed record NotificationPreferenceResponse(
    NotificationChannel Channel,
    bool IsEnabled);

public sealed record UpdateNotificationPreferencesRequest(
    IReadOnlyList<NotificationPreferenceResponse> Preferences,
    bool WhatsAppOptIn);

public sealed record RegisterDeviceTokenRequest(
    string Token,
    string Platform = "web");

public sealed record QueueNotificationRequest(
    Guid UserId,
    NotificationChannel Channel,
    string EventType,
    string PayloadJson,
    DateTimeOffset? ScheduledAtUtc = null,
    Guid? AppointmentId = null);
