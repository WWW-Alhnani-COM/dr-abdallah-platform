using System.Security.Claims;
using System.Security.Cryptography;
using DrAbdallah.Domain.Auditing;
using DrAbdallah.Api.Authorization;
using DrAbdallah.Domain.Media;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DrAbdallah.Api.Media;

public static class ResourceEndpoints
{
    private const int StorageChunkBytes = 1024 * 1024;

    public static IEndpointRouteBuilder MapResourceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var doctor = endpoints.MapGroup("/api/v1/admin")
            .WithTags("Learning resources")
            .RequireAuthorization(policy => policy.RequireRole("Doctor"))
            .AddEndpointFilter<DoctorCourseOwnershipFilter>();
        doctor.MapGet("/lessons/{lessonId:guid}/resources", GetDoctorResourcesAsync);
        doctor.MapPost("/lessons/{lessonId:guid}/resources", CreateResourceAsync);
        doctor.MapPut("/resources/{resourceId:guid}/content", UploadResourceContentAsync);
        doctor.MapPost("/resources/{resourceId:guid}/publish", PublishResourceAsync);
        doctor.MapPost("/resources/{resourceId:guid}/archive", ArchiveResourceAsync);

        var student = endpoints.MapGroup("/api/v1/student")
            .WithTags("Protected learning resources")
            .RequireAuthorization(policy => policy.RequireRole("Student"));
        student.MapGet("/lessons/{lessonId:guid}/resources", GetStudentResourcesAsync);
        student.MapGet("/resources/{resourceId:guid}/content", GetStudentResourceContentAsync);
        return endpoints;
    }

    private static async Task<IResult> GetDoctorResourcesAsync(
        Guid lessonId, AppDbContext db, CancellationToken cancellationToken)
    {
        var exists = await db.CourseLessons.AnyAsync(x => x.Id == lessonId, cancellationToken);
        if (!exists) return Results.NotFound();
        var resources = await db.LearningResources.AsNoTracking()
            .Where(x => x.LessonId == lessonId)
            .OrderBy(x => x.SortOrder)
            .Select(x => new
            {
                x.Id, x.TitleAr, x.TitleEn, x.DescriptionAr, x.DescriptionEn,
                x.SortOrder, x.IsPublished, x.AssetId, x.CreatedAt, x.UpdatedAt,
                AssetStatus = db.MediaAssets.Where(a => a.Id == x.AssetId).Select(a => a.Status).FirstOrDefault(),
                Version = db.MediaAssets.Where(a => a.Id == x.AssetId).Select(a => (int?)a.Version).FirstOrDefault()
            }).ToListAsync(cancellationToken);
        return Results.Ok(resources);
    }

    private static async Task<IResult> CreateResourceAsync(
        Guid lessonId, ResourceWriteRequest request, ClaimsPrincipal principal,
        AppDbContext db, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TitleAr) || string.IsNullOrWhiteSpace(request.TitleEn))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["title"] = ["عنوان المورد مطلوب باللغتين."] });
        if (!await db.CourseLessons.AnyAsync(x => x.Id == lessonId, cancellationToken)) return Results.NotFound();
        var resource = new LearningResource
        {
            Id = Guid.NewGuid(), LessonId = lessonId,
            TitleAr = request.TitleAr.Trim(), TitleEn = request.TitleEn.Trim(),
            DescriptionAr = request.DescriptionAr, DescriptionEn = request.DescriptionEn,
            SortOrder = Math.Max(0, request.SortOrder)
        };
        db.LearningResources.Add(resource);
        db.AuditEvents.Add(NewAudit(principal, "resource.created", "learning_resource", resource.Id));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/v1/admin/resources/{resource.Id}",
            new { resource.Id, resource.TitleAr, resource.TitleEn, resource.IsPublished, resource.AssetId });
    }

    private static async Task<IResult> UploadResourceContentAsync(
        Guid resourceId, HttpRequest request, ClaimsPrincipal principal,
        AppDbContext db, IConfiguration configuration, CancellationToken cancellationToken)
    {
        var resource = await db.LearningResources.SingleOrDefaultAsync(x => x.Id == resourceId, cancellationToken);
        if (resource is null) return Results.NotFound();
        if (request.ContentType?.Split(';')[0].Trim().ToLowerInvariant() != "application/pdf")
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["contentType"] = ["يجب رفع ملف PDF صالحاً."] });

        var maximumBytes = configuration.GetValue<long>("Storage:MaxLearningResourceBytes", 50L * 1024 * 1024);
        if (request.ContentLength is null or <= 0 || request.ContentLength > maximumBytes)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = [$"حجم الملف يجب ألا يتجاوز {maximumBytes} بايت."] });

        var doctorId = GetUserId(principal);
        if (doctorId is null) return Results.Unauthorized();
        var previousAssetId = resource.AssetId;
        var previousVersion = resource.AssetId is Guid previousId
            ? await db.MediaAssets.Where(x => x.Id == previousId).Select(x => (int?)x.Version).SingleOrDefaultAsync(cancellationToken)
            : null;
        var asset = new MediaAsset
        {
            Id = Guid.NewGuid(), LessonId = resource.LessonId, Version = (previousVersion ?? 0) + 1,
            Kind = "resource", FileName = $"resource-{resource.Id:N}.pdf",
            ContentType = "application/pdf", Status = "uploading"
        };
        db.MediaAssets.Add(asset);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[StorageChunkBytes];
            long totalBytes = 0;
            var chunkIndex = 0;
            var firstChunk = true;
            while (true)
            {
                var read = await request.Body.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                if (read == 0) break;
                var data = buffer.AsSpan(0, read).ToArray();
                if (firstChunk)
                {
                    firstChunk = false;
                    if (data.Length < 5 || data[0] != 0x25 || data[1] != 0x50 || data[2] != 0x44 || data[3] != 0x46 || data[4] != 0x2D)
                        throw new InvalidDataException("محتوى الملف لا يحمل ترويسة PDF صحيحة.");
                }

                totalBytes += read;
                if (totalBytes > maximumBytes) throw new InvalidDataException("تجاوز الملف حد التخزين المسموح.");
                hash.AppendData(data);
                db.MediaChunks.Add(new MediaChunk
                {
                    Id = Guid.NewGuid(), AssetId = asset.Id, ChunkIndex = chunkIndex++,
                    Data = data, ByteLength = read,
                    Sha256 = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant()
                });
                await db.SaveChangesAsync(cancellationToken);
            }

            if (totalBytes != request.ContentLength)
                throw new InvalidDataException("حجم الملف المستلم لا يطابق Content-Length.");

            asset.ByteLength = totalBytes;
            asset.Sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            asset.Status = "ready";
            resource.AssetId = asset.Id;
            resource.UpdatedAt = DateTimeOffset.UtcNow;
            db.AuditEvents.Add(NewAudit(principal, "resource.content.uploaded", "learning_resource", resource.Id));
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(new { ResourceId = resource.Id, AssetId = asset.Id, asset.Version, asset.ByteLength, asset.Sha256, asset.Status });
        }
        catch (InvalidDataException exception)
        {
            resource.AssetId = previousAssetId;
            await db.MediaChunks.Where(x => x.AssetId == asset.Id).ExecuteDeleteAsync(CancellationToken.None);
            db.MediaAssets.Remove(asset);
            await db.SaveChangesAsync(CancellationToken.None);
            return Results.BadRequest(new { message = exception.Message });
        }
        catch
        {
            resource.AssetId = previousAssetId;
            await db.MediaChunks.Where(x => x.AssetId == asset.Id).ExecuteDeleteAsync(CancellationToken.None);
            db.MediaAssets.Remove(asset);
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }

    private static async Task<IResult> PublishResourceAsync(
        Guid resourceId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var resource = await db.LearningResources.SingleOrDefaultAsync(x => x.Id == resourceId, cancellationToken);
        if (resource is null) return Results.NotFound();
        if (resource.AssetId is not Guid assetId ||
            !await db.MediaAssets.AnyAsync(x => x.Id == assetId && x.Kind == "resource" && x.Status == "ready", cancellationToken))
            return Results.Conflict(new { message = "ارفع ملف PDF صالحاً قبل نشر المورد." });
        resource.IsPublished = true;
        resource.UpdatedAt = DateTimeOffset.UtcNow;
        db.AuditEvents.Add(NewAudit(principal, "resource.published", "learning_resource", resource.Id));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { resource.Id, resource.IsPublished });
    }

    private static async Task<IResult> ArchiveResourceAsync(
        Guid resourceId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var resource = await db.LearningResources.SingleOrDefaultAsync(x => x.Id == resourceId, cancellationToken);
        if (resource is null) return Results.NotFound();
        resource.IsPublished = false;
        resource.UpdatedAt = DateTimeOffset.UtcNow;
        db.AuditEvents.Add(NewAudit(principal, "resource.archived", "learning_resource", resource.Id));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { resource.Id, resource.IsPublished });
    }

    private static async Task<IResult> GetStudentResourcesAsync(
        Guid lessonId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var courseId = await db.CourseLessons.AsNoTracking()
            .Where(x => x.Id == lessonId && x.IsPublished && x.Course.Status == "published")
            .Select(x => (Guid?)x.CourseId).SingleOrDefaultAsync(cancellationToken);
        if (courseId is null) return Results.NotFound();
        if (!await HasCourseAccessAsync(db, studentId.Value, courseId.Value, cancellationToken)) return Results.Forbid();

        var resources = await db.LearningResources.AsNoTracking()
            .Where(x => x.LessonId == lessonId && x.IsPublished && x.AssetId != null)
            .OrderBy(x => x.SortOrder)
            .Select(x => new { x.Id, x.TitleAr, x.TitleEn, x.DescriptionAr, x.DescriptionEn, x.SortOrder })
            .ToListAsync(cancellationToken);
        return Results.Ok(resources);
    }

    private static async Task<IResult> GetStudentResourceContentAsync(
        Guid resourceId, ClaimsPrincipal principal, AppDbContext db, HttpResponse response, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var resource = await db.LearningResources.AsNoTracking()
            .Where(x => x.Id == resourceId && x.IsPublished && x.AssetId != null &&
                db.CourseLessons.Any(l => l.Id == x.LessonId && l.IsPublished && l.Course.Status == "published"))
            .Select(x => new { x.Id, CourseId = db.CourseLessons.Where(l => l.Id == x.LessonId).Select(l => l.CourseId).First(), AssetId = x.AssetId!.Value })
            .SingleOrDefaultAsync(cancellationToken);
        if (resource is null) return Results.NotFound();
        if (!await HasCourseAccessAsync(db, studentId.Value, resource.CourseId, cancellationToken)) return Results.Forbid();

        var asset = await db.MediaAssets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == resource.AssetId && x.Kind == "resource" && x.Status == "ready", cancellationToken);
        if (asset is null) return Results.NotFound();
        await using var output = new MemoryStream(checked((int)Math.Min(asset.ByteLength, int.MaxValue)));
        var chunks = db.MediaChunks.AsNoTracking().Where(x => x.AssetId == asset.Id)
            .OrderBy(x => x.ChunkIndex).AsAsyncEnumerable();
        await foreach (var chunk in chunks.WithCancellation(cancellationToken))
        {
            var chunkHash = Convert.ToHexString(SHA256.HashData(chunk.Data)).ToLowerInvariant();
            if (!string.Equals(chunkHash, chunk.Sha256, StringComparison.Ordinal))
                return Results.Problem("فشل التحقق من سلامة ملف المورد.", statusCode: 500);
            await output.WriteAsync(chunk.Data, cancellationToken);
        }
        if (output.Length != asset.ByteLength) return Results.Problem("ملف المورد غير مكتمل.", statusCode: 500);
        response.Headers.CacheControl = "private, no-store";
        response.Headers["X-Content-Type-Options"] = "nosniff";
        return Results.File(output.ToArray(), "application/pdf", enableRangeProcessing: true);
    }

    private static Task<bool> HasCourseAccessAsync(
        AppDbContext db, Guid studentId, Guid courseId, CancellationToken cancellationToken) =>
        db.CourseEntitlements.AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId &&
            e.Status == "active" && e.StartsAt <= DateTimeOffset.UtcNow &&
            (e.EndsAt == null || e.EndsAt > DateTimeOffset.UtcNow), cancellationToken);

    private static Guid? GetUserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static AuditEvent NewAudit(ClaimsPrincipal principal, string action, string entityType, Guid entityId) =>
        new()
        {
            Id = Guid.NewGuid(), ActorUserId = GetUserId(principal),
            Action = action, EntityType = entityType, EntityId = entityId
        };
}

public sealed record ResourceWriteRequest(
    string TitleAr, string TitleEn, string? DescriptionAr, string? DescriptionEn, int SortOrder);
