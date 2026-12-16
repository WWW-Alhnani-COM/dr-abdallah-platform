using System.Text.Json;
using DrAbdallah.Domain.Achievements;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DrAbdallah.Api.Achievements;

public sealed class AchievementService(AppDbContext db)
{
    private static readonly (string Code, string Ar, string En, string DescAr, string DescEn, string Category, string Rule, int Threshold)[] Rules =
    [
        ("first_lesson", "أول خطوة", "First Step", "أكملت درسك الأول.", "Completed your first lesson.", "lesson_engagement", "completed_lessons", 1),
        ("lesson_10", "مثابر", "Committed Learner", "أكملت 10 دروس.", "Completed 10 lessons.", "lesson_engagement", "completed_lessons", 10),
        ("lesson_25", "رحلة التعلم", "Learning Journey", "أكملت 25 درساً.", "Completed 25 lessons.", "lesson_engagement", "completed_lessons", 25),
        ("course_complete", "إتمام المسار", "Course Finisher", "أكملت جميع دروس كورس متاح لك.", "Completed all lessons in an enrolled course.", "course_completion", "completed_courses", 1),
        ("quiz_expert", "متفوق في الاختبارات", "Quiz Excellence", "حققت 90% أو أكثر في اختبار مصحح.", "Scored at least 90% on a graded quiz.", "quiz_excellence", "excellent_quizzes", 1),
        ("homework_5", "منجز الواجبات", "Homework Finisher", "أكملت خمسة واجبات تمت مراجعتها.", "Completed five reviewed homework assignments.", "homework_completion", "reviewed_homework", 5),
        ("consistent_3", "ثلاثة أيام من الالتزام", "Three-Day Streak", "نشاط تعليمي في ثلاثة أيام متتالية.", "Learning activity on three consecutive days.", "consistency", "streak_days", 3),
        ("consistent_7", "أسبوع من الالتزام", "Seven-Day Streak", "نشاط تعليمي في سبعة أيام متتالية.", "Learning activity on seven consecutive days.", "consistency", "streak_days", 7)
    ];

