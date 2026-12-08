namespace Kalamak.Worker;

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Kalamak.Domain;
using Kalamak.Domain.Identity;
using Kalamak.Domain.Notifications;
using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public sealed class Worker(
    ILogger<Worker> logger,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingAsync(stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Notification queue processing failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ProcessPendingAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<KalamakDbContext>();
        var now = DateTimeOffset.UtcNow;
        var items = await db.NotificationQueue
            .Where(x =>
                x.Status == NotificationStatus.Pending &&
                x.ScheduledAtUtc <= now &&
                x.AttemptCount < x.MaxAttempts)
            .OrderBy(x => x.ScheduledAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);

        foreach (var item in items)
        {
            item.Status = NotificationStatus.Processing;
            item.AttemptCount++;
            item.ProcessedAtUtc = null;
            await db.SaveChangesAsync(cancellationToken);

            try
            {
                await DeliverAsync(db, item, cancellationToken);
                item.Status = NotificationStatus.Sent;
                item.ProcessedAtUtc = DateTimeOffset.UtcNow;
                item.LastError = null;
                db.NotificationLogs.Add(new NotificationLog
                {
                    QueueItemId = item.Id,
                    Channel = item.Channel,
                    Status = NotificationStatus.Sent,
                    ProviderMessageId = item.ProviderMessageId
                });
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                item.LastError = exception.Message;
                if (item.AttemptCount >= item.MaxAttempts)
                {
                    item.Status = NotificationStatus.DeadLetter;
                    item.ProcessedAtUtc = DateTimeOffset.UtcNow;
                }
                else
                {
                    item.Status = NotificationStatus.Pending;
                    item.ScheduledAtUtc = DateTimeOffset.UtcNow
                        .AddSeconds(Math.Pow(2, item.AttemptCount) * 5);
                }

                db.NotificationLogs.Add(new NotificationLog
                {
                    QueueItemId = item.Id,
                    Channel = item.Channel,
                    Status = item.Status,
                    Error = exception.Message
                });
                await db.SaveChangesAsync(cancellationToken);
                logger.LogWarning(exception, "Notification {QueueId} delivery failed", item.Id);
            }
        }
    }

    private async Task DeliverAsync(
        KalamakDbContext db,
        NotificationQueueItem item,
        CancellationToken cancellationToken)
    {
        var payload = JsonDocument.Parse(item.PayloadJson).RootElement;
        var titleAr = payload.TryGetProperty("titleAr", out var arTitle)
            ? arTitle.GetString() ?? "إشعار كلامك"
            : "إشعار كلامك";
        var titleEn = payload.TryGetProperty("titleEn", out var enTitle)
            ? enTitle.GetString() ?? "Kalamak notification"
            : "Kalamak notification";
        var bodyAr = payload.TryGetProperty("bodyAr", out var arBody)
            ? arBody.GetString() ?? ""
            : "";
        var bodyEn = payload.TryGetProperty("bodyEn", out var enBody)
            ? enBody.GetString() ?? ""
            : "";
        var actionUrl = payload.TryGetProperty("actionUrl", out var url)
            ? url.GetString()
            : null;

        if (item.Channel == NotificationChannel.InApp)
        {
            db.Notifications.Add(new Kalamak.Domain.Notifications.Notification
            {
                UserId = item.UserId,
                TitleAr = titleAr,
                TitleEn = titleEn,
                BodyAr = bodyAr,
                BodyEn = bodyEn,
                ActionUrl = actionUrl,
                IsRead = false
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (item.Channel == NotificationChannel.FirebasePush)
        {
            await SendFirebaseAsync(db, item, titleAr, titleEn, bodyAr, bodyEn, actionUrl, cancellationToken);
        }
        else if (item.Channel == NotificationChannel.WhatsApp)
        {
            await SendWhatsAppAsync(db, item, titleAr, bodyAr, cancellationToken);
        }
    }

    private async Task SendFirebaseAsync(
        KalamakDbContext db,
        NotificationQueueItem item,
        string titleAr,
        string titleEn,
        string bodyAr,
        string bodyEn,
        string? actionUrl,
        CancellationToken cancellationToken)
    {
        var credentialsJson = configuration["Firebase:CredentialsJson"];
        if (string.IsNullOrWhiteSpace(credentialsJson))
            throw new InvalidOperationException("FIREBASE_CREDENTIALS_NOT_CONFIGURED");

        if (FirebaseApp.DefaultInstance is null)
        {
            FirebaseApp.Create(new AppOptions
            {
                Credential = GoogleCredential.FromJson(credentialsJson)
            });
        }

        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == item.UserId, cancellationToken);
        var language = user?.PreferredLanguage == "en" ? "en" : "ar";
        var tokens = await db.DeviceTokens.AsNoTracking()
            .Where(x => x.UserId == item.UserId && x.IsActive)
            .Select(x => x.Token)
            .ToListAsync(cancellationToken);
        if (tokens.Count == 0) throw new InvalidOperationException("NO_ACTIVE_DEVICE_TOKEN");

        var message = new FirebaseAdmin.Messaging.MulticastMessage
        {
            Tokens = tokens,
            Notification = new FirebaseAdmin.Messaging.Notification
            {
                Title = language == "en" ? titleEn : titleAr,
                Body = language == "en" ? bodyEn : bodyAr
            }
        };
        var response = await FirebaseMessaging.DefaultInstance.SendEachForMulticastAsync(
            message, cancellationToken);
        item.ProviderMessageId = response.Responses
            .FirstOrDefault(x => x.MessageId is not null)?
            .MessageId;
        if (response.SuccessCount == 0)
            throw new InvalidOperationException("FIREBASE_DELIVERY_FAILED");
    }

    private async Task SendWhatsAppAsync(
        KalamakDbContext db,
        NotificationQueueItem item,
        string title,
        string body,
        CancellationToken cancellationToken)
    {
        var accessToken = configuration["WhatsApp:AccessToken"];
        var phoneNumberId = configuration["WhatsApp:PhoneNumberId"];
        var baseUrl = configuration["WhatsApp:BaseUrl"] ?? "https://graph.facebook.com";
        if (string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(phoneNumberId))
            throw new InvalidOperationException("WHATSAPP_NOT_CONFIGURED");

        var user = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == item.UserId, cancellationToken);
        if (string.IsNullOrWhiteSpace(user?.PhoneNumber))
            throw new InvalidOperationException("WHATSAPP_PHONE_NUMBER_MISSING");

        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var payload = JsonSerializer.Serialize(new
        {
            messaging_product = "whatsapp",
            to = user.PhoneNumber,
            type = "template",
            template = new
            {
                name = "kalamak_notification",
                language = new { code = user.PreferredLanguage == "en" ? "en" : "ar" },
                components = Array.Empty<object>()
            }
        });
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(
            $"{baseUrl.TrimEnd('/')}/{phoneNumberId}/messages",
            content,
            cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"WHATSAPP_HTTP_{(int)response.StatusCode}");

        using var document = JsonDocument.Parse(responseBody);
        if (document.RootElement.TryGetProperty("messages", out var messages) &&
            messages.ValueKind == JsonValueKind.Array &&
            messages.GetArrayLength() > 0 &&
            messages[0].TryGetProperty("id", out var providerId))
            item.ProviderMessageId = providerId.GetString();
    }
}
