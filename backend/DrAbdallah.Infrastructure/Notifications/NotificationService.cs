using DrAbdallah.Domain.Notifications;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DrAbdallah.Infrastructure.Notifications;

public sealed class NotificationService(AppDbContext db)
{
    public async Task<bool> CreateAsync(Guid userId, string eventKey, string type,
        string titleAr, string titleEn, string bodyAr, string bodyEn,
        string? targetUrl = null, Guid? actorUserId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(eventKey) || eventKey.Length > 180) throw new ArgumentException("Invalid notification event key.");
        var exists = await db.Notifications.AnyAsync(x => x.UserId == userId && x.EventKey == eventKey, ct);
        if (exists) return false;
        db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(), UserId = userId, EventKey = eventKey, Type = type,
            TitleAr = titleAr, TitleEn = titleEn, BodyAr = bodyAr, BodyEn = bodyEn,
            TargetUrl = SafeLocalUrl(targetUrl), ActorUserId = actorUserId
        });
        try { await db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public static string? SafeLocalUrl(string? url) =>
        !string.IsNullOrWhiteSpace(url) && url.StartsWith('/') && !url.StartsWith("//") && url.Length <= 500 ? url : null;
}
