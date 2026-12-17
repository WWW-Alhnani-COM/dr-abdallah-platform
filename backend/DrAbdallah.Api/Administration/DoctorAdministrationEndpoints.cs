using System.Security.Claims;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DrAbdallah.Api.Administration;

public static class DoctorAdministrationEndpoints
{
    public static IEndpointRouteBuilder MapDoctorAdministrationEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/v1/admin/management")
            .WithTags("Doctor dashboard, students and reports")
            .RequireAuthorization(p => p.RequireRole("Doctor"));

        admin.MapGet("/overview", OverviewAsync);
        admin.MapGet("/students", StudentsAsync);
        admin.MapGet("/students/{studentId:guid}", StudentDetailAsync);
        admin.MapGet("/reports/learning", LearningReportAsync);
        admin.MapGet("/audit", AuditAsync);
        return app;
    }

    private static async Task<IResult> OverviewAsync(AppDbContext db, CancellationToken ct, int days = 30)
    {
        days = Math.Clamp(days, 7, 90);
        var now = DateTimeOffset.UtcNow;
        var from = now.AddDays(-days);
        var students = db.StudentProfiles.AsNoTracking();
        var progress = db.StudentLessonProgress.AsNoTracking();
        var attempts = db.QuizAttempts.AsNoTracking();
        var submissions = db.HomeworkSubmissions.AsNoTracking();
        var activeEntitlements = db.CourseEntitlements.AsNoTracking()
            .Where(x => x.Status == "active" && x.StartsAt <= now && (x.EndsAt == null || x.EndsAt > now));
        var result = new
        {
            periodDays = days,
            totalStudents = await students.CountAsync(ct),
            newStudents = await students.CountAsync(x => x.CreatedAt >= from, ct),
            activeStudents = await progress.Where(x => x.LastViewedAt >= from).Select(x => x.StudentId).Distinct().CountAsync(ct),
            activeEnrollments = await activeEntitlements.Select(x => new { x.StudentId, x.CourseId }).Distinct().CountAsync(ct),
            publishedCourses = await db.Courses.CountAsync(x => x.Status == "published", ct),
            publishedLessons = await db.CourseLessons.CountAsync(x => x.IsPublished, ct),
            completedLessonRecords = await progress.CountAsync(x => x.IsCompleted, ct),
            quizAttempts = await attempts.CountAsync(x => x.Status != "in_progress", ct),
            averageQuizScore = await attempts.Where(x => x.GradedAt != null && x.MaxScore > 0)
                .Select(x => (decimal?)(x.Score / x.MaxScore * 100m)).AverageAsync(ct),
            pendingQuizGrading = await attempts.CountAsync(x => x.Status == "submitted" && x.GradedAt == null, ct),
            pendingHomeworkGrading = await submissions.CountAsync(x => x.Status == "submitted", ct),
            pendingPayments = await db.PurchaseOrders.CountAsync(x => x.Status == "pending_review" || x.Status == "pending_payment", ct),
            activeSubscriptions = await db.StudentSubscriptions.CountAsync(x => x.Status == "active" && x.EndsAt > now, ct),
            openSupportTickets = await db.SupportTickets.CountAsync(x => x.Status != "closed", ct),
            awardedBadges = await db.StudentBadgeAwards.CountAsync(ct)
        };
        return Results.Ok(result);
    }

    private static async Task<IResult> StudentsAsync(
        AppDbContext db, CancellationToken ct, int page = 1, int pageSize = 20,
        string? search = null, Guid? gradeId = null, string? activity = null)
    {
        page = Math.Clamp(page, 1, 100000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var now = DateTimeOffset.UtcNow;
        var q = db.StudentProfiles.AsNoTracking().Join(db.Users.AsNoTracking(),
            p => p.UserId, u => u.Id, (p, u) => new { Profile = p, User = u });
        if (gradeId.HasValue) q = q.Where(x => x.Profile.GradeId == gradeId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => x.Profile.FullName.Contains(term) ||
                (x.User.Email != null && x.User.Email.Contains(term)) ||
                (x.User.UserName != null && x.User.UserName.Contains(term)));
        }
        if (activity == "active")
            q = q.Where(x => db.StudentLessonProgress.Any(p => p.StudentId == x.Profile.UserId && p.LastViewedAt >= now.AddDays(-30)));
        else if (activity == "inactive")
            q = q.Where(x => !db.StudentLessonProgress.Any(p => p.StudentId == x.Profile.UserId && p.LastViewedAt >= now.AddDays(-30)));

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Profile.FullName).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                id = x.Profile.UserId, x.Profile.FullName, email = x.User.Email,
                x.Profile.GradeId, x.Profile.CreatedAt,
                lastActivityAt = db.StudentLessonProgress.Where(p => p.StudentId == x.Profile.UserId)
                    .Max(p => (DateTimeOffset?)p.LastViewedAt),
                enrolledCourses = db.CourseEntitlements.Count(e => e.StudentId == x.Profile.UserId &&
                    e.Status == "active" && e.StartsAt <= now && (e.EndsAt == null || e.EndsAt > now)),
                completedLessons = db.StudentLessonProgress.Count(p => p.StudentId == x.Profile.UserId && p.IsCompleted)
            }).ToListAsync(ct);
        return Results.Ok(new { items, totalCount = total, page, pageSize, totalPages = (int)Math.Ceiling(total / (double)pageSize) });
    }

    private static async Task<IResult> StudentDetailAsync(Guid studentId, AppDbContext db, CancellationToken ct)
    {
        var profile = await db.StudentProfiles.AsNoTracking().Where(x => x.UserId == studentId)
            .Join(db.Users.AsNoTracking(), p => p.UserId, u => u.Id, (p, u) => new
            {
                id = p.UserId, p.FullName, email = u.Email, p.GradeId, p.CreatedAt
            }).SingleOrDefaultAsync(ct);
        if (profile is null) return Results.NotFound();
        var now = DateTimeOffset.UtcNow;
        var courses = await db.CourseEntitlements.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.Status == "active" && e.StartsAt <= now && (e.EndsAt == null || e.EndsAt > now))
            .Join(db.Courses.AsNoTracking(), e => e.CourseId, c => c.Id, (e, c) => new
            {
                c.Id, c.TitleAr, c.TitleEn,
                completedLessons = db.StudentLessonProgress.Count(p => p.StudentId == studentId && p.IsCompleted &&
                    db.CourseLessons.Any(l => l.Id == p.LessonId && l.CourseId == c.Id)),
                totalLessons = db.CourseLessons.Count(l => l.CourseId == c.Id && l.IsPublished)
            }).ToListAsync(ct);
        var recentProgress = await db.StudentLessonProgress.AsNoTracking().Where(x => x.StudentId == studentId)
            .OrderByDescending(x => x.LastViewedAt).Take(10)
            .Join(db.CourseLessons.AsNoTracking(), p => p.LessonId, l => l.Id, (p, l) => new
            {
                lessonTitle = l.TitleAr, p.IsCompleted, p.LastViewedAt, p.CompletedAt
            }).ToListAsync(ct);
        var quiz = await db.QuizAttempts.AsNoTracking().Where(x => x.StudentId == studentId)
            .GroupBy(_ => 1).Select(g => new { attempts = g.Count(), graded = g.Count(x => x.GradedAt != null),
                averageScorePercent = g.Where(x => x.GradedAt != null && x.MaxScore > 0)
                    .Average(x => (double?)(x.Score / x.MaxScore * 100m)) }).SingleOrDefaultAsync(ct);
        var homework = await db.HomeworkSubmissions.AsNoTracking().Where(x => x.StudentId == studentId)
            .GroupBy(_ => 1).Select(g => new { submissions = g.Count(), reviewed = g.Count(x => x.ReviewedAt != null) })
            .SingleOrDefaultAsync(ct);
        return Results.Ok(new { profile, courses, recentProgress, quiz, homework,
            badgeCount = await db.StudentBadgeAwards.CountAsync(x => x.StudentId == studentId, ct) });
    }

    private static async Task<IResult> LearningReportAsync(
        AppDbContext db, CancellationToken ct, DateTimeOffset? from = null, DateTimeOffset? to = null,
        Guid? courseId = null, Guid? gradeId = null)
    {
        var end = to ?? DateTimeOffset.UtcNow;
        var start = from ?? end.AddDays(-30);
        if (start > end || (end - start).TotalDays > 366) return Results.BadRequest(new { message = "الفترة غير صالحة أو تتجاوز سنة واحدة." });
        var q = db.StudentLessonProgress.AsNoTracking().Where(x => x.LastProgressAt >= start && x.LastProgressAt <= end);
        if (courseId.HasValue) q = q.Where(x => db.CourseLessons.Any(l => l.Id == x.LessonId && l.CourseId == courseId.Value));
        if (gradeId.HasValue) q = q.Where(x => db.StudentProfiles.Any(p => p.UserId == x.StudentId && p.GradeId == gradeId.Value));
        var rows = await q.GroupBy(x => x.StudentId).Select(g => new
        {
            studentId = g.Key, activeLessons = g.Count(), completedLessons = g.Count(x => x.IsCompleted),
            watchedSeconds = g.Sum(x => x.WatchedSeconds), lastActivityAt = g.Max(x => x.LastViewedAt)
        }).OrderByDescending(x => x.completedLessons).Take(500).ToListAsync(ct);
        return Results.Ok(new { from = start, to = end, studentCount = rows.Count,
            completedLessons = rows.Sum(x => x.completedLessons), watchedSeconds = rows.Sum(x => x.watchedSeconds), students = rows });
    }

    private static async Task<IResult> AuditAsync(
        AppDbContext db, CancellationToken ct, int page = 1, int pageSize = 30,
        string? action = null, string? entityType = null, Guid? actorUserId = null,
        DateTimeOffset? from = null, DateTimeOffset? to = null)
    {
        page = Math.Clamp(page, 1, 100000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var q = db.AuditEvents.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(action)) q = q.Where(x => x.Action.Contains(action.Trim()));
        if (!string.IsNullOrWhiteSpace(entityType)) q = q.Where(x => x.EntityType == entityType);
        if (actorUserId.HasValue) q = q.Where(x => x.ActorUserId == actorUserId);
        if (from.HasValue) q = q.Where(x => x.CreatedAt >= from.Value);
        if (to.HasValue) q = q.Where(x => x.CreatedAt <= to.Value);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.ActorUserId, x.Action, x.EntityType, x.EntityId, x.CreatedAt, x.DetailsJson })
            .ToListAsync(ct);
        return Results.Ok(new { items, totalCount = total, page, pageSize, totalPages = (int)Math.Ceiling(total / (double)pageSize) });
    }
}
