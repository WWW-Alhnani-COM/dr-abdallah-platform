using System.Security.Claims;
using DrAbdallah.Api.Authorization;
using DrAbdallah.Api.Achievements;
using System.Security.Cryptography;
using DrAbdallah.Domain.Assessments;
using DrAbdallah.Domain.Auditing;
using DrAbdallah.Domain.Commerce;
using DrAbdallah.Infrastructure.Persistence;
using DrAbdallah.Infrastructure.Notifications;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DrAbdallah.Api.Assessments;

public static class HomeworkEndpoints
{
    private const int MaxAttachmentBytes = 10 * 1024 * 1024;
    private const int ChunkBytes = 1024 * 1024;

    public static IEndpointRouteBuilder MapHomeworkEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var doctor = endpoints.MapGroup("/api/v1/admin").WithTags("Homework management")
            .RequireAuthorization(policy => policy.RequireRole("Doctor"))
            .AddEndpointFilter<DoctorCourseOwnershipFilter>();
        doctor.MapGet("/courses/{courseId:guid}/homework", GetDoctorAssignmentsAsync);
        doctor.MapPost("/courses/{courseId:guid}/homework", CreateAssignmentAsync);
        doctor.MapPost("/homework/{assignmentId:guid}/publish", PublishAssignmentAsync);
        doctor.MapGet("/homework/{assignmentId:guid}/submissions", GetAssignmentSubmissionsAsync);
        doctor.MapPost("/homework/submissions/{submissionId:guid}/review", ReviewSubmissionAsync);
        doctor.MapGet("/homework/submissions/{submissionId:guid}/files/{fileId:guid}", GetDoctorSubmissionFileAsync);

