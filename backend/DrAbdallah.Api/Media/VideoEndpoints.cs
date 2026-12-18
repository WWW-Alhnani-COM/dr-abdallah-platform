using System.Security.Claims;
using System.Security.Cryptography;
using DrAbdallah.Domain.Auditing;
using DrAbdallah.Api.Authorization;
using DrAbdallah.Domain.Media;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DrAbdallah.Api.Media;

public static class VideoEndpoints
{
    private const int DefaultChunkSize = 4 * 1024 * 1024;
    private const int MaximumChunkSize = 8 * 1024 * 1024;

    public static IEndpointRouteBuilder MapVideoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var doctor = endpoints.MapGroup("/api/v1/admin")
            .WithTags("Video management")
            .RequireAuthorization(policy => policy.RequireRole("Doctor"))
            .AddEndpointFilter<DoctorCourseOwnershipFilter>();

        doctor.MapGet("/courses/{courseId:guid}/lessons", async (Guid courseId, AppDbContext db, CancellationToken cancellationToken) =>
        {
            if (!await db.Courses.AnyAsync(x => x.Id == courseId, cancellationToken)) return Results.NotFound();
            var lessons = await db.CourseLessons.AsNoTracking().Where(x => x.CourseId == courseId)
                .OrderBy(x => x.SortOrder)
                .Select(x => new { x.Id, x.TitleAr, x.TitleEn, x.SortOrder, x.IsPublished, x.ActiveVideoAssetId,
                    VideoStatus = db.MediaAssets.Where(a => a.Id == x.ActiveVideoAssetId).Select(a => a.Status).FirstOrDefault(),
                    VideoVersion = db.MediaAssets.Where(a => a.Id == x.ActiveVideoAssetId).Select(a => (int?)a.Version).FirstOrDefault(), x.ScreenPalVideoId })
                .ToListAsync(cancellationToken);
            return Results.Ok(lessons);
        });
        doctor.MapPut("/lessons/{lessonId:guid}/screenpal", SetScreenPalVideoAsync);
        doctor.MapPost("/lessons/{lessonId:guid}/videos/uploads", CreateUploadAsync);
        doctor.MapPut("/videos/uploads/{uploadId:guid}/chunks/{chunkIndex:int}", UploadChunkAsync);
        doctor.MapGet("/videos/uploads/{uploadId:guid}", GetUploadStatusAsync);
        doctor.MapPost("/videos/uploads/{uploadId:guid}/complete", CompleteUploadAsync);
        doctor.MapPost("/videos/assets/{assetId:guid}/publish", PublishVideoAsync);
        doctor.MapPost("/videos/assets/{assetId:guid}/rollback", PublishVideoAsync);

        var student = endpoints.MapGroup("/api/v1/student")
            .WithTags("Protected video playback")
            .RequireAuthorization(policy => policy.RequireRole("Student"));
        student.MapGet("/lessons/{lessonId:guid}/playback", GetLessonPlaybackAsync);
        student.MapGet("/lessons/{lessonId:guid}/screenpal", GetScreenPalPlaybackAsync);
        student.MapGet("/videos/{sourceAssetId:guid}/master.m3u8", GetMasterPlaylistAsync);
        student.MapGet("/videos/renditions/{renditionId:guid}.m3u8", GetRenditionPlaylistAsync);
        student.MapGet("/videos/segments/{segmentId:guid}", GetSegmentAsync);

