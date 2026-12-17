using System.Security.Claims;
using System.Net;
using System.Text.Json;
using DrAbdallah.Domain.Notifications;
using DrAbdallah.Infrastructure.Notifications;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace DrAbdallah.Api.Notifications;

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        var student = app.MapGroup("/api/v1/student/notifications").RequireAuthorization(p => p.RequireRole("Student"));
        student.MapGet("/", GetMineAsync);
        student.MapPost("/{id:guid}/read", MarkReadAsync);
        student.MapPost("/read-all", MarkAllReadAsync);
        student.MapPost("/push-subscriptions", SubscribeAsync);
        student.MapDelete("/push-subscriptions", UnsubscribeAsync);

        var doctor = app.MapGroup("/api/v1/admin/notifications").RequireAuthorization(p => p.RequireRole("Doctor"));
        doctor.MapPost("/broadcast", BroadcastAsync);
        doctor.MapGet("/broadcast-targets", GetTargetsAsync);
        return app;
    }

    private static async Task<IResult> GetMineAsync(ClaimsPrincipal user, AppDbContext db, CancellationToken ct,
        int page = 1, int pageSize = 20, string? status = null)
    {
        var id = UserId(user);
        page = Math.Clamp(page, 1, 1_000_000); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Notifications.AsNoTracking().Where(x => x.UserId == id);
        if (status == "unread") query = query.Where(x => x.ReadAt == null);
        else if (status == "read") query = query.Where(x => x.ReadAt != null);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.Type, x.TitleAr, x.TitleEn, x.BodyAr, x.BodyEn, x.TargetUrl, x.CreatedAt, x.ReadAt })
            .ToListAsync(ct);
        var unread = await db.Notifications.CountAsync(x => x.UserId == id && x.ReadAt == null, ct);
        return Results.Ok(new { items, totalCount = total, page, pageSize, totalPages = (int)Math.Ceiling(total / (double)pageSize), unreadCount = unread });
    }

    private static async Task<IResult> MarkReadAsync(Guid id, ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var row = await db.Notifications.SingleOrDefaultAsync(x => x.Id == id && x.UserId == UserId(user), ct);
        if (row is null) return Results.NotFound();
        row.ReadAt ??= DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { row.Id, row.ReadAt });
    }

    private static async Task<IResult> MarkAllReadAsync(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow; var id = UserId(user);
        await db.Notifications.Where(x => x.UserId == id && x.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ReadAt, now), ct);
        return Results.NoContent();
    }

    private static async Task<IResult> SubscribeAsync(PushSubscriptionRequest request, ClaimsPrincipal user, AppDbContext db, IConfiguration config, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(config["WebPush:PublicKey"]) || string.IsNullOrWhiteSpace(config["WebPush:PrivateKey"]))
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        if (request.Endpoint is null || !Uri.TryCreate(request.Endpoint, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || uri.Host.Length > 253 || !IsAllowedPushHost(uri.Host) || request.Endpoint.Length > 2048 ||
            string.IsNullOrWhiteSpace(request.Keys?.P256dh) || request.Keys.P256dh.Length > 256 ||
            string.IsNullOrWhiteSpace(request.Keys.Auth) || request.Keys.Auth.Length > 128)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["subscription"] = ["بيانات اشتراك الإشعارات غير صالحة."] });
        var userId = UserId(user);
        var existing = await db.PushSubscriptions.SingleOrDefaultAsync(x => x.Endpoint == request.Endpoint, ct);
        if (existing is not null)
        {
            existing.UserId = userId; existing.P256dh = request.Keys.P256dh; existing.Auth = request.Keys.Auth;
            existing.UserAgent = request.UserAgent; existing.RevokedAt = null; existing.LastUsedAt = DateTimeOffset.UtcNow;
        }
        else db.PushSubscriptions.Add(new PushSubscription { Id = Guid.NewGuid(), UserId = userId, Endpoint = request.Endpoint, P256dh = request.Keys.P256dh, Auth = request.Keys.Auth, UserAgent = request.UserAgent });
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { enabled = true });
    }

    private static async Task<IResult> UnsubscribeAsync([FromBody] PushUnsubscribeRequest request, ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Endpoint)) return Results.BadRequest();
        await db.PushSubscriptions.Where(x => x.UserId == UserId(user) && x.Endpoint == request.Endpoint && x.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, DateTimeOffset.UtcNow), ct);
        return Results.NoContent();
    }

    private static async Task<IResult> GetTargetsAsync(AppDbContext db, CancellationToken ct)
    {
        var grades = await db.Grades.AsNoTracking().Where(x => x.IsActive)
            .Select(x => new { x.Id, x.NameAr, StudentCount = db.StudentProfiles.Count(p => p.GradeId == x.Id) }).ToListAsync(ct);
        return Results.Ok(new { totalStudents = await db.StudentProfiles.CountAsync(ct), grades });
    }

    private static async Task<IResult> BroadcastAsync(BroadcastRequest request, ClaimsPrincipal actor, AppDbContext db, NotificationService notifications, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.TitleAr) || string.IsNullOrWhiteSpace(request.TitleEn) ||
            string.IsNullOrWhiteSpace(request.BodyAr) || string.IsNullOrWhiteSpace(request.BodyEn) ||
            request.TitleAr.Length > 180 || request.TitleEn.Length > 180 ||
            request.BodyAr.Length > 2000 || request.BodyEn.Length > 2000)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["message"] = ["أدخل العنوان والنص باللغتين ضمن الحدود المسموحة."] });
        if (request.GradeId is Guid requestedGrade && !await db.Grades.AnyAsync(x => x.Id == requestedGrade && x.IsActive, ct)) return Results.BadRequest(new { message = "الصف الدراسي المحدد غير موجود أو غير نشط." });
        var query = db.StudentProfiles.AsNoTracking().Select(x => x.UserId);
        if (request.GradeId is Guid gradeId) query = query.Where(id => db.StudentProfiles.Any(p => p.UserId == id && p.GradeId == gradeId));
        var recipients = await query.Distinct().ToListAsync(ct);
        var actorId = UserId(actor); var batch = Guid.NewGuid();
        var target = NotificationService.SafeLocalUrl(request.TargetUrl);
        foreach (var recipient in recipients)
        {
            db.Notifications.Add(new Notification {
                Id = Guid.NewGuid(), UserId = recipient, ActorUserId = actorId,
                EventKey = $"broadcast:{batch:N}:{recipient:N}", Type = "announcement",
                TitleAr = request.TitleAr.Trim(), TitleEn = request.TitleEn.Trim(),
                BodyAr = request.BodyAr.Trim(), BodyEn = request.BodyEn.Trim(), TargetUrl = target
            });
        }
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { batchId = batch, recipientCount = recipients.Count });
    }

    private static bool IsAllowedPushHost(string host)
    {
        if (IPAddress.TryParse(host, out _)) return false;
        host = host.TrimEnd('.').ToLowerInvariant();
        return host == "fcm.googleapis.com" || host == "web.push.apple.com" ||
            host.EndsWith(".push.services.mozilla.com", StringComparison.Ordinal) ||
            host.EndsWith(".notify.windows.com", StringComparison.Ordinal);
    }

    private static Guid UserId(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public sealed record PushSubscriptionRequest(string? Endpoint, PushKeys? Keys, string? UserAgent);
    public sealed record PushKeys(string P256dh, string Auth);
    public sealed record PushUnsubscribeRequest(string Endpoint);
    public sealed record BroadcastRequest(string TitleAr, string TitleEn, string BodyAr, string BodyEn, Guid? GradeId, string? TargetUrl);
}