        var student = endpoints.MapGroup("/api/v1/student").WithTags("Student homework")
            .RequireAuthorization(policy => policy.RequireRole("Student"));
        student.MapGet("/courses/{courseId:guid}/homework", GetStudentAssignmentsAsync);
        student.MapPost("/homework/{assignmentId:guid}/submissions", CreateSubmissionAsync);
        student.MapPut("/homework/submissions/{submissionId:guid}/files", UploadSubmissionFileAsync);
        student.MapPost("/homework/submissions/{submissionId:guid}/resubmit", ResubmitSubmissionAsync);
        student.MapGet("/homework/submissions/{submissionId:guid}/files/{fileId:guid}", GetStudentSubmissionFileAsync);
        return endpoints;
    }

    private static async Task<IResult> GetDoctorAssignmentsAsync(
        Guid courseId, AppDbContext db, CancellationToken ct, int page = 1, int pageSize = 20)
    {
        page = Math.Clamp(page, 1, 100_000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.HomeworkAssignments.AsNoTracking().Where(x => x.CourseId == courseId);
        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.Id, x.TitleAr, x.TitleEn, x.DueAt, x.AttemptLimit, x.AllowLateSubmission,
                x.MaxScore, x.IsPublished,
                SubmissionCount = db.HomeworkSubmissions.Count(submission => submission.AssignmentId == x.Id)
            }).ToListAsync(ct);
        return Results.Ok(Page(items, totalCount, page, pageSize));
    }

        private static async Task<IResult> CreateAssignmentAsync(
        Guid courseId, HomeworkWriteRequest request, ClaimsPrincipal principal,
        AppDbContext db, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.TitleAr) || string.IsNullOrWhiteSpace(request.TitleEn) ||
            string.IsNullOrWhiteSpace(request.InstructionsAr) || string.IsNullOrWhiteSpace(request.InstructionsEn) ||
            request.AttemptLimit is < 1 or > 10 || request.MaxScore <= 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["homework"] = ["بيانات الواجب غير مكتملة أو غير صالحة."] });
        if (!await db.Courses.AnyAsync(x => x.Id == courseId, ct)) return Results.NotFound();
        if (request.LessonId is Guid lessonId &&
            !await db.CourseLessons.AnyAsync(x => x.Id == lessonId && x.CourseId == courseId, ct))
            return Results.BadRequest(new { message = "الدرس المحدد لا يتبع هذا الكورس." });

        var assignment = new HomeworkAssignment
        {
            Id = Guid.NewGuid(), CourseId = courseId, LessonId = request.LessonId,
            TitleAr = request.TitleAr.Trim(), TitleEn = request.TitleEn.Trim(),
            InstructionsAr = request.InstructionsAr.Trim(), InstructionsEn = request.InstructionsEn.Trim(),
            DueAt = request.DueAt, AttemptLimit = request.AttemptLimit,
            AllowLateSubmission = request.AllowLateSubmission, MaxScore = request.MaxScore
        };
        db.HomeworkAssignments.Add(assignment);
        db.AuditEvents.Add(NewAudit(principal, "homework.created", "homework_assignment", assignment.Id));
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/admin/homework/{assignment.Id}", new { assignment.Id, assignment.TitleAr, assignment.IsPublished });
    }

    private static async Task<IResult> PublishAssignmentAsync(
        Guid assignmentId, ClaimsPrincipal principal, AppDbContext db, NotificationService notifications, CancellationToken ct)
    {
        var assignment = await db.HomeworkAssignments.SingleOrDefaultAsync(x => x.Id == assignmentId, ct);
        if (assignment is null) return Results.NotFound();
        assignment.IsPublished = true;
        assignment.UpdatedAt = DateTimeOffset.UtcNow;
        db.AuditEvents.Add(NewAudit(principal, "homework.published", "homework_assignment", assignment.Id));
        await db.SaveChangesAsync(ct);
        var studentIds = await db.CourseEntitlements.Where(x => x.CourseId == assignment.CourseId && x.Status == "active" &&
            x.StartsAt <= DateTimeOffset.UtcNow && (x.EndsAt == null || x.EndsAt > DateTimeOffset.UtcNow))
            .Select(x => x.StudentId).Distinct().ToListAsync(ct);
        foreach (var studentId in studentIds)
            await notifications.CreateAsync(studentId, $"homework-published:{assignment.Id:N}:{studentId:N}", "homework",
                "واجب جديد متاح", "New homework available", $"تم نشر واجب جديد: {assignment.TitleAr}.",
                $"New homework is available: {assignment.TitleEn}.", "/student/homework", GetUserId(principal), ct);
        return Results.Ok(new { assignment.Id, assignment.IsPublished });
    }

    private static async Task<IResult> GetStudentAssignmentsAsync(
        Guid courseId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct,
        int page = 1, int pageSize = 20)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        if (!await HasCourseAccessAsync(db, studentId.Value, courseId, ct)) return Results.Forbid();
        page = Math.Clamp(page, 1, 100_000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.HomeworkAssignments.AsNoTracking()
            .Where(x => x.CourseId == courseId && x.IsPublished);
        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.DueAt).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.Id, x.TitleAr, x.TitleEn, x.InstructionsAr, x.InstructionsEn,
                x.DueAt, x.AttemptLimit, x.AllowLateSubmission, x.MaxScore,
                AttemptsUsed = db.HomeworkSubmissions.Count(submission =>
                    submission.AssignmentId == x.Id && submission.StudentId == studentId.Value),
                LatestSubmission = db.HomeworkSubmissions
                    .Where(submission => submission.AssignmentId == x.Id && submission.StudentId == studentId.Value)
                    .OrderByDescending(submission => submission.AttemptNumber)
                    .Select(submission => new
                    {
                        submission.Id, submission.AttemptNumber, submission.Status, submission.IsLate,
                        submission.Score, submission.Feedback, submission.SubmittedAt
                    }).FirstOrDefault()
            }).ToListAsync(ct);
        return Results.Ok(Page(items, totalCount, page, pageSize));
    }

        private static async Task<IResult> CreateSubmissionAsync(
        Guid assignmentId, HomeworkSubmissionRequest request, ClaimsPrincipal principal,
        AppDbContext db, CancellationToken ct)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var assignment = await db.HomeworkAssignments.SingleOrDefaultAsync(x => x.Id == assignmentId && x.IsPublished, ct);
        if (assignment is null) return Results.NotFound();
        if (!await HasCourseAccessAsync(db, studentId.Value, assignment.CourseId, ct)) return Results.Forbid();
        var now = DateTimeOffset.UtcNow;
        var late = assignment.DueAt is DateTimeOffset due && now > due;
        if (late && !assignment.AllowLateSubmission)
            return Results.Conflict(new { message = "انتهى موعد تسليم الواجب." });
        try
        {
            // The count and insert must share a serializable transaction. The unique
            // (assignment, student, attempt number) index is the final database guard.
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, ct);
            var used = await db.HomeworkSubmissions.CountAsync(
                x => x.AssignmentId == assignmentId && x.StudentId == studentId.Value, ct);
            if (used >= assignment.AttemptLimit)
                return Results.Conflict(new { message = "استنفدت عدد محاولات تسليم الواجب." });

            var submission = new HomeworkSubmission
            {
                Id = Guid.NewGuid(), AssignmentId = assignmentId, StudentId = studentId.Value,
                AttemptNumber = used + 1, TextContent = request.TextContent?.Trim(),
                IsLate = late, Status = late ? "late" : "awaiting_grading"
            };
            db.HomeworkSubmissions.Add(submission);
            db.AuditEvents.Add(NewAudit(principal, "homework.submitted", "homework_submission", submission.Id));
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.Created($"/api/v1/student/homework/submissions/{submission.Id}",
                new { submission.Id, submission.AttemptNumber, submission.Status, submission.IsLate });
        }
        catch (Exception exception) when (IsDatabaseConcurrencyConflict(exception))
        {
            return Results.Conflict(new
            {
                message = "تعذر تسجيل التسليم بسبب طلب متزامن. حدّث الصفحة ثم حاول مرة أخرى."
            });
        }
    }

    private static async Task<IResult> ResubmitSubmissionAsync(
        Guid submissionId, HomeworkSubmissionRequest request, ClaimsPrincipal principal,
        AppDbContext db, CancellationToken ct)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var submission = await db.HomeworkSubmissions.Include(x => x.Assignment)
            .SingleOrDefaultAsync(x => x.Id == submissionId && x.StudentId == studentId.Value, ct);
        if (submission is null) return Results.NotFound();
        if (!await HasCourseAccessAsync(db, studentId.Value, submission.Assignment.CourseId, ct))
            return Results.Forbid();
        if (submission.Status != "revision_requested")
            return Results.Conflict(new { message = "لا يمكن إعادة التسليم إلا بعد طلب تعديل من الدكتور." });

        var textContent = request.TextContent?.Trim();
        var hasAttachments = await db.HomeworkSubmissionFiles.AnyAsync(x => x.SubmissionId == submissionId, ct);
        if (string.IsNullOrWhiteSpace(textContent) && !hasAttachments)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["submission"] = ["أضف إجابة نصية أو ملفاً واحداً على الأقل قبل إعادة التسليم."]
            });

        submission.TextContent = textContent;
        submission.Status = submission.IsLate ? "late" : "awaiting_grading";
        submission.Score = null;
        submission.Feedback = null;
        submission.ReviewedBy = null;
        submission.ReviewedAt = null;
        submission.SubmittedAt = DateTimeOffset.UtcNow;
        db.AuditEvents.Add(NewAudit(principal, "homework.resubmitted", "homework_submission", submission.Id));
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { submission.Id, submission.Status, submission.SubmittedAt, submission.IsLate });
    }

    private static async Task<IResult> UploadSubmissionFileAsync(
        Guid submissionId, HttpRequest request, ClaimsPrincipal principal,
        AppDbContext db, CancellationToken ct)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var submission = await db.HomeworkSubmissions.Include(x => x.Assignment).SingleOrDefaultAsync(
            x => x.Id == submissionId && x.StudentId == studentId.Value, ct);
        if (submission is null) return Results.NotFound();
        if (!await HasCourseAccessAsync(db, studentId.Value, submission.Assignment.CourseId, ct)) return Results.Forbid();
        if (submission.Status == "graded")
            return Results.Conflict(new { message = "لا يمكن تعديل ملفات واجب تمت مراجعته." });
        var contentType = request.ContentType?.Split(';')[0].Trim().ToLowerInvariant();
        if (contentType is not ("application/pdf" or "image/jpeg" or "image/png"))
            return Results.BadRequest(new { message = "الملفات المسموحة PDF أو JPG أو PNG." });
        if (request.ContentLength is null or <= 0 || request.ContentLength > MaxAttachmentBytes)
            return Results.BadRequest(new { message = "حجم الملف يجب ألا يتجاوز 10 ميجابايت." });
        await using var input = new MemoryStream();
        await request.Body.CopyToAsync(input, ct);
        var bytes = input.ToArray();
        if (bytes.LongLength != request.ContentLength || !ValidSignature(bytes, contentType))
            return Results.BadRequest(new { message = "الملف غير صالح أو لم يكتمل رفعه." });

        try
        {
            // Read the bounded request body before opening the transaction, then
            // re-check submission state and the five-file cap atomically in PostgreSQL.
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, ct);
            await db.Entry(submission).ReloadAsync(ct);
            if (submission.Status == "graded")
                return Results.Conflict(new { message = "لا يمكن تعديل ملفات واجب تمت مراجعته." });

            var fileCount = await db.HomeworkSubmissionFiles.CountAsync(x => x.SubmissionId == submissionId, ct);
            if (fileCount >= 5)
                return Results.BadRequest(new { message = "الحد الأقصى خمسة ملفات لكل محاولة." });

            var file = new PrivateFile
            {
                Id = Guid.NewGuid(), OwnerUserId = studentId.Value, Purpose = "homework_submission",
                FileName = $"homework-{submission.Id:N}-{fileCount + 1}", ContentType = contentType,
                ByteLength = bytes.LongLength, Sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
                Status = "ready"
            };
            db.PrivateFiles.Add(file);
            for (var offset = 0; offset < bytes.Length; offset += ChunkBytes)
            {
                var length = Math.Min(ChunkBytes, bytes.Length - offset);
                var data = bytes.AsSpan(offset, length).ToArray();
                db.PrivateFileChunks.Add(new PrivateFileChunk
                {
                    Id = Guid.NewGuid(), FileId = file.Id, ChunkIndex = offset / ChunkBytes,
                    Data = data, ByteLength = length,
                    Sha256 = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant()
                });
            }
            db.HomeworkSubmissionFiles.Add(new HomeworkSubmissionFile
            {
                Id = Guid.NewGuid(), SubmissionId = submissionId, PrivateFileId = file.Id
            });
            db.AuditEvents.Add(NewAudit(principal, "homework.attachment.uploaded", "homework_submission", submission.Id));
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.Ok(new { file.Id, file.FileName, file.ContentType, file.ByteLength });
        }
        catch (Exception exception) when (IsDatabaseConcurrencyConflict(exception))
        {
            return Results.Conflict(new
            {
                message = "تعذر رفع الملف بسبب طلب متزامن. حدّث الصفحة ثم حاول مرة أخرى."
            });
        }
    }

    private static async Task<IResult> GetStudentSubmissionFileAsync(
        Guid submissionId, Guid fileId, ClaimsPrincipal principal,
        AppDbContext db, HttpResponse response, CancellationToken ct)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var submission = await db.HomeworkSubmissions.Include(x => x.Assignment)
            .SingleOrDefaultAsync(x => x.Id == submissionId && x.StudentId == studentId.Value, ct);
        if (submission is null) return Results.NotFound();
        if (!await HasCourseAccessAsync(db, studentId.Value, submission.Assignment.CourseId, ct)) return Results.Forbid();
        var file = await db.PrivateFiles.AsNoTracking()
            .Where(f => f.Id == fileId && f.Status == "ready" && f.Purpose == "homework_submission" &&
                db.HomeworkSubmissionFiles.Any(link => link.SubmissionId == submissionId && link.PrivateFileId == fileId))
            .SingleOrDefaultAsync(ct);
        if (file is null) return Results.NotFound();
        return await ReturnPrivateFileAsync(file, db, response, ct);
    }

    private static async Task<IResult> GetAssignmentSubmissionsAsync(
        Guid assignmentId, AppDbContext db, CancellationToken ct, int page = 1, int pageSize = 20)
    {
        page = Math.Clamp(page, 1, 100_000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.HomeworkSubmissions.AsNoTracking().Where(x => x.AssignmentId == assignmentId);
        var totalCount = await query.CountAsync(ct);
        var submissions = await query.OrderByDescending(x => x.SubmittedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.Id, x.StudentId, x.AttemptNumber, x.TextContent, x.Status, x.IsLate,
                x.Score, x.Feedback, x.SubmittedAt, x.ReviewedAt,
                StudentName = db.StudentProfiles.Where(profile => profile.UserId == x.StudentId)
                    .Select(profile => profile.FullName).FirstOrDefault(),
                Files = db.HomeworkSubmissionFiles.Where(file => file.SubmissionId == x.Id)
                    .Join(db.PrivateFiles, link => link.PrivateFileId, file => file.Id,
                        (link, file) => new { file.Id, file.FileName, file.ContentType, file.ByteLength }).ToList()
            }).ToListAsync(ct);
        return Results.Ok(Page(submissions, totalCount, page, pageSize));
    }

        private static async Task<IResult> GetDoctorSubmissionFileAsync(
        Guid submissionId, Guid fileId, AppDbContext db, HttpResponse response, CancellationToken ct)
    {
        var file = await db.PrivateFiles.AsNoTracking()
             .Where(f => f.Id == fileId && f.Status == "ready" && f.Purpose == "homework_submission" &&
                db.HomeworkSubmissionFiles.Any(link => link.SubmissionId == submissionId && link.PrivateFileId == fileId))
            .SingleOrDefaultAsync(ct);
        if (file is null) return Results.NotFound();
        return await ReturnPrivateFileAsync(file, db, response, ct);
    }

    private static async Task<IResult> ReviewSubmissionAsync(
        Guid submissionId, HomeworkReviewRequest request, ClaimsPrincipal principal,
        AppDbContext db, NotificationService notifications, AchievementService achievements, CancellationToken ct)
    {
        var doctorId = GetUserId(principal);
        if (doctorId is null) return Results.Unauthorized();
        var submission = await db.HomeworkSubmissions.Include(x => x.Assignment)
            .SingleOrDefaultAsync(x => x.Id == submissionId, ct);
        if (submission is null) return Results.NotFound();
        if (request.Decision == "grade")
        {
            if (request.Score is null or < 0 || request.Score > submission.Assignment.MaxScore)
                return Results.BadRequest(new { message = "الدرجة خارج النطاق المسموح." });
            submission.Score = request.Score;
            submission.Status = "graded";
        }
        else if (request.Decision == "revision")
        {
            if (string.IsNullOrWhiteSpace(request.Feedback))
                return Results.BadRequest(new { message = "اكتب ملاحظات المراجعة للطالب." });
            submission.Score = null;
            submission.Status = "revision_requested";
        }
        else return Results.BadRequest(new { message = "قرار المراجعة غير معروف." });

        submission.Feedback = request.Feedback;
        submission.ReviewedBy = doctorId;
        submission.ReviewedAt = DateTimeOffset.UtcNow;
        db.AuditEvents.Add(NewAudit(principal, request.Decision == "grade" ? "homework.graded" : "homework.revision_requested",
            "homework_submission", submission.Id));
        await db.SaveChangesAsync(ct);
        if (request.Decision == "grade") await achievements.RecalculateStudentAsync(submission.StudentId, ct);
        await notifications.CreateAsync(submission.StudentId, $"homework-reviewed:{submission.Id:N}:{submission.ReviewedAt!.Value.ToUnixTimeSeconds()}", "homework",
            request.Decision == "grade" ? "تم تصحيح الواجب" : "مطلوب تعديل الواجب",
            request.Decision == "grade" ? "Homework graded" : "Homework revision requested",
            request.Decision == "grade" ? $"تم تصحيح واجبك. الدرجة: {submission.Score} من {submission.Assignment.MaxScore}." : $"طلب الدكتور تعديل الواجب: {request.Feedback}",
            request.Decision == "grade" ? $"Your homework was graded: {submission.Score} of {submission.Assignment.MaxScore}." : $"Your teacher requested a revision: {request.Feedback}",
            "/student/homework", doctorId, ct);
        return Results.Ok(new { submission.Id, submission.Status, submission.Score, submission.Feedback, submission.ReviewedAt });
    }

    private static async Task<IResult> ReturnPrivateFileAsync(
        PrivateFile file, AppDbContext db, HttpResponse response, CancellationToken ct)
    {
        await using var output = new MemoryStream(checked((int)file.ByteLength));
        var chunks = db.PrivateFileChunks.AsNoTracking().Where(x => x.FileId == file.Id)
            .OrderBy(x => x.ChunkIndex).AsAsyncEnumerable();
        await foreach (var chunk in chunks.WithCancellation(ct))
        {
            if (!string.Equals(Convert.ToHexString(SHA256.HashData(chunk.Data)).ToLowerInvariant(), chunk.Sha256, StringComparison.Ordinal))
                return Results.Problem("فشل التحقق من سلامة الملف.", statusCode: 500);
            await output.WriteAsync(chunk.Data, ct);
        }
        if (output.Length != file.ByteLength) return Results.Problem("الملف غير مكتمل.", statusCode: 500);
        response.Headers.CacheControl = "private, no-store";
        response.Headers["X-Content-Type-Options"] = "nosniff";
        return Results.File(output.ToArray(), file.ContentType, enableRangeProcessing: true);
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
            if (current is PostgresException postgres &&
                (postgres.SqlState == PostgresErrorCodes.SerializationFailure ||
                 postgres.SqlState == PostgresErrorCodes.UniqueViolation))
                return true;
        }
        return false;
    }

    private static Task<bool> HasCourseAccessAsync(AppDbContext db, Guid studentId, Guid courseId, CancellationToken ct) =>
        db.CourseEntitlements.AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId &&
            e.Status == "active" && e.StartsAt <= DateTimeOffset.UtcNow &&
            (e.EndsAt == null || e.EndsAt > DateTimeOffset.UtcNow), ct);

    private static bool ValidSignature(byte[] bytes, string contentType) =>
        contentType switch
        {
            "application/pdf" => bytes.Length >= 5 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D,
            "image/jpeg" => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            "image/png" => bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A,
            _ => false
        };

    private static Guid? GetUserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static AuditEvent NewAudit(ClaimsPrincipal principal, string action, string entityType, Guid entityId) =>
        new() { Id = Guid.NewGuid(), ActorUserId = GetUserId(principal), Action = action, EntityType = entityType, EntityId = entityId };
}

public sealed record HomeworkWriteRequest(
    Guid? LessonId, string TitleAr, string TitleEn, string InstructionsAr, string InstructionsEn,
    DateTimeOffset? DueAt, int AttemptLimit, bool AllowLateSubmission, decimal MaxScore);
public sealed record HomeworkSubmissionRequest(string? TextContent);
public sealed record HomeworkReviewRequest(string Decision, decimal? Score, string? Feedback);