        return endpoints;
    }

    private static async Task<IResult> CreateUploadAsync(
        Guid lessonId, CreateVideoUploadRequest request, ClaimsPrincipal principal,
        AppDbContext db, IConfiguration configuration, CancellationToken cancellationToken)
    {
        var maximumUploadBytes = configuration.GetValue<long?>("Media:MaximumUploadBytes") ?? 8L * 1024 * 1024 * 1024;
        if (request.TotalBytes <= 0 || request.TotalBytes > maximumUploadBytes || string.IsNullOrWhiteSpace(request.FileName))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = [$"حجم الفيديو يجب أن يكون بين 1 بايت و{maximumUploadBytes} بايت."] });
        if (request.ContentType is not ("video/mp4" or "video/webm" or "video/quicktime"))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["contentType"] = ["صيغة الفيديو غير مدعومة."] });
        if (request.Sha256 is not null && (request.Sha256.Length != 64 || !request.Sha256.All(Uri.IsHexDigit)))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["sha256"] = ["قيمة SHA-256 غير صحيحة."] });
        var lesson = await db.CourseLessons.SingleOrDefaultAsync(x => x.Id == lessonId, cancellationToken);
        if (lesson is null) return Results.NotFound();

        const int minimumChunkSize = 256 * 1024;
        var chunkSize = request.ChunkSize is >= minimumChunkSize and <= MaximumChunkSize
            ? request.ChunkSize : DefaultChunkSize;
        var count = checked((int)((request.TotalBytes + chunkSize - 1L) / chunkSize));
        var doctorId = GetUserId(principal);
        if (doctorId is null) return Results.Unauthorized();

        var session = new VideoUploadSession
        {
            Id = Guid.NewGuid(), LessonId = lessonId, DoctorId = doctorId.Value,
            FileName = Path.GetFileName(request.FileName.Trim()), ContentType = request.ContentType,
            TotalBytes = request.TotalBytes, ExpectedSha256 = request.Sha256?.ToLowerInvariant(),
            ChunkSize = chunkSize, ExpectedChunkCount = count
        };
        db.VideoUploadSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/v1/admin/videos/uploads/{session.Id}",
            new { session.Id, session.ChunkSize, session.ExpectedChunkCount, session.Status });
    }


    private static async Task<IResult> UploadChunkAsync(
        Guid uploadId, int chunkIndex, HttpRequest request, ClaimsPrincipal principal, AppDbContext db,
        CancellationToken cancellationToken)
    {
        var session = await db.VideoUploadSessions.SingleOrDefaultAsync(x => x.Id == uploadId, cancellationToken);
        if (session is null) return Results.NotFound();
        if (GetUserId(principal) != session.DoctorId) return Results.Forbid();
        if (session.Status != "uploading") return Results.Conflict(new { message = "جلسة الرفع ليست مفتوحة." });
        if (chunkIndex < 0 || chunkIndex >= session.ExpectedChunkCount) return Results.BadRequest(new { message = "رقم الجزء غير صالح." });

        var expectedLength = (int)Math.Min(session.ChunkSize, session.TotalBytes - ((long)chunkIndex * session.ChunkSize));
        if (request.ContentLength != expectedLength)
            return Results.BadRequest(new { message = "حجم الجزء لا يطابق الحجم المتوقع.", expectedLength });

        await using var buffer = new MemoryStream(expectedLength);
        await request.Body.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length != expectedLength) return Results.BadRequest(new { message = "وصل جزء غير مكتمل." });
        var data = buffer.ToArray();
        var hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        var declaredHash = request.Headers["X-Chunk-SHA256"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(declaredHash) && (declaredHash.Length != 64 || !declaredHash.All(Uri.IsHexDigit) || !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(hash), Convert.FromHexString(declaredHash.ToLowerInvariant()))))
            return Results.BadRequest(new { message = "فشل التحقق من سلامة الجزء." });

        var existing = await db.MediaChunks.SingleOrDefaultAsync(
            x => x.UploadSessionId == uploadId && x.ChunkIndex == chunkIndex, cancellationToken);
        if (existing is not null)
        {
            if (existing.Sha256 == hash && existing.ByteLength == data.Length) return Results.NoContent();
            return Results.Conflict(new { message = "يوجد جزء مختلف بهذا الرقم. ابدأ جلسة رفع جديدة." });
        }

        db.MediaChunks.Add(new MediaChunk
        {
            Id = Guid.NewGuid(), UploadSessionId = uploadId, ChunkIndex = chunkIndex,
            Data = data, ByteLength = data.Length, Sha256 = hash
        });
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/v1/admin/videos/uploads/{uploadId}", new { chunkIndex, byteLength = data.Length, sha256 = hash });
    }

    private static async Task<IResult> GetUploadStatusAsync(Guid uploadId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var session = await db.VideoUploadSessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == uploadId, cancellationToken);
        if (session is null) return Results.NotFound();
        if (GetUserId(principal) != session.DoctorId) return Results.Forbid();
        var uploaded = await db.MediaChunks.AsNoTracking()
            .Where(x => x.UploadSessionId == uploadId)
            .OrderBy(x => x.ChunkIndex)
            .Select(x => x.ChunkIndex)
            .ToListAsync(cancellationToken);
        var uploadedSet = uploaded.ToHashSet();
        var missing = Enumerable.Range(0, session.ExpectedChunkCount).Where(x => !uploadedSet.Contains(x));
        return Results.Ok(new
        {
            session.Id, session.FileName, session.TotalBytes, session.ChunkSize,
            session.ExpectedChunkCount, UploadedChunkCount = uploaded.Count,
            UploadedBytes = await db.MediaChunks.Where(x => x.UploadSessionId == uploadId).SumAsync(x => (long?)x.ByteLength, cancellationToken) ?? 0,
            MissingChunkIndexes = missing, session.Status, session.SourceAssetId
        });
    }

    private static async Task<IResult> CompleteUploadAsync(
        Guid uploadId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var doctorId = GetUserId(principal);
        if (doctorId is null) return Results.Unauthorized();

        var existing = await db.VideoUploadSessions.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == uploadId, cancellationToken);
        if (existing is null) return Results.NotFound();
        if (doctorId != existing.DoctorId) return Results.Forbid();
        if (existing.Status is "queued" or "processing" or "processed")
            return Results.Ok(new { existing.Id, existing.Status, existing.SourceAssetId });
        if (existing.Status != "uploading")
            return Results.Conflict(new { message = "تعذر إكمال جلسة الرفع." });

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            // Compare-and-set the session inside the transaction. Concurrent completion
            // requests wait for the winner and then observe the committed queued state.
            var claimed = await db.VideoUploadSessions
                .Where(x => x.Id == uploadId && x.DoctorId == doctorId.Value && x.Status == "uploading")
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, "queued"), cancellationToken);
            if (claimed == 0)
            {
                var current = await db.VideoUploadSessions.AsNoTracking()
                    .SingleOrDefaultAsync(x => x.Id == uploadId, cancellationToken);
                if (current is null) return Results.NotFound();
                if (current.Status is "queued" or "processing" or "processed")
                    return Results.Ok(new { current.Id, current.Status, current.SourceAssetId });
                return Results.Conflict(new { message = "جلسة الرفع قيد الإكمال أو لم تعد متاحة." });
            }

            var session = await db.VideoUploadSessions.SingleAsync(x => x.Id == uploadId, cancellationToken);
            var chunks = db.MediaChunks.AsNoTracking().Where(x => x.UploadSessionId == uploadId)
                .OrderBy(x => x.ChunkIndex).AsAsyncEnumerable();
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long total = 0;
            var expectedIndex = 0;
            await foreach (var chunk in chunks.WithCancellation(cancellationToken))
            {
                if (chunk.ChunkIndex != expectedIndex++)
                    return Results.Conflict(new { message = "هناك أجزاء مفقودة؛ استكمل الرفع أولاً." });
                hash.AppendData(chunk.Data);
                total += chunk.ByteLength;
            }
            if (expectedIndex != session.ExpectedChunkCount || total != session.TotalBytes)
                return Results.Conflict(new { message = "لم تكتمل جميع أجزاء الفيديو.", receivedChunks = expectedIndex, expectedChunks = session.ExpectedChunkCount });

            var actualHash = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(session.ExpectedSha256) &&
                !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(actualHash), Convert.FromHexString(session.ExpectedSha256)))
                return Results.BadRequest(new { message = "بصمة الفيديو لا تطابق الملف الأصلي." });

            var version = (await db.MediaAssets.Where(x => x.LessonId == session.LessonId && x.Kind == "source")
                .MaxAsync(x => (int?)x.Version, cancellationToken) ?? 0) + 1;
            var source = new MediaAsset
            {
                Id = Guid.NewGuid(), LessonId = session.LessonId, Version = version,
                Kind = "source", FileName = session.FileName, ContentType = session.ContentType,
                ByteLength = total, Sha256 = actualHash, Status = "queued"
            };
            db.MediaAssets.Add(source);
            await db.SaveChangesAsync(cancellationToken);
            await db.MediaChunks.Where(x => x.UploadSessionId == uploadId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.AssetId, source.Id)
                    .SetProperty(x => x.UploadSessionId, (Guid?)null), cancellationToken);
            session.SourceAssetId = source.Id;
            session.ExpectedSha256 = actualHash;
            session.Status = "queued";
            session.CompletedAt = DateTimeOffset.UtcNow;
            db.VideoProcessingJobs.Add(new VideoProcessingJob
            {
                Id = Guid.NewGuid(), UploadSessionId = session.Id, Status = "pending"
            });
            db.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(), ActorUserId = doctorId, Action = "video.upload.completed",
                EntityType = "video_asset", EntityId = source.Id
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Accepted($"/api/v1/admin/videos/uploads/{uploadId}",
                new { session.Id, session.Status, session.SourceAssetId, message = "اكتمل الرفع وبدأت معالجة الفيديو بالخلفية." });
        }
        catch (Exception exception) when (IsPostgresConcurrencyConflict(exception))
        {
            return Results.Conflict(new { message = "تعارض إكمال رفع الفيديو مع عملية أخرى. أعد المحاولة بعد تحديث الحالة." });
        }
    }


    private static async Task<IResult> PublishVideoAsync(
        Guid assetId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            var asset = await db.MediaAssets.SingleOrDefaultAsync(
                x => x.Id == assetId && x.Kind == "source" && x.Status == "ready", cancellationToken);
            if (asset is null) return Results.NotFound(new { message = "الفيديو غير جاهز للنشر." });
            var lesson = await db.CourseLessons.SingleOrDefaultAsync(x => x.Id == asset.LessonId, cancellationToken);
            if (lesson is null) return Results.NotFound();

            await db.MediaAssets
                .Where(x => x.LessonId == asset.LessonId && x.Kind == "source" && x.IsPublished && x.Id != asset.Id)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.IsPublished, false), cancellationToken);
            asset.IsPublished = true;
            lesson.ActiveVideoAssetId = asset.Id;
            lesson.ScreenPalVideoId = null;
            lesson.UpdatedAt = DateTimeOffset.UtcNow;
            db.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(), ActorUserId = GetUserId(principal), Action = "video.version.published",
                EntityType = "video_asset", EntityId = asset.Id
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(new { asset.Id, asset.Version, asset.IsPublished });
        }
        catch (Exception exception) when (IsPostgresConcurrencyConflict(exception))
        {
            return Results.Conflict(new { message = "تعارض نشر نسخة الفيديو مع عملية أخرى. أعد تحميل الدرس وحاول مجدداً." });
        }
    }


    private static async Task<IResult> SetScreenPalVideoAsync(
        Guid lessonId, ScreenPalVideoRequest request, ClaimsPrincipal principal,
        AppDbContext db, CancellationToken cancellationToken)
    {
        var videoId = string.IsNullOrWhiteSpace(request.VideoId) ? null : request.VideoId.Trim();
        if (videoId is not null && (videoId.Length is < 8 or > 32 || !videoId.All(char.IsAsciiLetterOrDigit)))
            return Results.ValidationProblem(new Dictionary<string, string[]> {
                ["videoId"] = ["معرّف ScreenPal غير صالح. أدخل معرّف الفيديو فقط دون رابط أو HTML."]
            });

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            var lesson = await db.CourseLessons.SingleOrDefaultAsync(x => x.Id == lessonId, cancellationToken);
            if (lesson is null) return Results.NotFound();

            // Switching to ScreenPal atomically deactivates the current HLS source.
            if (videoId is not null && lesson.ActiveVideoAssetId is Guid activeAssetId)
            {
                var activeAsset = await db.MediaAssets.SingleOrDefaultAsync(
                    x => x.Id == activeAssetId && x.Kind == "source", cancellationToken);
                if (activeAsset is not null) activeAsset.IsPublished = false;
                lesson.ActiveVideoAssetId = null;
            }

            lesson.ScreenPalVideoId = videoId;
            lesson.UpdatedAt = DateTimeOffset.UtcNow;
            db.AuditEvents.Add(new AuditEvent {
                Id = Guid.NewGuid(), ActorUserId = GetUserId(principal),
                Action = videoId is null ? "lesson.screenpal.removed" : "lesson.screenpal.updated",
                EntityType = "lesson", EntityId = lesson.Id
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(new { lesson.Id, lesson.ScreenPalVideoId });
        }
        catch (Exception exception) when (IsPostgresConcurrencyConflict(exception))
        {
            return Results.Conflict(new { message = "تعارض تغيير مصدر المحاضرة مع عملية أخرى. أعد تحميل الدرس وحاول مجدداً." });
        }
    }

    private static async Task<IResult> GetScreenPalPlaybackAsync(
        Guid lessonId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var lesson = await db.CourseLessons.AsNoTracking()
            .Where(x => x.Id == lessonId && x.IsPublished && x.Course.Status == "published" &&
                x.ActiveVideoAssetId == null && x.ScreenPalVideoId != null)
            .Select(x => new { x.Id, x.CourseId, VideoId = x.ScreenPalVideoId! })
            .SingleOrDefaultAsync(cancellationToken);
        if (lesson is null) return Results.NotFound();
        if (!await HasCourseAccessAsync(db, studentId.Value, lesson.CourseId, cancellationToken))
            return Results.Forbid();

        var embedUrl = $"https://go.screenpal.com/player/{lesson.VideoId}?ff=1&title=0&ahc=1&tl=1&bg=transparent";
        return Results.Ok(new { lesson.Id, EmbedUrl = embedUrl });
    }

    private static async Task<IResult> GetLessonPlaybackAsync(
        Guid lessonId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var lesson = await db.CourseLessons.AsNoTracking()
            .Where(x => x.Id == lessonId && x.IsPublished && x.Course.Status == "published" && x.ActiveVideoAssetId != null)
            .Select(x => new { x.Id, x.CourseId, SourceId = x.ActiveVideoAssetId!.Value })
            .SingleOrDefaultAsync(cancellationToken);
        if (lesson is null) return Results.NotFound();
        if (!await HasCourseAccessAsync(db, studentId.Value, lesson.CourseId, cancellationToken)) return Results.Forbid();
        return Results.Ok(new { lesson.Id, MasterPlaylistUrl = $"/api/v1/student/videos/{lesson.SourceId}/master.m3u8" });
    }

    private static async Task<IResult> GetMasterPlaylistAsync(
        Guid sourceAssetId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var source = await db.MediaAssets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == sourceAssetId && x.Kind == "source" && x.IsPublished && x.Status == "ready", cancellationToken);
        if (source is null) return Results.NotFound();
        if (!await HasAssetAccessAsync(db, studentId.Value, source, cancellationToken)) return Results.Forbid();
        var renditions = await db.MediaAssets.AsNoTracking()
            .Where(x => x.ParentAssetId == source.Id && x.Kind == "rendition" && x.Status == "ready")
            .OrderBy(x => x.RenditionHeight).ToListAsync(cancellationToken);
        if (renditions.Count != 4) return Results.Conflict(new { message = "لم تكتمل جميع جودات الفيديو." });
        var builder = new System.Text.StringBuilder("#EXTM3U\n#EXT-X-VERSION:3\n");
        foreach (var rendition in renditions)
        {
            var height = rendition.RenditionHeight!.Value;
            var width = (int)Math.Round(height * 16d / 9d);
            var bandwidth = height switch { 360 => 800000, 480 => 1200000, 720 => 2500000, _ => 5000000 };
            builder.Append("#EXT-X-STREAM-INF:BANDWIDTH=").Append(bandwidth)
                .Append(",RESOLUTION=").Append(width).Append('x').Append(height).Append('\n')
                .Append("/api/v1/student/videos/renditions/").Append(rendition.Id).Append(".m3u8\n");
        }
        return Results.Content(builder.ToString(), "application/vnd.apple.mpegurl");
    }

    private static async Task<IResult> GetRenditionPlaylistAsync(
        Guid renditionId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var rendition = await db.MediaAssets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == renditionId && x.Kind == "rendition" && x.Status == "ready", cancellationToken);
        if (rendition is null || rendition.ParentAssetId is null) return Results.NotFound();
        var source = await db.MediaAssets.AsNoTracking().SingleOrDefaultAsync(x => x.Id == rendition.ParentAssetId, cancellationToken);
        if (source is null || !await HasAssetAccessAsync(db, studentId.Value, source, cancellationToken)) return Results.Forbid();

        var lines = (rendition.ManifestText ?? string.Empty).Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (!line.StartsWith("__SEGMENT:", StringComparison.Ordinal) || !line.EndsWith("__", StringComparison.Ordinal)) continue;
            var idText = line[10..^2];
            if (Guid.TryParse(idText, out var segmentId))
                lines[index] = $"/api/v1/student/videos/segments/{segmentId}";
        }
        return Results.Content(string.Join('\n', lines), "application/vnd.apple.mpegurl");
    }

    private static async Task<IResult> GetSegmentAsync(
        Guid segmentId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var segment = await db.MediaAssets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == segmentId && x.Kind == "segment" && x.Status == "ready", cancellationToken);
        if (segment is null || segment.ParentAssetId is null) return Results.NotFound();
        var rendition = await db.MediaAssets.AsNoTracking().SingleOrDefaultAsync(x => x.Id == segment.ParentAssetId, cancellationToken);
        if (rendition?.ParentAssetId is null) return Results.NotFound();
        var source = await db.MediaAssets.AsNoTracking().SingleOrDefaultAsync(x => x.Id == rendition.ParentAssetId, cancellationToken);
        if (source is null || !await HasAssetAccessAsync(db, studentId.Value, source, cancellationToken)) return Results.Forbid();

        await using var output = new MemoryStream();
        var chunks = db.MediaChunks.AsNoTracking().Where(x => x.AssetId == segment.Id)
            .OrderBy(x => x.ChunkIndex).AsAsyncEnumerable();
        await foreach (var chunk in chunks.WithCancellation(cancellationToken))
            await output.WriteAsync(chunk.Data, cancellationToken);
        return Results.File(output.ToArray(), segment.ContentType, enableRangeProcessing: true);
    }

    private static Task<bool> HasAssetAccessAsync(
        AppDbContext db, Guid studentId, MediaAsset source, CancellationToken cancellationToken) =>
        db.CourseLessons.AnyAsync(l => l.Id == source.LessonId && l.ActiveVideoAssetId == source.Id &&
            l.IsPublished && l.Course.Status == "published" &&
            db.CourseEntitlements.Any(e => e.StudentId == studentId && e.CourseId == l.CourseId &&
                e.Status == "active" && e.StartsAt <= DateTimeOffset.UtcNow &&
                (e.EndsAt == null || e.EndsAt > DateTimeOffset.UtcNow)), cancellationToken);

    private static Task<bool> HasCourseAccessAsync(
        AppDbContext db, Guid studentId, Guid courseId, CancellationToken cancellationToken) =>
        db.CourseEntitlements.AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId &&
            e.Status == "active" && e.StartsAt <= DateTimeOffset.UtcNow &&
            (e.EndsAt == null || e.EndsAt > DateTimeOffset.UtcNow), cancellationToken);

    private static bool IsPostgresConcurrencyConflict(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgres &&
                postgres.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected or PostgresErrorCodes.UniqueViolation)
                return true;
        }
        return false;
    }


    private static Guid? GetUserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}

public sealed record CreateVideoUploadRequest(
    string FileName, string ContentType, long TotalBytes, string? Sha256, int ChunkSize = 0);

public sealed record ScreenPalVideoRequest(string? VideoId);
