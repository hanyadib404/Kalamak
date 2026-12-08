using System.Text.Json;
using Kalamak.Application.Notifications;
using Kalamak.Contracts.Notifications;
using Kalamak.Domain;
using Kalamak.Domain.Identity;
using Kalamak.Domain.Notifications;
using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kalamak.Infrastructure.Notifications;

public sealed class NotificationService : INotificationService
{
    private readonly KalamakDbContext _db;

    public NotificationService(KalamakDbContext db) => _db = db;

    public async Task<IReadOnlyList<NotificationResponse>> GetAsync(
        Guid userId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var language = await _db.Users.AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => x.PreferredLanguage)
            .FirstOrDefaultAsync(cancellationToken) ?? "ar";

        var items = await _db.Notifications.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return items.Select(x => new NotificationResponse(
            x.Id,
            language == "en" ? x.TitleEn : x.TitleAr,
            language == "en" ? x.BodyEn : x.BodyAr,
            x.ActionUrl,
            x.IsRead,
            x.CreatedAt)).ToList();
    }

    public async Task<bool> MarkReadAsync(
        Guid notificationId, Guid userId, CancellationToken cancellationToken = default)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(x => x.Id == notificationId && x.UserId == userId, cancellationToken);
        if (notification is null) return false;
        notification.IsRead = true;
        notification.MarkUpdated();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task MarkAllReadAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var unread = await _db.Notifications
            .Where(x => x.UserId == userId && !x.IsRead)
            .ToListAsync(cancellationToken);
        foreach (var item in unread)
        {
            item.IsRead = true;
            item.MarkUpdated();
        }
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationPreferenceResponse>> GetPreferencesAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var preferences = await _db.NotificationPreferences.AsNoTracking()
            .Where(x => x.UserId == userId)
            .ToListAsync(cancellationToken);
        if (preferences.Count == 0)
            return Enum.GetValues<NotificationChannel>()
                .Select(x => new NotificationPreferenceResponse(x, x != NotificationChannel.WhatsApp))
                .ToList();
        return preferences.Select(x => new NotificationPreferenceResponse(x.Channel, x.IsEnabled)).ToList();
    }

    public async Task UpdatePreferencesAsync(
        Guid userId,
        UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken = default)
    {
        foreach (var preference in request.Preferences)
        {
            var existing = await _db.NotificationPreferences.FirstOrDefaultAsync(x =>
                x.UserId == userId && x.Channel == preference.Channel, cancellationToken);
            if (existing is null)
            {
                _db.NotificationPreferences.Add(new NotificationPreference
                {
                    UserId = userId,
                    Channel = preference.Channel,
                    IsEnabled = preference.IsEnabled
                });
            }
            else
            {
                existing.IsEnabled = preference.IsEnabled;
                existing.MarkUpdated();
            }
        }

        var userPreference = await _db.UserPreferences.FirstOrDefaultAsync(
            x => x.UserId == userId, cancellationToken);
        if (userPreference is null)
        {
            _db.UserPreferences.Add(new UserPreference
            {
                UserId = userId,
                WhatsAppOptIn = request.WhatsAppOptIn
            });
        }
        else
        {
            userPreference.WhatsAppOptIn = request.WhatsAppOptIn;
            userPreference.MarkUpdated();
        }
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RegisterDeviceTokenAsync(
        Guid userId,
        RegisterDeviceTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            throw new ArgumentException("DEVICE_TOKEN_REQUIRED");
        var existing = await _db.DeviceTokens.FirstOrDefaultAsync(x =>
            x.UserId == userId && x.Token == request.Token.Trim(), cancellationToken);
        if (existing is null)
        {
            _db.DeviceTokens.Add(new DeviceToken
            {
                UserId = userId,
                Token = request.Token.Trim(),
                Platform = request.Platform.Trim(),
                IsActive = true
            });
        }
        else
        {
            existing.IsActive = true;
            existing.Platform = request.Platform.Trim();
            existing.MarkUpdated();
        }
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Guid> QueueAsync(
        QueueNotificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var userPreference = await _db.NotificationPreferences.AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.UserId == request.UserId &&
                x.Channel == request.Channel,
                cancellationToken);
        if (userPreference is not null && !userPreference.IsEnabled)
            return Guid.Empty;

        if (request.Channel == NotificationChannel.WhatsApp)
        {
            var optIn = await _db.UserPreferences.AsNoTracking()
                .Where(x => x.UserId == request.UserId)
                .Select(x => x.WhatsAppOptIn)
                .FirstOrDefaultAsync(cancellationToken);
            if (!optIn) return Guid.Empty;
        }

        var payload = JsonDocument.Parse(request.PayloadJson).RootElement.Clone();
        var item = new NotificationQueueItem
        {
            AppointmentId = request.AppointmentId,
            UserId = request.UserId,
            Channel = request.Channel,
            EventType = request.EventType,
            PayloadJson = payload.GetRawText(),
            ScheduledAtUtc = request.ScheduledAtUtc ?? DateTimeOffset.UtcNow,
            Status = NotificationStatus.Pending,
            IdempotencyKey = $"{request.AppointmentId:N}:{request.EventType}:{request.Channel}:{request.UserId:N}"
        };
        var existing = await _db.NotificationQueue.FirstOrDefaultAsync(
            x => x.IdempotencyKey == item.IdempotencyKey, cancellationToken);
        if (existing is not null) return existing.Id;

        _db.NotificationQueue.Add(item);
        await _db.SaveChangesAsync(cancellationToken);
        return item.Id;
    }
}
