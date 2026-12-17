using System.Security.Claims;
using System.Text.Json;
using DrAbdallah.Domain.Achievements;
using DrAbdallah.Domain.Auditing;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DrAbdallah.Api.Achievements;

public static class AchievementEndpoints
{
    private static Guid? UserId(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static IEndpointRouteBuilder MapAchievementEndpoints(this IEndpointRouteBuilder app)
    {
        var student = app.MapGroup("/api/v1/student/achievements").RequireAuthorization(p => p.RequireRole("Student"));
        student.MapGet("/", StudentOverviewAsync);
        student.MapGet("/consent", GetConsentAsync);
        student.MapPost("/consent", GrantConsentAsync);
        student.MapDelete("/consent", WithdrawConsentAsync);

        var admin = app.MapGroup("/api/v1/admin/achievements").RequireAuthorization(p => p.RequireRole("Doctor"));
        admin.MapGet("/report", AdminReportAsync);
        admin.MapGet("/leaderboards", AdminLeaderboardsAsync);

        app.MapGet("/api/v1/public/leaderboards", PublicLeaderboardsAsync);
        app.MapGet("/api/v1/public/achievers/{studentId:guid}", PublicAchieverAsync);
        return app;
    }

    private static async Task<IResult> StudentOverviewAsync(ClaimsPrincipal user, AppDbContext db, AchievementService service, IConfiguration config, CancellationToken ct)
    {
        var id = UserId(user); if (id is null) return Results.Unauthorized();
        await service.RecalculateStudentAsync(id.Value, ct);
        var definitions = await db.BadgeDefinitions.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Category).ThenBy(x => x.Threshold).ToListAsync(ct);
        var earned = await db.StudentBadgeAwards.AsNoTracking().Where(x => x.StudentId == id.Value)
            .ToDictionaryAsync(x => x.BadgeCode, ct);
        var consent = await db.PublicProfileConsents.AsNoTracking().Where(x => x.StudentId == id.Value)
            .OrderByDescending(x => x.GrantedAt).FirstOrDefaultAsync(ct);
        var completedLessons = await db.StudentLessonProgress.CountAsync(x => x.StudentId == id.Value && x.IsCompleted, ct);
        var now = DateTimeOffset.UtcNow;
        var activeCourseIds = db.CourseEntitlements.Where(x => x.StudentId == id.Value && x.Status == "active" &&
            x.StartsAt <= now && (x.EndsAt == null || x.EndsAt > now)).Select(x => x.CourseId);
        var completedCourses = await db.Courses.CountAsync(c => activeCourseIds.Contains(c.Id) &&
            db.CourseLessons.Any(l => l.CourseId == c.Id && l.IsPublished) &&
            !db.CourseLessons.Any(l => l.CourseId == c.Id && l.IsPublished &&
                !db.StudentLessonProgress.Any(p => p.StudentId == id.Value && p.LessonId == l.Id && p.IsCompleted)), ct);
        var reviewedHomework = await db.HomeworkSubmissions.CountAsync(x => x.StudentId == id.Value && x.Status == "graded", ct);
        return Results.Ok(new
        {
            earnedCount = earned.Count,
            totalBadges = definitions.Count,
            stats = new { completedLessons, completedCourses, reviewedHomework },
            badges = definitions.Select(x => new
            {
                x.Code, x.NameAr, x.NameEn, x.DescriptionAr, x.DescriptionEn, x.Category, x.Threshold,
                earned = earned.TryGetValue(x.Code, out var award),
                awardedAt = earned.TryGetValue(x.Code, out var item) ? item.AwardedAt : (DateTimeOffset?)null
            }),
            publicProfile = new
            {
                publishingEnabled = false,
                consentVersionConfigured = !string.IsNullOrWhiteSpace(config["Achievements:ConsentPolicyVersion"]),
                hasActiveConsent = consent is not null && consent.WithdrawnAt is null,
                status = consent is null ? "not_consented" : consent.WithdrawnAt is null ? "active" : "withdrawn"
            }
        });
    }

