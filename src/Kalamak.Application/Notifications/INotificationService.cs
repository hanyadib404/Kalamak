using Kalamak.Contracts.Notifications;

namespace Kalamak.Application.Notifications;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationResponse>> GetAsync(
        Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> MarkReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationPreferenceResponse>> GetPreferencesAsync(
        Guid userId, CancellationToken cancellationToken = default);
    Task UpdatePreferencesAsync(
        Guid userId, UpdateNotificationPreferencesRequest request, CancellationToken cancellationToken = default);
    Task RegisterDeviceTokenAsync(
        Guid userId, RegisterDeviceTokenRequest request, CancellationToken cancellationToken = default);
    Task<Guid> QueueAsync(
        QueueNotificationRequest request, CancellationToken cancellationToken = default);
}
