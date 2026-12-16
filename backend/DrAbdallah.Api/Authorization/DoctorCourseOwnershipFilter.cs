using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DrAbdallah.Api.Authorization;

public sealed class DoctorCourseOwnershipFilter(AppDbContext db) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var principal = context.HttpContext.User;
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var doctorId))
            return Results.Unauthorized();

        var route = context.HttpContext.Request.RouteValues;
        Guid? courseId = null;

        if (TryRouteGuid(route, "courseId", out var directCourseId))
            courseId = directCourseId;
        else if (TryRouteGuid(route, "quizId", out var quizId))
            courseId = await db.Quizzes.AsNoTracking().Where(x => x.Id == quizId)
                .Select(x => (Guid?)x.CourseId).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        else if (TryRouteGuid(route, "assignmentId", out var assignmentId))
            courseId = await db.HomeworkAssignments.AsNoTracking().Where(x => x.Id == assignmentId)
                .Select(x => (Guid?)x.CourseId).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        else if (TryRouteGuid(route, "submissionId", out var submissionId))
            courseId = await db.HomeworkSubmissions.AsNoTracking().Where(x => x.Id == submissionId)
                .Select(x => (Guid?)x.Assignment.CourseId).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        else if (TryRouteGuid(route, "attemptId", out var attemptId))
            courseId = await db.QuizAttempts.AsNoTracking().Where(x => x.Id == attemptId)
                .Select(x => (Guid?)x.Quiz.CourseId).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        else if (TryRouteGuid(route, "lessonId", out var lessonId))
            courseId = await db.CourseLessons.AsNoTracking().Where(x => x.Id == lessonId)
                .Select(x => (Guid?)x.CourseId).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        else if (TryRouteGuid(route, "resourceId", out var resourceId))
            courseId = await db.LearningResources.AsNoTracking().Where(x => x.Id == resourceId)
                .Select(x => (Guid?)db.CourseLessons.Where(l => l.Id == x.LessonId)
                    .Select(l => l.CourseId).SingleOrDefault()).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        else if (TryRouteGuid(route, "assetId", out var assetId))
            courseId = await db.MediaAssets.AsNoTracking().Where(x => x.Id == assetId)
                .Select(x => (Guid?)db.CourseLessons.Where(l => l.Id == x.LessonId)
                    .Select(l => l.CourseId).SingleOrDefault()).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        else if (TryRouteGuid(route, "uploadId", out var uploadId))
            courseId = await db.VideoUploadSessions.AsNoTracking().Where(x => x.Id == uploadId)
                .Select(x => (Guid?)db.CourseLessons.Where(l => l.Id == x.LessonId)
                    .Select(l => l.CourseId).SingleOrDefault()).SingleOrDefaultAsync(context.HttpContext.RequestAborted);

        // Collection/create routes without a parent identifier apply their own owner-scoped query
        // or assign the current doctor as owner when creating a new course.
        if (courseId is null)
        {
            var hasResourceRoute = new[] { "courseId", "quizId", "assignmentId", "submissionId", "attemptId", "lessonId", "resourceId", "assetId", "uploadId" }
                .Any(key => route.ContainsKey(key));
            return hasResourceRoute ? Results.NotFound() : await next(context);
        }

        var ownsCourse = await db.Courses.AsNoTracking()
            .AnyAsync(x => x.Id == courseId.Value && x.OwnerDoctorId == doctorId,
                context.HttpContext.RequestAborted);
        return ownsCourse ? await next(context) : Results.Forbid();
    }

    private static bool TryRouteGuid(RouteValueDictionary route, string key, out Guid value) =>
        Guid.TryParse(route.TryGetValue(key, out var raw) ? raw?.ToString() : null, out value);
}