    private static async Task<IResult> GetConsentAsync(ClaimsPrincipal user, AppDbContext db, IConfiguration config, CancellationToken ct)
    {
        var id = UserId(user); if (id is null) return Results.Unauthorized();
        var records = await db.PublicProfileConsents.AsNoTracking().Where(x => x.StudentId == id.Value)
            .OrderByDescending(x => x.GrantedAt).Select(x => new { x.Id, x.PolicyVersion, x.DisplayNameAllowed, x.AvatarAllowed, x.GuardianApprovalVerified, x.GrantedAt, x.WithdrawnAt, x.WithdrawalReason }).ToListAsync(ct);
        return Results.Ok(new { currentPolicyVersion = config["Achievements:ConsentPolicyVersion"], records });
    }

    private static async Task<IResult> GrantConsentAsync(ConsentRequest request, ClaimsPrincipal user, AppDbContext db, IConfiguration config, CancellationToken ct)
    {
        var id = UserId(user); if (id is null) return Results.Unauthorized();
        var version = config["Achievements:ConsentPolicyVersion"];
        if (string.IsNullOrWhiteSpace(version)) return Results.Conflict(new { message = "نموذج الموافقة العامة لم يعتمد بعد؛ النشر العام معطل." });
        if (request.PolicyVersion != version || !request.DisplayNameAllowed)
            return Results.BadRequest(new { message = "إصدار الموافقة أو الحقول المختارة غير صالح." });
        var now = DateTimeOffset.UtcNow;
        var previous = await db.PublicProfileConsents.Where(x => x.StudentId == id.Value && x.WithdrawnAt == null).ToListAsync(ct);
        foreach (var record in previous) { record.WithdrawnAt = now; record.WithdrawalReason = "superseded_by_new_consent"; }
        var consentId = Guid.NewGuid();
        db.PublicProfileConsents.Add(new PublicProfileConsent
        {
            Id = consentId, StudentId = id.Value, PolicyVersion = version,
            DisplayNameAllowed = request.DisplayNameAllowed, AvatarAllowed = false,
            GuardianApprovalVerified = false, GrantedAt = now
        });
        db.AuditEvents.Add(new AuditEvent { Id = Guid.NewGuid(), ActorUserId = id, Action = "achievement.public_consent.granted",
            EntityType = "public_profile_consent", EntityId = consentId, DetailsJson = JsonSerializer.Serialize(new { version, displayNameAllowed = true, avatarAllowed = false }) });
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { granted = true, publicPublishingEnabled = false, message = "تم حفظ سجل الموافقة، لكن النشر العام ما زال معطلاً حتى اعتماد إجراءات حماية القاصرين." });
    }

    private static async Task<IResult> WithdrawConsentAsync(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var id = UserId(user); if (id is null) return Results.Unauthorized();
        var active = await db.PublicProfileConsents.Where(x => x.StudentId == id.Value && x.WithdrawnAt == null)
            .OrderByDescending(x => x.GrantedAt).ToListAsync(ct);
        var now = DateTimeOffset.UtcNow;
        foreach (var record in active) { record.WithdrawnAt = now; record.WithdrawalReason = "student_withdrawal"; }
        db.AuditEvents.Add(new AuditEvent { Id = Guid.NewGuid(), ActorUserId = id, Action = "achievement.public_consent.withdrawn",
            EntityType = "public_profile_consent", EntityId = active.FirstOrDefault()?.Id ?? Guid.Empty, DetailsJson = "{}" });
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { withdrawn = true, affectedRecords = active.Count, publicVisibilityRemoved = true });
    }

    private static async Task<IResult> AdminReportAsync(AppDbContext db, CancellationToken ct)
    {
        var badges = await db.BadgeDefinitions.AsNoTracking().Select(x => new
        {
            x.Code, x.NameAr, x.NameEn, x.Category, x.Threshold,
            awardedCount = db.StudentBadgeAwards.Count(a => a.BadgeCode == x.Code)
        }).OrderByDescending(x => x.awardedCount).ToListAsync(ct);
        var students = await db.StudentBadgeAwards.Select(x => x.StudentId).Distinct().CountAsync(ct);
        return Results.Ok(new { studentCount = students, badgeCatalog = badges });
    }

    private static async Task<IResult> AdminLeaderboardsAsync(string category, string? period, AchievementService service,
        AppDbContext db, CancellationToken ct)
    {
        var end = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = period == "month" ? new DateOnly(end.Year, end.Month, 1) : end.AddDays(-6);
        try { await service.RefreshLeaderboardAsync(category, start, end, ct); }
        catch (ArgumentException) { return Results.BadRequest(new { message = "تصنيف أو فترة غير صالحة." }); }
        var rows = await db.LeaderboardSnapshots.AsNoTracking().Where(x => x.Category == category && x.PeriodStart == start && x.PeriodEnd == end)
            .OrderBy(x => x.Rank).Take(100)
            .Join(db.StudentProfiles.AsNoTracking(), x => x.StudentId, p => p.UserId, (x, p) => new
            { x.Rank, x.MetricValue, x.Category, x.PeriodStart, x.PeriodEnd, StudentName = p.FullName })
            .ToListAsync(ct);
        return Results.Ok(new { category, periodStart = start, periodEnd = end, rows });
    }

    private static async Task<IResult> PublicLeaderboardsAsync(string category, string? period, AchievementService service,
        AppDbContext db, IConfiguration config, CancellationToken ct)
    {
        if (!config.GetValue<bool>("Achievements:PublicPublishingEnabled")) return Results.NotFound();
        var end = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = period == "month" ? new DateOnly(end.Year, end.Month, 1) : end.AddDays(-6);
        try { await service.RefreshLeaderboardAsync(category, start, end, ct); }
        catch (ArgumentException) { return Results.BadRequest(); }
        var rows = await db.LeaderboardSnapshots.AsNoTracking().Where(x => x.Category == category && x.PeriodStart == start && x.PeriodEnd == end)
            .Join(db.PublicProfileConsents.Where(c => c.WithdrawnAt == null && c.DisplayNameAllowed && c.GuardianApprovalVerified),
                x => x.StudentId, c => c.StudentId, (x, c) => new { x, c })
            .Join(db.StudentProfiles.AsNoTracking(), x => x.x.StudentId, p => p.UserId, (x, p) => new
            { x.x.Rank, x.x.MetricValue, StudentName = p.FullName })
            .OrderBy(x => x.Rank).Take(100).ToListAsync(ct);
        return Results.Ok(new { category, periodStart = start, periodEnd = end, rows });
    }

    private static async Task<IResult> PublicAchieverAsync(Guid studentId, AppDbContext db, IConfiguration config, CancellationToken ct)
    {
        if (!config.GetValue<bool>("Achievements:PublicPublishingEnabled")) return Results.NotFound();
        var consent = await db.PublicProfileConsents.Where(x => x.StudentId == studentId && x.WithdrawnAt == null &&
            x.DisplayNameAllowed && x.GuardianApprovalVerified).OrderByDescending(x => x.GrantedAt).FirstOrDefaultAsync(ct);
        if (consent is null) return Results.NotFound();
        var name = await db.StudentProfiles.Where(x => x.UserId == studentId).Select(x => x.FullName).SingleOrDefaultAsync(ct);
        if (name is null) return Results.NotFound();
        var badges = await db.StudentBadgeAwards.Where(x => x.StudentId == studentId)
            .Join(db.BadgeDefinitions, a => a.BadgeCode, b => b.Code, (a, b) => new { b.Code, b.NameAr, b.NameEn, a.AwardedAt })
            .ToListAsync(ct);
        return Results.Ok(new { displayName = name, badges });
    }

    public sealed record ConsentRequest(string PolicyVersion, bool DisplayNameAllowed);
}
