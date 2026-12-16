using System.Net;
using System.Text.Json;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WebPush;

namespace DrAbdallah.Infrastructure.Notifications;

public sealed class NotificationPushWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<NotificationPushWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await DispatchBatchAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Notification push dispatch failed."); }
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    private async Task DispatchBatchAsync(CancellationToken ct)
    {
        var publicKey = config["WebPush:PublicKey"]; var privateKey = config["WebPush:PrivateKey"];
        var subject = config["WebPush:Subject"];
        if (string.IsNullOrWhiteSpace(publicKey) || string.IsNullOrWhiteSpace(privateKey) || string.IsNullOrWhiteSpace(subject)) return;
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTimeOffset.UtcNow;
        await db.Notifications.Where(x => x.PushStatus == "processing" && x.PushNextAttemptAt < now)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.PushStatus, "pending"), ct);
        var rows = await db.Notifications.Where(x => x.PushStatus == "pending" && (x.PushNextAttemptAt == null || x.PushNextAttemptAt <= now))
            .OrderBy(x => x.CreatedAt).Take(50).ToListAsync(ct);
        if (rows.Count == 0) return;
        var sender = new WebPushClient();
        var vapid = new VapidDetails(subject, publicKey, privateKey);
        foreach (var notification in rows)
        {
            var claimed = await db.Notifications.Where(x => x.Id == notification.Id && x.PushStatus == "pending")
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.PushStatus, "processing")
                    .SetProperty(x => x.PushNextAttemptAt, now.AddMinutes(5)), ct);
            if (claimed == 0) continue;
            db.Entry(notification).Property(x => x.PushStatus).OriginalValue = "processing";
            var subscriptions = await db.PushSubscriptions.Where(x => x.UserId == notification.UserId && x.RevokedAt == null).ToListAsync(ct);
            if (subscriptions.Count == 0)
            {
                notification.PushStatus = "skipped";
                notification.PushNextAttemptAt = null;
                continue;
            }
            var payload = JsonSerializer.Serialize(new { title = notification.TitleAr, body = notification.BodyAr, url = notification.TargetUrl ?? "/student/notifications", tag = notification.Id.ToString("N") });
            var failed = false;
            foreach (var subscription in subscriptions)
            {
                try
                {
                    await sender.SendNotificationAsync(new PushSubscription(subscription.Endpoint, subscription.P256dh, subscription.Auth), payload, vapid);
                    subscription.LastUsedAt = now;
                }
                catch (WebPushException ex) when (ex.StatusCode == HttpStatusCode.Gone || ex.StatusCode == HttpStatusCode.NotFound)
                { subscription.RevokedAt = now; }
                catch (Exception ex) { failed = true; logger.LogWarning(ex, "Push delivery failed for subscription {SubscriptionId}.", subscription.Id); }
            }
            notification.PushAttemptCount++;
            if (!failed || notification.PushAttemptCount >= 5)
            {
                notification.PushStatus = failed ? "failed" : "sent";
                notification.PushNextAttemptAt = null;
                notification.PushSentAt = failed ? null : now;
            }
            else
            {
                notification.PushStatus = "pending";
                notification.PushNextAttemptAt = now.AddMinutes(Math.Pow(2, notification.PushAttemptCount));
                notification.PushLastError = "One or more push endpoints failed.";
            }
        }
        await db.SaveChangesAsync(ct);
    }
}