    public async Task EnsureDefinitionsAsync(CancellationToken ct)
    {
        foreach (var rule in Rules)
        {
            if (await db.BadgeDefinitions.AnyAsync(x => x.Code == rule.Code, ct)) continue;
            db.BadgeDefinitions.Add(new BadgeDefinition
            {
                Id = Guid.NewGuid(), Code = rule.Code, NameAr = rule.Ar, NameEn = rule.En,
                DescriptionAr = rule.DescAr, DescriptionEn = rule.DescEn, Category = rule.Category,
                RuleType = rule.Rule, Threshold = rule.Threshold, IsActive = true
            });
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task RecalculateStudentAsync(Guid studentId, CancellationToken ct)
    {
        await EnsureDefinitionsAsync(ct);
        var now = DateTimeOffset.UtcNow;
        var completedLessons = await db.StudentLessonProgress.CountAsync(x => x.StudentId == studentId && x.IsCompleted, ct);
        var activeCourseIds = db.CourseEntitlements.Where(x => x.StudentId == studentId && x.Status == "active" &&
            x.StartsAt <= now && (x.EndsAt == null || x.EndsAt > now)).Select(x => x.CourseId);
        var completedCourses = await db.Courses.Where(c => activeCourseIds.Contains(c.Id) && c.Status == "published" &&
            db.CourseLessons.Any(l => l.CourseId == c.Id && l.IsPublished) &&
            !db.CourseLessons.Any(l => l.CourseId == c.Id && l.IsPublished &&
                !db.StudentLessonProgress.Any(p => p.StudentId == studentId && p.LessonId == l.Id && p.IsCompleted)))
            .CountAsync(ct);
        var excellentQuizzes = await db.QuizAttempts.CountAsync(x => x.StudentId == studentId && x.Status == "graded" &&
            x.Score != null && x.MaxScore > 0 && x.Score.Value / x.MaxScore * 100 >= 90, ct);
        var reviewedHomework = await db.HomeworkSubmissions.CountAsync(x => x.StudentId == studentId && x.Status == "graded", ct);
        var activityDates = await db.StudentLessonProgress.Where(x => x.StudentId == studentId)
            .Select(x => x.LastViewedAt).ToListAsync(ct);
        var quizDates = await db.QuizAttempts.Where(x => x.StudentId == studentId && x.SubmittedAt != null)
            .Select(x => x.SubmittedAt!.Value).ToListAsync(ct);
        var homeworkDates = await db.HomeworkSubmissions.Where(x => x.StudentId == studentId)
            .Select(x => x.SubmittedAt).ToListAsync(ct);
        var dates = activityDates.Concat(quizDates).Concat(homeworkDates)
            .Select(x => DateOnly.FromDateTime(x.UtcDateTime)).Distinct().OrderByDescending(x => x).ToArray();
        var streak = 0;
        var cursor = DateOnly.FromDateTime(now.UtcDateTime);
        if (dates.Length > 0 && dates[0] < cursor) cursor = dates[0];
        foreach (var date in dates)
        {
            if (date == cursor) { streak++; cursor = cursor.AddDays(-1); }
            else if (date < cursor) break;
        }
        var values = new Dictionary<string, int>
        {
            ["completed_lessons"] = completedLessons, ["completed_courses"] = completedCourses,
            ["excellent_quizzes"] = excellentQuizzes, ["reviewed_homework"] = reviewedHomework, ["streak_days"] = streak
        };
        var definitions = await db.BadgeDefinitions.AsNoTracking().Where(x => x.IsActive).ToListAsync(ct);
        var awarded = await db.StudentBadgeAwards.Where(x => x.StudentId == studentId).Select(x => x.BadgeCode).ToListAsync(ct);
        foreach (var definition in definitions)
        {
            if (awarded.Contains(definition.Code) || !values.TryGetValue(definition.RuleType, out var value) || value < definition.Threshold) continue;
            var awardId = Guid.NewGuid();
            db.StudentBadgeAwards.Add(new StudentBadgeAward
            {
                Id = awardId, StudentId = studentId, BadgeCode = definition.Code, AwardedAt = now,
                EvidenceJson = JsonSerializer.Serialize(new { definition.RuleType, value, threshold = definition.Threshold })
            });
            db.AuditEvents.Add(new DrAbdallah.Domain.Auditing.AuditEvent
            {
                Id = Guid.NewGuid(), ActorUserId = studentId, Action = "achievement.badge.awarded",
                EntityType = "student_badge", EntityId = awardId,
                DetailsJson = JsonSerializer.Serialize(new { definition.Code, value })
            });
        }
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear(); // A concurrent recalculation already persisted the same idempotent award.
        }
    }

    public async Task RefreshLeaderboardAsync(string category, DateOnly start, DateOnly end, CancellationToken ct)
    {
        if (end < start || end.DayNumber - start.DayNumber > 90) throw new ArgumentOutOfRangeException(nameof(end));
        if (category is not ("course_completion" or "quiz_excellence" or "homework_completion" or "lesson_engagement" or "consistency"))
            throw new ArgumentException("Invalid leaderboard category.", nameof(category));
        var from = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var until = new DateTimeOffset(end.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var candidates = await db.StudentProfiles.AsNoTracking().Select(x => x.UserId).ToListAsync(ct);
        var rows = new List<(Guid StudentId, decimal Metric, DateTimeOffset LastActivity)>();
        foreach (var studentId in candidates)
        {
            var entitled = await db.CourseEntitlements.AnyAsync(x => x.StudentId == studentId && x.Status == "active" &&
                x.StartsAt < until && (x.EndsAt == null || x.EndsAt >= from), ct);
            if (!entitled) continue;
            decimal metric = category switch
            {
                "course_completion" => await CountCompletedCoursesAsync(studentId, from, until, ct),
                "quiz_excellence" => await db.QuizAttempts.CountAsync(x => x.StudentId == studentId && x.Status == "graded" &&
                    x.GradedAt >= from && x.GradedAt < until && x.Score != null && x.MaxScore > 0 &&
                    x.Score.Value / x.MaxScore * 100 >= 90, ct),
                "homework_completion" => await db.HomeworkSubmissions.CountAsync(x => x.StudentId == studentId && x.Status == "graded" &&
                    x.ReviewedAt >= from && x.ReviewedAt < until, ct),
                "lesson_engagement" => await db.StudentLessonProgress.CountAsync(x => x.StudentId == studentId &&
                    x.LastViewedAt >= from && x.LastViewedAt < until, ct),
                _ => await CountStreakDaysAsync(studentId, start, end, ct)
            };
            if (metric <= 0) continue;
            var last = await db.StudentLessonProgress.Where(x => x.StudentId == studentId)
                .Select(x => (DateTimeOffset?)x.LastViewedAt).MaxAsync(ct) ?? from;
            rows.Add((studentId, metric, last));
        }
        var existing = await db.LeaderboardSnapshots.Where(x => x.Category == category && x.PeriodStart == start && x.PeriodEnd == end).ToListAsync(ct);
        db.LeaderboardSnapshots.RemoveRange(existing);
        var generated = DateTimeOffset.UtcNow; var rank = 0;
        foreach (var row in rows.OrderByDescending(x => x.Metric).ThenBy(x => x.LastActivity).ThenBy(x => x.StudentId))
        {
            rank++;
            db.LeaderboardSnapshots.Add(new LeaderboardSnapshot
            {
                Id = Guid.NewGuid(), Category = category, PeriodStart = start, PeriodEnd = end,
                StudentId = row.StudentId, MetricValue = row.Metric, Rank = rank, GeneratedAt = generated
            });
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task<int> CountCompletedCoursesAsync(Guid studentId, DateTimeOffset from, DateTimeOffset until, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var courseIds = await db.CourseEntitlements.Where(x => x.StudentId == studentId && x.Status == "active" &&
            x.StartsAt <= now && (x.EndsAt == null || x.EndsAt > now)).Select(x => x.CourseId).Distinct().ToListAsync(ct);
        var count = 0;
        foreach (var courseId in courseIds)
        {
            var lessonIds = await db.CourseLessons.Where(x => x.CourseId == courseId && x.IsPublished).Select(x => x.Id).ToListAsync(ct);
            if (lessonIds.Count == 0) continue;
            var completedAt = await db.StudentLessonProgress.Where(x => x.StudentId == studentId &&
                lessonIds.Contains(x.LessonId) && x.IsCompleted).Select(x => x.CompletedAt).ToListAsync(ct);
            if (completedAt.Count == lessonIds.Count && completedAt.Max() is DateTimeOffset lastCompleted && lastCompleted >= from && lastCompleted < until) count++;
        }
        return count;
    }

    private async Task<int> CountStreakDaysAsync(Guid studentId, DateOnly start, DateOnly end, CancellationToken ct)
    {
        var dates = await db.StudentLessonProgress.Where(x => x.StudentId == studentId && x.LastViewedAt >=
                new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)) &&
                x.LastViewedAt < new DateTimeOffset(end.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)))
            .Select(x => x.LastViewedAt.UtcDateTime.Date).Distinct().ToListAsync(ct);
        var set = dates.Select(DateOnly.FromDateTime).ToHashSet();
        var longest = 0; var current = 0; DateOnly? previous = null;
        foreach (var date in set.OrderBy(x => x))
        {
            current = previous is not null && date.DayNumber == previous.Value.DayNumber + 1 ? current + 1 : 1;
            longest = Math.Max(longest, current); previous = date;
        }
        return longest;
    }
}
