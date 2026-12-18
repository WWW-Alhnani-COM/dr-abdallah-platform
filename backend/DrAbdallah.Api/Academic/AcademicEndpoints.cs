using System.Security.Claims;
using DrAbdallah.Api.Authorization;
using DrAbdallah.Api.Achievements;
using DrAbdallah.Domain.Academic;
using DrAbdallah.Domain.Auditing;
using DrAbdallah.Domain.Students;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DrAbdallah.Api.Academic;

public static class AcademicEndpoints
{
    public static IEndpointRouteBuilder MapAcademicEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/v1/catalog").WithTags("Course catalog");
        catalog.MapGet("/grades", async (AppDbContext db) =>
            Results.Ok(await db.Grades.AsNoTracking().Where(x => x.IsActive)
                .OrderBy(x => x.SortOrder)
                .Select(x => new { x.Id, x.Code, x.NameAr, x.NameEn, x.SortOrder })
                .ToListAsync()));

        catalog.MapGet("/courses", async (Guid? gradeId, AppDbContext db) =>
        {
            var query = db.Courses.AsNoTracking().Where(x => x.Status == "published");
            if (gradeId.HasValue) query = query.Where(x => x.GradeId == gradeId.Value);
            var courses = await query.OrderBy(x => x.CreatedAt)
                .Select(x => new
                {
                    x.Id, x.Slug, x.TitleAr, x.TitleEn, x.DescriptionAr, x.DescriptionEn,
                    x.CoverStorageKey, x.GradeId,
                    LessonCount = db.CourseLessons.Count(l => l.CourseId == x.Id && l.IsPublished)
                }).ToListAsync();
            return Results.Ok(courses);
        });

        catalog.MapGet("/courses/{slug}", async (string slug, AppDbContext db) =>
        {
            var course = await db.Courses.AsNoTracking()
                .Where(x => x.Slug == slug && x.Status == "published")
                .Select(x => new
                {
                    x.Id, x.Slug, x.TitleAr, x.TitleEn, x.DescriptionAr, x.DescriptionEn,
                    x.CoverStorageKey, x.GradeId,
                    Lessons = db.CourseLessons.AsNoTracking()
                        .Where(l => l.CourseId == x.Id && l.IsPublished)
                        .OrderBy(l => l.SortOrder)
                        .Select(l => new { l.Id, l.TitleAr, l.TitleEn, l.DescriptionAr, l.DescriptionEn, l.SortOrder })
                        .ToList()
                }).SingleOrDefaultAsync();
            return course is null ? Results.NotFound() : Results.Ok(course);
        });

