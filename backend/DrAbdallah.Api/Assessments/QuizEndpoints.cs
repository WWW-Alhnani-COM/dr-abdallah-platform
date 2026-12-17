using System.Security.Claims;
using DrAbdallah.Api.Authorization;
using DrAbdallah.Api.Achievements;
using System.Text.Json;
using DrAbdallah.Domain.Academic;
using DrAbdallah.Domain.Assessments;
using DrAbdallah.Domain.Auditing;
using DrAbdallah.Infrastructure.Persistence;
using DrAbdallah.Infrastructure.Notifications;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DrAbdallah.Api.Assessments;

public static class QuizEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapQuizEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var doctor = endpoints.MapGroup("/api/v1/admin").WithTags("Quiz authoring and grading")
            .RequireAuthorization(policy => policy.RequireRole("Doctor"))
            .AddEndpointFilter<DoctorCourseOwnershipFilter>();
        doctor.MapGet("/courses/{courseId:guid}/quizzes", GetDoctorQuizzesAsync);
        doctor.MapPost("/courses/{courseId:guid}/quizzes", CreateQuizAsync);
        doctor.MapPost("/quizzes/{quizId:guid}/questions", AddQuestionAsync);
        doctor.MapPost("/quizzes/{quizId:guid}/publish", PublishQuizAsync);
        doctor.MapPost("/quizzes/{quizId:guid}/release-results", ReleaseResultsAsync);
        doctor.MapGet("/quizzes/{quizId:guid}/attempts", GetQuizAttemptsAsync);
        doctor.MapPost("/quiz-attempts/{attemptId:guid}/questions/{attemptQuestionId:guid}/grade", GradeManualAnswerAsync);

        var student = endpoints.MapGroup("/api/v1/student").WithTags("Student assessments")
            .RequireAuthorization(policy => policy.RequireRole("Student"));
        student.MapGet("/courses/{courseId:guid}/quizzes", GetStudentQuizzesAsync);
        student.MapPost("/quizzes/{quizId:guid}/attempts", StartAttemptAsync);
        student.MapGet("/quiz-attempts/{attemptId:guid}", GetAttemptAsync);
        student.MapPut("/quiz-attempts/{attemptId:guid}/questions/{attemptQuestionId:guid}/answer", SaveAnswerAsync);
        student.MapPost("/quiz-attempts/{attemptId:guid}/submit", SubmitAttemptAsync);
        return endpoints;
    }

    private static async Task<IResult> GetDoctorQuizzesAsync(
        Guid courseId, AppDbContext db, CancellationToken ct, int page = 1, int pageSize = 20)
    {
        page = Math.Clamp(page, 1, 100_000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Quizzes.AsNoTracking().Where(x => x.CourseId == courseId);
        var totalCount = await query.CountAsync(ct);
        var quizzes = await query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.Id, x.TitleAr, x.TitleEn, x.IsPublished, x.StartsAt, x.EndsAt,
                x.TimeLimitMinutes, x.AttemptLimit, x.PassingScorePercent,
                x.RandomizeQuestions, x.RevealAnswersAfterSubmission, x.ShowResultsImmediately,
                x.ResultsReleasedAt,
                QuestionCount = db.QuizQuestions.Count(question => question.QuizId == x.Id),
                AttemptCount = db.QuizAttempts.Count(attempt => attempt.QuizId == x.Id)
            }).ToListAsync(ct);
        return Results.Ok(Page(quizzes, totalCount, page, pageSize));
    }

        private static async Task<IResult> CreateQuizAsync(
        Guid courseId, QuizWriteRequest request, ClaimsPrincipal principal,
        AppDbContext db, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.TitleAr) || string.IsNullOrWhiteSpace(request.TitleEn) ||
            request.TimeLimitMinutes is < 1 or > 600 || request.AttemptLimit is < 1 or > 20 ||
            request.PassingScorePercent is < 0 or > 100 ||
            (request.StartsAt is not null && request.EndsAt is not null && request.EndsAt <= request.StartsAt))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["quiz"] = ["إعدادات الاختبار غير صالحة."] });
        if (!await db.Courses.AnyAsync(x => x.Id == courseId, ct)) return Results.NotFound();
        if (request.LessonId is Guid lessonId &&
            !await db.CourseLessons.AnyAsync(x => x.Id == lessonId && x.CourseId == courseId, ct))
            return Results.BadRequest(new { message = "الدرس المحدد لا يتبع هذا الكورس." });

        var quiz = new Quiz
        {
            Id = Guid.NewGuid(), CourseId = courseId, LessonId = request.LessonId,
            TitleAr = request.TitleAr.Trim(), TitleEn = request.TitleEn.Trim(),
            DescriptionAr = request.DescriptionAr, DescriptionEn = request.DescriptionEn,
            StartsAt = request.StartsAt, EndsAt = request.EndsAt,
            TimeLimitMinutes = request.TimeLimitMinutes, AttemptLimit = request.AttemptLimit,
            PassingScorePercent = request.PassingScorePercent,
            RandomizeQuestions = request.RandomizeQuestions,
            RevealAnswersAfterSubmission = request.RevealAnswersAfterSubmission,
            ShowResultsImmediately = request.ShowResultsImmediately
        };
        db.Quizzes.Add(quiz);
        db.AuditEvents.Add(NewAudit(principal, "quiz.created", "quiz", quiz.Id));
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/admin/quizzes/{quiz.Id}", new { quiz.Id, quiz.TitleAr, quiz.IsPublished });
    }

    private static async Task<IResult> AddQuestionAsync(
        Guid quizId, QuestionWriteRequest request, ClaimsPrincipal principal,
        AppDbContext db, CancellationToken ct)
    {
        var quiz = await db.Quizzes.SingleOrDefaultAsync(x => x.Id == quizId, ct);
        if (quiz is null) return Results.NotFound();
        if (quiz.IsPublished || await db.QuizAttempts.AnyAsync(x => x.QuizId == quizId, ct))
            return Results.Conflict(new { message = "لا يمكن تعديل أسئلة اختبار منشور أو بدأ الطلاب محاولاته." });
        var type = request.QuestionType?.ToLowerInvariant();
        if (type is not ("multiple_choice" or "true_false" or "short_answer" or "manual") ||
            string.IsNullOrWhiteSpace(request.TextAr) || string.IsNullOrWhiteSpace(request.TextEn) ||
            request.Score <= 0 || request.SortOrder < 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["question"] = ["بيانات السؤال غير صالحة."] });

        var options = request.Options ?? [];
        if (type is "multiple_choice" or "true_false")
        {
            if (options.Length < 2 || options.Count(x => x.IsCorrect) != 1 ||
                options.Any(x => string.IsNullOrWhiteSpace(x.TextAr) || string.IsNullOrWhiteSpace(x.TextEn)) ||
                (type == "true_false" && options.Length != 2))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["options"] = ["أضف خيارين على الأقل وحدد إجابة صحيحة واحدة."] });
        }
        else if (options.Length != 0)
            return Results.BadRequest(new { message = "هذا النوع من الأسئلة لا يقبل خيارات." });
        if (type == "short_answer" && string.IsNullOrWhiteSpace(request.CorrectAnswerText))
            return Results.BadRequest(new { message = "الإجابة النموذجية مطلوبة للتصحيح الآلي." });

        var question = new QuizQuestion
        {
            Id = Guid.NewGuid(), QuizId = quizId, QuestionType = type,
            TextAr = request.TextAr.Trim(), TextEn = request.TextEn.Trim(),
            CorrectAnswerText = type == "short_answer" ? request.CorrectAnswerText?.Trim() : null,
            ExplanationAr = request.ExplanationAr, ExplanationEn = request.ExplanationEn,
            Score = request.Score, SortOrder = request.SortOrder, IsRequired = request.IsRequired
        };
        db.QuizQuestions.Add(question);
        db.QuizQuestionOptions.AddRange(options.Select((option, index) => new QuizQuestionOption
        {
            Id = Guid.NewGuid(), QuestionId = question.Id, TextAr = option.TextAr.Trim(),
            TextEn = option.TextEn.Trim(), IsCorrect = option.IsCorrect, SortOrder = index
        }));
        db.AuditEvents.Add(NewAudit(principal, "quiz.question.created", "quiz_question", question.Id));
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/admin/quiz-questions/{question.Id}", new { question.Id, question.QuestionType, question.Score });
    }

    private static async Task<IResult> PublishQuizAsync(
        Guid quizId, ClaimsPrincipal principal, AppDbContext db, NotificationService notifications, CancellationToken ct)
    {
        var quiz = await db.Quizzes.SingleOrDefaultAsync(x => x.Id == quizId, ct);
        if (quiz is null) return Results.NotFound();
        var questions = await db.QuizQuestions.Where(x => x.QuizId == quizId).ToListAsync(ct);
        if (questions.Count == 0) return Results.Conflict(new { message = "أضف سؤالاً واحداً على الأقل قبل النشر." });
        foreach (var question in questions)
        {
            if (question.QuestionType is "multiple_choice" or "true_false")
            {
                var options = await db.QuizQuestionOptions.Where(x => x.QuestionId == question.Id).ToListAsync(ct);
                if (options.Count < 2 || options.Count(x => x.IsCorrect) != 1)
                    return Results.Conflict(new { message = $"السؤال {question.SortOrder + 1} يحتاج خيارات وإجابة صحيحة واحدة." });
            }
            if (question.QuestionType == "short_answer" && string.IsNullOrWhiteSpace(question.CorrectAnswerText))
                return Results.Conflict(new { message = $"السؤال {question.SortOrder + 1} يحتاج إجابة نموذجية." });
        }
        quiz.IsPublished = true;
        quiz.UpdatedAt = DateTimeOffset.UtcNow;
        db.AuditEvents.Add(NewAudit(principal, "quiz.published", "quiz", quiz.Id));
        await db.SaveChangesAsync(ct);
        var studentIds = await db.CourseEntitlements.Where(x => x.CourseId == quiz.CourseId && x.Status == "active" &&
            x.StartsAt <= DateTimeOffset.UtcNow && (x.EndsAt == null || x.EndsAt > DateTimeOffset.UtcNow))
            .Select(x => x.StudentId).Distinct().ToListAsync(ct);
        foreach (var studentId in studentIds)
            await notifications.CreateAsync(studentId, $"quiz-published:{quiz.Id:N}:{studentId:N}", "assessment",
                "اختبار جديد متاح", "New quiz available", $"تم نشر اختبار جديد: {quiz.TitleAr}.",
                $"A new quiz is available: {quiz.TitleEn}.", "/student/assessments", GetUserId(principal), ct);
        return Results.Ok(new { quiz.Id, quiz.IsPublished });
    }

    private static async Task<IResult> ReleaseResultsAsync(
        Guid quizId, ClaimsPrincipal principal, AppDbContext db, NotificationService notifications, CancellationToken ct)
    {
        var quiz = await db.Quizzes.SingleOrDefaultAsync(x => x.Id == quizId, ct);
        if (quiz is null) return Results.NotFound();
        quiz.ResultsReleasedAt = DateTimeOffset.UtcNow;
        db.AuditEvents.Add(NewAudit(principal, "quiz.results.released", "quiz", quiz.Id));
        await db.SaveChangesAsync(ct);
        var students = await db.QuizAttempts.Where(x => x.QuizId == quizId).Select(x => x.StudentId).Distinct().ToListAsync(ct);
        foreach (var studentId in students)
            await notifications.CreateAsync(studentId, $"quiz-results:{quiz.Id:N}:{quiz.ResultsReleasedAt.Value.ToUnixTimeSeconds()}", "assessment",
                "نتائج الاختبار متاحة", "Quiz results are available", $"أصبحت نتائج اختبار {quiz.TitleAr} متاحة الآن.",
                $"Results for {quiz.TitleEn} are now available.", "/student/assessments", GetUserId(principal), ct);
        return Results.Ok(new { quiz.Id, quiz.ResultsReleasedAt });
    }

    private static async Task<IResult> GetQuizAttemptsAsync(
        Guid quizId, AppDbContext db, CancellationToken ct, int page = 1, int pageSize = 20)
    {
        page = Math.Clamp(page, 1, 100_000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.QuizAttempts.AsNoTracking().Where(x => x.QuizId == quizId);
        var totalCount = await query.CountAsync(ct);
        var attempts = await query.OrderByDescending(x => x.SubmittedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.Id, x.StudentId, x.AttemptNumber, x.Status, x.StartedAt, x.SubmittedAt,
                x.Score, x.MaxScore, x.IsPassed,
                StudentName = db.StudentProfiles.Where(profile => profile.UserId == x.StudentId)
                    .Select(profile => profile.FullName).FirstOrDefault()
            }).ToListAsync(ct);
        return Results.Ok(Page(attempts, totalCount, page, pageSize));
    }

        private static async Task<IResult> GradeManualAnswerAsync(
        Guid attemptId, Guid attemptQuestionId, ManualAnswerGradeRequest request,
        ClaimsPrincipal principal, AppDbContext db, AchievementService achievements, CancellationToken ct)
    {
        var attempt = await db.QuizAttempts.Include(x => x.Quiz).SingleOrDefaultAsync(x => x.Id == attemptId, ct);
        if (attempt is null) return Results.NotFound();
        if (attempt.Status is not ("submitted" or "graded")) return Results.Conflict(new { message = "المحاولة ليست جاهزة للتصحيح اليدوي." });
        var question = await db.QuizAttemptQuestions.SingleOrDefaultAsync(
            x => x.Id == attemptQuestionId && x.AttemptId == attemptId && x.QuestionType == "manual", ct);
        if (question is null) return Results.NotFound();
        if (request.AwardedScore < 0 || request.AwardedScore > question.Score)
            return Results.BadRequest(new { message = "الدرجة يجب أن تكون بين صفر ودرجة السؤال." });
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var answer = await db.QuizAnswers.SingleOrDefaultAsync(x => x.AttemptQuestionId == question.Id, ct);
        if (answer is null)
        {
            answer = new QuizAnswer { Id = Guid.NewGuid(), AttemptQuestionId = question.Id };
            db.QuizAnswers.Add(answer);
        }
        answer.AwardedScore = request.AwardedScore;
        answer.ManualFeedback = request.Feedback;
        answer.IsManuallyGraded = true;
        answer.UpdatedAt = DateTimeOffset.UtcNow;

        // Persist the current grade before counting graded manual answers. A LINQ query
        // against the database does not include unsaved Added/Modified tracked values.
        await db.SaveChangesAsync(ct);
        var manualQuestions = await db.QuizAttemptQuestions
            .Where(x => x.AttemptId == attemptId && x.QuestionType == "manual")
            .Select(x => x.Id).ToListAsync(ct);
        var gradedManualCount = await db.QuizAnswers.CountAsync(
            x => manualQuestions.Contains(x.AttemptQuestionId) && x.IsManuallyGraded, ct);
        if (gradedManualCount == manualQuestions.Count)
        {
            var allQuestionIds = await db.QuizAttemptQuestions
                .Where(x => x.AttemptId == attemptId).Select(x => x.Id).ToListAsync(ct);
            var answerRows = await db.QuizAnswers
                .Where(x => allQuestionIds.Contains(x.AttemptQuestionId)).ToListAsync(ct);
            attempt.Score = answerRows.Sum(x => x.AwardedScore ?? 0);
            attempt.Status = "graded";
            attempt.GradedAt = DateTimeOffset.UtcNow;
            attempt.IsPassed = attempt.MaxScore > 0 && attempt.Score.Value / attempt.MaxScore * 100 >= attempt.Quiz.PassingScorePercent;
        }
        db.AuditEvents.Add(NewAudit(principal, "quiz.answer.manually_graded", "quiz_attempt", attempt.Id));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        if (attempt.Status == "graded") await achievements.RecalculateStudentAsync(attempt.StudentId, ct);
        return Results.Ok(new { AttemptId = attempt.Id, AnswerId = answer.Id, answer.AwardedScore, answer.ManualFeedback, attempt.Status, attempt.Score, attempt.IsPassed });
    }

    private static async Task<IResult> GetStudentQuizzesAsync(
        Guid courseId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct,
        int page = 1, int pageSize = 20)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        if (!await HasCourseAccessAsync(db, studentId.Value, courseId, ct)) return Results.Forbid();
        page = Math.Clamp(page, 1, 100_000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var now = DateTimeOffset.UtcNow;
        var query = db.Quizzes.AsNoTracking()
            .Where(x => x.CourseId == courseId && x.IsPublished &&
                (x.StartsAt == null || x.StartsAt <= now) && (x.EndsAt == null || x.EndsAt > now));
        var totalCount = await query.CountAsync(ct);
        var quizzes = await query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.Id, x.TitleAr, x.TitleEn, x.DescriptionAr, x.DescriptionEn,
                x.TimeLimitMinutes, x.AttemptLimit, x.PassingScorePercent,
                QuestionCount = db.QuizQuestions.Count(question => question.QuizId == x.Id),
                AttemptsUsed = db.QuizAttempts.Count(attempt =>
                    attempt.QuizId == x.Id && attempt.StudentId == studentId.Value),
                LatestAttempt = db.QuizAttempts
                    .Where(attempt => attempt.QuizId == x.Id && attempt.StudentId == studentId.Value)
                    .OrderByDescending(attempt => attempt.AttemptNumber)
                    .Select(attempt => new { attempt.Id, attempt.Status, attempt.Score, attempt.IsPassed })
                    .FirstOrDefault()
            }).ToListAsync(ct);
        return Results.Ok(Page(quizzes, totalCount, page, pageSize));
    }

        private static async Task<IResult> StartAttemptAsync(
        Guid quizId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var quiz = await db.Quizzes.SingleOrDefaultAsync(x => x.Id == quizId && x.IsPublished, ct);
        if (quiz is null) return Results.NotFound();
        var now = DateTimeOffset.UtcNow;
        if ((quiz.StartsAt is DateTimeOffset starts && now < starts) || (quiz.EndsAt is DateTimeOffset ends && now >= ends))
            return Results.Conflict(new { message = "الاختبار خارج فترة الإتاحة." });
        if (!await HasCourseAccessAsync(db, studentId.Value, quiz.CourseId, ct)) return Results.Forbid();

        // Serialize attempt allocation so concurrent requests cannot both pass the
        // attempt-limit check and allocate the same next attempt number.
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, ct);
            var existing = await db.QuizAttempts.SingleOrDefaultAsync(
                x => x.QuizId == quizId && x.StudentId == studentId.Value && x.Status == "in_progress", ct);
            if (existing is not null)
            {
                if (existing.ExpiresAt > now)
                {
                    await transaction.CommitAsync(ct);
                    return Results.Ok(new { existing.Id, existing.AttemptNumber, existing.ExpiresAt, resumed = true });
                }
                existing.Status = "expired";
                existing.SubmittedAt = now;
                await db.SaveChangesAsync(ct);
            }

            var used = await db.QuizAttempts.CountAsync(
                x => x.QuizId == quizId && x.StudentId == studentId.Value, ct);
            if (used >= quiz.AttemptLimit) return Results.Conflict(new { message = "استنفدت عدد المحاولات المسموح بها." });

            var sourceQuestions = await db.QuizQuestions.AsNoTracking().Where(x => x.QuizId == quizId)
                .OrderBy(x => x.SortOrder).ToListAsync(ct);
            if (sourceQuestions.Count == 0) return Results.Conflict(new { message = "لا توجد أسئلة في هذا الاختبار." });
            if (quiz.RandomizeQuestions) sourceQuestions = sourceQuestions.OrderBy(_ => Random.Shared.Next()).ToList();

            var attempt = new QuizAttempt
            {
                Id = Guid.NewGuid(), QuizId = quizId, StudentId = studentId.Value,
                AttemptNumber = used + 1, StartedAt = now, ExpiresAt = now.AddMinutes(quiz.TimeLimitMinutes),
                MaxScore = sourceQuestions.Sum(x => x.Score), Status = "in_progress"
            };
            db.QuizAttempts.Add(attempt);
            for (var index = 0; index < sourceQuestions.Count; index++)
            {
                var question = sourceQuestions[index];
                var options = await db.QuizQuestionOptions.AsNoTracking().Where(x => x.QuestionId == question.Id)
                    .OrderBy(x => x.SortOrder).ToListAsync(ct);
                if (quiz.RandomizeQuestions) options = options.OrderBy(_ => Random.Shared.Next()).ToList();
                var correctOptionId = options.SingleOrDefault(x => x.IsCorrect)?.Id;
                var snapshot = options.Select(x => new OptionSnapshot(x.Id, x.TextAr, x.TextEn)).ToList();
                db.QuizAttemptQuestions.Add(new QuizAttemptQuestion
                {
                    Id = Guid.NewGuid(), AttemptId = attempt.Id, SourceQuestionId = question.Id,
                    QuestionType = question.QuestionType, TextAr = question.TextAr, TextEn = question.TextEn,
                    OptionsSnapshotJson = JsonSerializer.Serialize(snapshot, JsonOptions),
                    CorrectOptionId = correctOptionId, CorrectAnswerText = question.CorrectAnswerText,
                    ExplanationAr = question.ExplanationAr, ExplanationEn = question.ExplanationEn,
                    Score = question.Score, SortOrder = index, IsRequired = question.IsRequired
                });
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.Created($"/api/v1/student/quiz-attempts/{attempt.Id}",
                new { attempt.Id, attempt.AttemptNumber, attempt.ExpiresAt, resumed = false });
        }
        catch (Exception exception) when (IsDatabaseConcurrencyConflict(exception))
        {
            return Results.Conflict(new
            {
                message = "تعذر بدء المحاولة بسبب طلب متزامن. حدّث الصفحة ثم حاول مرة أخرى."
            });
        }
    }

    private static object Page<T>(IReadOnlyCollection<T> items, int totalCount, int page, int pageSize) =>
        new
        {
            items,
            totalCount,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        };

    private static bool IsDatabaseConcurrencyConflict(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException!)
        {
            if (current is Npgsql.PostgresException postgres &&
                (postgres.SqlState == Npgsql.PostgresErrorCodes.SerializationFailure ||
                 postgres.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation))
                return true;
        }
        return false;
    }

    private static async Task<IResult> GetAttemptAsync(
        Guid attemptId, ClaimsPrincipal principal, AppDbContext db, AchievementService achievements, CancellationToken ct)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var attempt = await db.QuizAttempts.Include(x => x.Quiz)
            .SingleOrDefaultAsync(x => x.Id == attemptId && x.StudentId == studentId.Value, ct);
        if (attempt is null) return Results.NotFound();
        if (!await HasCourseAccessAsync(db, studentId.Value, attempt.Quiz.CourseId, ct)) return Results.Forbid();
        var questions = await db.QuizAttemptQuestions.AsNoTracking().Where(x => x.AttemptId == attemptId)
            .OrderBy(x => x.SortOrder).ToListAsync(ct);
        var questionIds = questions.Select(x => x.Id).ToArray();
        var answers = await db.QuizAnswers.AsNoTracking().Where(x => questionIds.Contains(x.AttemptQuestionId))
            .ToDictionaryAsync(x => x.AttemptQuestionId, ct);
        var showScore = attempt.Status == "graded" && (attempt.Quiz.ShowResultsImmediately || attempt.Quiz.ResultsReleasedAt != null);
        var reveal = attempt.Status == "graded" && attempt.Quiz.RevealAnswersAfterSubmission &&
            (attempt.Quiz.ShowResultsImmediately || attempt.Quiz.ResultsReleasedAt != null);
        return Results.Ok(new
        {
            attempt.Id, attempt.QuizId, attempt.AttemptNumber, attempt.Status, attempt.StartedAt,
            attempt.ExpiresAt, attempt.SubmittedAt, attempt.MaxScore,
            Score = showScore ? attempt.Score : null,
            IsPassed = showScore ? attempt.IsPassed : null,
            Questions = questions.Select(question =>
            {
                answers.TryGetValue(question.Id, out var answer);
                var options = JsonSerializer.Deserialize<List<OptionSnapshot>>(question.OptionsSnapshotJson, JsonOptions) ?? [];
                return new
                {
                    question.Id, question.QuestionType, question.TextAr, question.TextEn, question.Score, question.SortOrder, question.IsRequired,
                    Options = options.Select(option => new
                    {
                        option.Id, option.TextAr, option.TextEn,
                        IsCorrect = reveal ? option.Id == question.CorrectOptionId : (bool?)null
                    }),
                    AnswerText = answer?.AnswerText, answer?.SelectedOptionId,
                    AwardedScore = showScore ? answer?.AwardedScore : null,
                    Feedback = showScore ? answer?.ManualFeedback : null,
                    CorrectAnswerText = reveal ? question.CorrectAnswerText : null,
                    ExplanationAr = reveal ? question.ExplanationAr : null,
                    ExplanationEn = reveal ? question.ExplanationEn : null
                };
            })
        });
    }

    private static async Task<IResult> SaveAnswerAsync(
        Guid attemptId, Guid attemptQuestionId, SaveQuizAnswerRequest request,
        ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var attempt = await db.QuizAttempts.Include(x => x.Quiz).SingleOrDefaultAsync(
            x => x.Id == attemptId && x.StudentId == studentId.Value, ct);
        if (attempt is null) return Results.NotFound();
        if (attempt.Status != "in_progress" || DateTimeOffset.UtcNow >= attempt.ExpiresAt)
            return Results.Conflict(new { message = "انتهى وقت المحاولة أو تم تسليمها." });
        if (!await HasCourseAccessAsync(db, studentId.Value, attempt.Quiz.CourseId, ct))
            return Results.Forbid();
        var question = await db.QuizAttemptQuestions.SingleOrDefaultAsync(
            x => x.Id == attemptQuestionId && x.AttemptId == attemptId, ct);
        if (question is null) return Results.NotFound();
        if (question.QuestionType is "multiple_choice" or "true_false")
        {
            var options = JsonSerializer.Deserialize<List<OptionSnapshot>>(question.OptionsSnapshotJson, JsonOptions) ?? [];
            if (request.SelectedOptionId is null || options.All(x => x.Id != request.SelectedOptionId))
                return Results.BadRequest(new { message = "اختر إجابة من الخيارات المتاحة." });
        }
        else if (string.IsNullOrWhiteSpace(request.AnswerText) && question.QuestionType != "manual")
            return Results.BadRequest(new { message = "الإجابة مطلوبة." });

        var answer = await db.QuizAnswers.SingleOrDefaultAsync(x => x.AttemptQuestionId == question.Id, ct);
        if (answer is null)
        {
            answer = new QuizAnswer { Id = Guid.NewGuid(), AttemptQuestionId = question.Id };
            db.QuizAnswers.Add(answer);
        }
        answer.SelectedOptionId = request.SelectedOptionId;
        answer.AnswerText = request.AnswerText;
        answer.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { question.Id, saved = true });
    }

    private static async Task<IResult> SubmitAttemptAsync(
        Guid attemptId, ClaimsPrincipal principal, AppDbContext db, AchievementService achievements, CancellationToken ct)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var attempt = await db.QuizAttempts.Include(x => x.Quiz)
            .SingleOrDefaultAsync(x => x.Id == attemptId && x.StudentId == studentId.Value, ct);
        if (attempt is null) return Results.NotFound();
        if (attempt.Status != "in_progress") return Results.Conflict(new { message = "تم تسليم هذه المحاولة مسبقاً." });
        if (!await HasCourseAccessAsync(db, studentId.Value, attempt.Quiz.CourseId, ct)) return Results.Forbid();
        if (DateTimeOffset.UtcNow >= attempt.ExpiresAt)
        {
            attempt.Status = "expired";
            attempt.SubmittedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.Conflict(new { message = "انتهى وقت الاختبار، ولم يعد بالإمكان تسليم الإجابات." });
        }

        var questions = await db.QuizAttemptQuestions.Where(x => x.AttemptId == attemptId).ToListAsync(ct);
        var ids = questions.Select(x => x.Id).ToArray();
        var answers = await db.QuizAnswers.Where(x => ids.Contains(x.AttemptQuestionId)).ToDictionaryAsync(x => x.AttemptQuestionId, ct);
        var hasManual = questions.Any(x => x.QuestionType == "manual");
        var missingRequired = questions.Any(question =>
        {
            if (!question.IsRequired) return false;
            if (!answers.TryGetValue(question.Id, out var answer)) return true;
            return question.QuestionType is "multiple_choice" or "true_false"
                ? answer.SelectedOptionId is null
                : string.IsNullOrWhiteSpace(answer.AnswerText);
        });
        if (missingRequired)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["answers"] = ["أكمل جميع الأسئلة الإلزامية قبل تسليم الاختبار."] });

        foreach (var question in questions)
        {
            answers.TryGetValue(question.Id, out var answer);
            if (answer is null)
            {
                answer = new QuizAnswer { Id = Guid.NewGuid(), AttemptQuestionId = question.Id };
                db.QuizAnswers.Add(answer);
                answers[question.Id] = answer;
            }
            if (question.QuestionType is "multiple_choice" or "true_false")
                answer.AwardedScore = answer.SelectedOptionId == question.CorrectOptionId ? question.Score : 0;
            else if (question.QuestionType == "short_answer")
                answer.AwardedScore = Normalize(answer.AnswerText) == Normalize(question.CorrectAnswerText) ? question.Score : 0;
            else
            {
                answer.AwardedScore = null;
                answer.IsManuallyGraded = false;
            }
            answer.UpdatedAt = DateTimeOffset.UtcNow;
        }
        attempt.SubmittedAt = DateTimeOffset.UtcNow;
        attempt.Score = answers.Values.Sum(x => x.AwardedScore ?? 0);
        attempt.Status = hasManual ? "submitted" : "graded";
        if (!hasManual)
        {
            attempt.GradedAt = DateTimeOffset.UtcNow;
            attempt.IsPassed = attempt.MaxScore > 0 && attempt.Score.Value / attempt.MaxScore * 100 >= attempt.Quiz.PassingScorePercent;
        }
        await db.SaveChangesAsync(ct);
        if (attempt.Status == "graded") await achievements.RecalculateStudentAsync(studentId.Value, ct);
        return Results.Ok(new { attempt.Id, attempt.Status, attempt.SubmittedAt, attempt.Score, attempt.MaxScore, attempt.IsPassed });
    }

    private static string Normalize(string? value) => (value ?? string.Empty).Trim().ToUpperInvariant();

    private static Task<bool> HasCourseAccessAsync(AppDbContext db, Guid studentId, Guid courseId, CancellationToken ct) =>
        db.CourseEntitlements.AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId &&
            e.Status == "active" && e.StartsAt <= DateTimeOffset.UtcNow &&
            (e.EndsAt == null || e.EndsAt > DateTimeOffset.UtcNow), ct);

    private static Guid? GetUserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static AuditEvent NewAudit(ClaimsPrincipal principal, string action, string entityType, Guid entityId) =>
        new() { Id = Guid.NewGuid(), ActorUserId = GetUserId(principal), Action = action, EntityType = entityType, EntityId = entityId };
}

public sealed record QuizWriteRequest(
    Guid? LessonId, string TitleAr, string TitleEn, string? DescriptionAr, string? DescriptionEn,
    DateTimeOffset? StartsAt, DateTimeOffset? EndsAt, int TimeLimitMinutes, int AttemptLimit,
    decimal PassingScorePercent, bool RandomizeQuestions, bool RevealAnswersAfterSubmission, bool ShowResultsImmediately);
public sealed record QuestionOptionWriteRequest(string TextAr, string TextEn, bool IsCorrect);
public sealed record QuestionWriteRequest(
    string QuestionType, string TextAr, string TextEn, string? CorrectAnswerText,
    string? ExplanationAr, string? ExplanationEn, decimal Score, int SortOrder, bool IsRequired,
    QuestionOptionWriteRequest[]? Options);
public sealed record ManualAnswerGradeRequest(decimal AwardedScore, string? Feedback);
public sealed record SaveQuizAnswerRequest(Guid? SelectedOptionId, string? AnswerText);
public sealed record OptionSnapshot(Guid Id, string TextAr, string TextEn);