        var student = endpoints.MapGroup("/api/v1/student").WithTags("Student learning").RequireAuthorization(policy => policy.RequireRole("Student"));
        student.MapGet("/dashboard", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var studentId = GetUserId(principal);
            if (studentId is null) return Results.Unauthorized();
            var now = DateTimeOffset.UtcNow;
            var profile = await db.StudentProfiles.AsNoTracking()
                .Where(x => x.UserId == studentId.Value)
                .Select(x => new { x.FullName, x.GradeId })
                .SingleOrDefaultAsync();
            if (profile is null) return Results.NotFound(new { message = "ملف الطالب غير موجود." });

            var activeCourseIds = db.CourseEntitlements.Where(e =>
                e.StudentId == studentId.Value && e.Status == "active" &&
                e.StartsAt <= now && (e.EndsAt == null || e.EndsAt > now))
                .Select(e => e.CourseId);

            var courses = await db.Courses.AsNoTracking()
                .Where(c => c.Status == "published" && activeCourseIds.Contains(c.Id))
                .OrderBy(c => c.TitleAr)
                .Select(c => new
                {
                    c.Id, c.Slug, c.TitleAr, c.TitleEn, c.CoverStorageKey,
                    LessonCount = db.CourseLessons.Count(l => l.CourseId == c.Id && l.IsPublished),
                    CompletedLessons = db.StudentLessonProgress.Count(p => p.StudentId == studentId.Value &&
                        p.IsCompleted && db.CourseLessons.Any(l => l.Id == p.LessonId && l.CourseId == c.Id))
                }).ToListAsync();

            return Results.Ok(new
            {
                profile.FullName, profile.GradeId,
                EnrolledCourseCount = courses.Count,
                Courses = courses
            });
        });

        student.MapGet("/courses", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var studentId = GetUserId(principal);
            if (studentId is null) return Results.Unauthorized();
            var now = DateTimeOffset.UtcNow;
            var courses = await db.Courses.AsNoTracking()
                .Where(c => c.Status == "published" && db.CourseEntitlements.Any(e =>
                    e.StudentId == studentId.Value && e.CourseId == c.Id && e.Status == "active" &&
                    e.StartsAt <= now && (e.EndsAt == null || e.EndsAt > now)))
                .OrderBy(c => c.TitleAr)
                .Select(c => new
                {
                    c.Id, c.Slug, c.TitleAr, c.TitleEn, c.DescriptionAr, c.DescriptionEn,
                    c.CoverStorageKey, c.GradeId,
                    Lessons = db.CourseLessons.AsNoTracking().Where(l => l.CourseId == c.Id && l.IsPublished)
                        .OrderBy(l => l.SortOrder)
                        .Select(l => new
                        {
                            l.Id, l.TitleAr, l.TitleEn, l.DescriptionAr, l.DescriptionEn, l.SortOrder, l.ActiveVideoAssetId,
                            HasScreenPalVideo = l.ScreenPalVideoId != null,
                            IsCompleted = db.StudentLessonProgress.Any(p => p.StudentId == studentId.Value &&
                                p.LessonId == l.Id && p.IsCompleted),
                            Resources = db.LearningResources.AsNoTracking()
                                .Where(r => r.LessonId == l.Id && r.IsPublished && r.AssetId != null)
                                .OrderBy(r => r.SortOrder)
                                .Select(r => new { r.Id, r.TitleAr, r.TitleEn, r.DescriptionAr, r.DescriptionEn })
                                .ToList()
                        }).ToList()
                }).ToListAsync();
            return Results.Ok(courses);
        });

        student.MapPost("/lessons/{lessonId:guid}/progress", RecordPlaybackProgressAsync);

        student.MapPost("/lessons/{lessonId:guid}/complete", async (
            Guid lessonId, ClaimsPrincipal principal, AppDbContext db, AchievementService achievements, CancellationToken cancellationToken) =>
        {
            var studentId = GetUserId(principal);
            if (studentId is null) return Results.Unauthorized();
            var now = DateTimeOffset.UtcNow;
            var lesson = await db.CourseLessons.AsNoTracking()
                .Where(l => l.Id == lessonId && l.IsPublished && l.Course.Status == "published")
                .Select(l => new { l.Id, l.CourseId, l.ActiveVideoAssetId, l.ScreenPalVideoId })
                .SingleOrDefaultAsync(cancellationToken);
            if (lesson is null) return Results.NotFound();
            if (lesson.ActiveVideoAssetId is not null) return Results.Conflict(new { message = "يُحتسب إكمال هذا الدرس تلقائياً من مشاهدة فيديو HLS." });
            var entitled = await db.CourseEntitlements.AnyAsync(e =>
                e.StudentId == studentId.Value && e.CourseId == lesson.CourseId &&
                e.Status == "active" && e.StartsAt <= now && (e.EndsAt == null || e.EndsAt > now),
                cancellationToken);
            if (!entitled) return Results.Forbid();

            var progress = await db.StudentLessonProgress.SingleOrDefaultAsync(
                p => p.StudentId == studentId.Value && p.LessonId == lessonId, cancellationToken);
            if (progress is null)
            {
                progress = new StudentLessonProgress
                {
                    Id = Guid.NewGuid(), StudentId = studentId.Value, LessonId = lessonId
                };
                db.StudentLessonProgress.Add(progress);
            }
            progress.IsCompleted = true;
            progress.CompletedAt ??= now;
            progress.LastViewedAt = now;
            await db.SaveChangesAsync(cancellationToken);
            await achievements.RecalculateStudentAsync(studentId.Value, cancellationToken);
            return Results.Ok(new { lessonId, progress.IsCompleted, progress.CompletedAt });
        });

        var admin = endpoints.MapGroup("/api/v1/admin").WithTags("Doctor administration")
            .RequireAuthorization(policy => policy.RequireRole("Doctor"))
            .AddEndpointFilter<DoctorCourseOwnershipFilter>();

        admin.MapGet("/courses", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var doctorId = GetUserId(principal);
            if (doctorId is null) return Results.Unauthorized();
            return Results.Ok(await db.Courses.AsNoTracking().Where(c => c.OwnerDoctorId == doctorId.Value)
                .OrderByDescending(c => c.UpdatedAt)
                .Select(c => new
                {
                    c.Id, c.Slug, c.TitleAr, c.TitleEn, c.DescriptionAr, c.DescriptionEn,
                    c.GradeId, c.Status, c.CreatedAt, c.UpdatedAt, c.IsPurchasable, c.PriceAmount, c.CurrencyCode,
                    LessonCount = db.CourseLessons.Count(l => l.CourseId == c.Id),
                    PublishedLessonCount = db.CourseLessons.Count(l => l.CourseId == c.Id && l.IsPublished)
                }).ToListAsync());
        });

        admin.MapPost("/courses", async (CourseWriteRequest request, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var doctorId = GetUserId(principal);
            if (doctorId is null) return Results.Unauthorized();
            if (string.IsNullOrWhiteSpace(request.Slug) || string.IsNullOrWhiteSpace(request.TitleAr) ||
                string.IsNullOrWhiteSpace(request.TitleEn))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["course"] = ["العنوان والمعرّف المختصر مطلوبة."] });
            if (!await db.Grades.AnyAsync(g => g.Id == request.GradeId && g.IsActive))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["gradeId"] = ["الصف الدراسي غير متاح."] });
            var slug = request.Slug.Trim().ToLowerInvariant();
            if (await db.Courses.AnyAsync(c => c.Slug == slug)) return Results.Conflict(new { message = "معرّف الكورس مستخدم بالفعل." });
            var course = new Course
            {
                Id = Guid.NewGuid(), GradeId = request.GradeId, OwnerDoctorId = doctorId.Value, Slug = slug,
                TitleAr = request.TitleAr.Trim(), TitleEn = request.TitleEn.Trim(),
                DescriptionAr = request.DescriptionAr, DescriptionEn = request.DescriptionEn,
                Status = "draft"
            };
            db.Courses.Add(course);
            db.AuditEvents.Add(NewAudit(principal, "course.created", "course", course.Id));
            await db.SaveChangesAsync();
            return Results.Created($"/api/v1/catalog/courses/{course.Slug}", new { course.Id, course.Slug, course.Status });
        });

        admin.MapPut("/courses/{courseId:guid}", async (
            Guid courseId, CourseWriteRequest request, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var course = await db.Courses.SingleOrDefaultAsync(c => c.Id == courseId);
            if (course is null) return Results.NotFound();
            if (!await db.Grades.AnyAsync(g => g.Id == request.GradeId && g.IsActive))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["gradeId"] = ["الصف الدراسي غير متاح."] });
            var slug = request.Slug.Trim().ToLowerInvariant();
            if (await db.Courses.AnyAsync(c => c.Id != courseId && c.Slug == slug))
                return Results.Conflict(new { message = "معرّف الكورس مستخدم بالفعل." });
            course.GradeId = request.GradeId; course.Slug = slug;
            course.TitleAr = request.TitleAr.Trim(); course.TitleEn = request.TitleEn.Trim();
            course.DescriptionAr = request.DescriptionAr; course.DescriptionEn = request.DescriptionEn;
            course.UpdatedAt = DateTimeOffset.UtcNow;
            db.AuditEvents.Add(NewAudit(principal, "course.updated", "course", course.Id));
            await db.SaveChangesAsync();
            return Results.Ok(new { course.Id, course.Slug, course.Status });
        });

        admin.MapPost("/courses/{courseId:guid}/publish", async (
            Guid courseId, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var course = await db.Courses.SingleOrDefaultAsync(c => c.Id == courseId);
            if (course is null) return Results.NotFound();
            course.Status = "published"; course.UpdatedAt = DateTimeOffset.UtcNow;
            db.AuditEvents.Add(NewAudit(principal, "course.published", "course", course.Id));
            await db.SaveChangesAsync();
            return Results.Ok(new { course.Id, course.Status });
        });

        admin.MapPost("/courses/{courseId:guid}/archive", async (
            Guid courseId, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var course = await db.Courses.SingleOrDefaultAsync(c => c.Id == courseId);
            if (course is null) return Results.NotFound();
            course.Status = "archived"; course.UpdatedAt = DateTimeOffset.UtcNow;
            db.AuditEvents.Add(NewAudit(principal, "course.archived", "course", course.Id));
            await db.SaveChangesAsync();
            return Results.Ok(new { course.Id, course.Status });
        });

        admin.MapPost("/courses/{courseId:guid}/lessons", async (
            Guid courseId, LessonWriteRequest request, ClaimsPrincipal principal, AppDbContext db) =>
        {
            if (!await db.Courses.AnyAsync(c => c.Id == courseId))
                return Results.NotFound();
            if (string.IsNullOrWhiteSpace(request.TitleAr) || string.IsNullOrWhiteSpace(request.TitleEn))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["title"] = ["عنوان الدرس مطلوب باللغتين."] });
            var lesson = new CourseLesson
            {
                Id = Guid.NewGuid(), CourseId = courseId, TitleAr = request.TitleAr.Trim(),
                TitleEn = request.TitleEn.Trim(), DescriptionAr = request.DescriptionAr,
                DescriptionEn = request.DescriptionEn, SortOrder = Math.Max(0, request.SortOrder)
            };
            db.CourseLessons.Add(lesson);
            db.AuditEvents.Add(NewAudit(principal, "lesson.created", "lesson", lesson.Id));
            await db.SaveChangesAsync();
            return Results.Created($"/api/v1/admin/courses/{courseId}/lessons/{lesson.Id}", new { lesson.Id, lesson.TitleAr, lesson.SortOrder });
        });

        admin.MapPost("/lessons/{lessonId:guid}/publish", async (
            Guid lessonId, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var lesson = await db.CourseLessons.SingleOrDefaultAsync(l => l.Id == lessonId);
            if (lesson is null) return Results.NotFound();
            lesson.IsPublished = true; lesson.UpdatedAt = DateTimeOffset.UtcNow;
            db.AuditEvents.Add(NewAudit(principal, "lesson.published", "lesson", lesson.Id));
            await db.SaveChangesAsync();
            return Results.Ok(new { lesson.Id, lesson.IsPublished });
        });

        return endpoints;
    }


    private static async Task<IResult> RecordPlaybackProgressAsync(
        Guid lessonId, PlaybackProgressRequest request, ClaimsPrincipal principal,
        AppDbContext db, IConfiguration configuration, AchievementService achievements, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        if (request.PositionSeconds < 0 || request.DurationSeconds <= 0 || request.DurationSeconds > 86400)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["playback"] = ["بيانات تقدم المشاهدة غير صالحة."] });

        var lesson = await db.CourseLessons.AsNoTracking()
            .Where(l => l.Id == lessonId && l.IsPublished && l.Course.Status == "published" && l.ActiveVideoAssetId != null)
            .Select(l => new { l.Id, l.CourseId, VideoId = l.ActiveVideoAssetId!.Value })
            .SingleOrDefaultAsync(cancellationToken);
        if (lesson is null) return Results.NotFound();
        var now = DateTimeOffset.UtcNow;
        var hasAccess = await db.CourseEntitlements.AnyAsync(e => e.StudentId == studentId.Value &&
            e.CourseId == lesson.CourseId && e.Status == "active" && e.StartsAt <= now &&
            (e.EndsAt == null || e.EndsAt > now), cancellationToken);
        if (!hasAccess) return Results.Forbid();
        var playable = await db.MediaAssets.AnyAsync(a => a.Id == lesson.VideoId && a.Kind == "source" &&
            a.Status == "ready" && a.IsPublished, cancellationToken);
        if (!playable) return Results.NotFound();

        var progress = await db.StudentLessonProgress.SingleOrDefaultAsync(
            p => p.StudentId == studentId.Value && p.LessonId == lessonId, cancellationToken);
        if (progress is null)
        {
            progress = new StudentLessonProgress
            {
                Id = Guid.NewGuid(), StudentId = studentId.Value, LessonId = lessonId
            };
            db.StudentLessonProgress.Add(progress);
        }

        if (progress.LastProgressAt is DateTimeOffset previousAt)
        {
            var elapsed = Math.Clamp((int)(now - previousAt).TotalSeconds, 0, 30);
            var advanced = request.PositionSeconds - progress.LastPositionSeconds;
            if (elapsed > 0 && advanced > 0 && advanced <= elapsed + 3)
                progress.WatchedSeconds = Math.Min(request.DurationSeconds,
                    progress.WatchedSeconds + Math.Min(advanced, elapsed + 3));
        }

        progress.LastPositionSeconds = Math.Min(request.PositionSeconds, request.DurationSeconds);
        progress.LastProgressAt = now;
        progress.LastViewedAt = now;
        var threshold = Math.Clamp(configuration.GetValue("Learning:VideoCompletionThresholdPercent", 80), 50, 100);
        var percentage = Math.Min(100, (int)Math.Floor(progress.WatchedSeconds * 100d / request.DurationSeconds));
        if (!progress.IsCompleted && percentage >= threshold)
        {
            progress.IsCompleted = true;
            progress.CompletedAt = now;
        }
        await db.SaveChangesAsync(cancellationToken);
        if (progress.IsCompleted) await achievements.RecalculateStudentAsync(studentId.Value, cancellationToken);
        return Results.Ok(new
        {
            lessonId, progress.WatchedSeconds, request.DurationSeconds,
            ProgressPercent = percentage, progress.IsCompleted, progress.CompletedAt,
            CompletionThresholdPercent = threshold
        });
    }

    private static Guid? GetUserId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    private static AuditEvent NewAudit(ClaimsPrincipal principal, string action, string entityType, Guid entityId) =>
        new()
        {
            Id = Guid.NewGuid(),
            ActorUserId = GetUserId(principal),
            Action = action,
            EntityType = entityType,
            EntityId = entityId
        };
}

public sealed record CourseWriteRequest(
    Guid GradeId, string Slug, string TitleAr, string TitleEn, string? DescriptionAr, string? DescriptionEn);
public sealed record PlaybackProgressRequest(int PositionSeconds, int DurationSeconds);
public sealed record LessonWriteRequest(
    string TitleAr, string TitleEn, string? DescriptionAr, string? DescriptionEn, int SortOrder);
