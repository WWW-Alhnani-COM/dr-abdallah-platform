using System.ComponentModel.DataAnnotations;
using System.Net;
using DrAbdallah.Domain.Students;
using DrAbdallah.Infrastructure.Identity;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;

namespace DrAbdallah.Api.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/auth").WithTags("Authentication");

        group.MapPost("/register", RegisterAsync).RequireRateLimiting("auth");
        group.MapPost("/confirm-email", ConfirmEmailAsync).RequireRateLimiting("auth");
        group.MapPost("/login", LoginAsync).RequireRateLimiting("auth");
        group.MapPost("/logout", LogoutAsync).RequireAuthorization();
        group.MapGet("/me", GetCurrentUserAsync).RequireAuthorization();
        group.MapPost("/forgot-password", ForgotPasswordAsync).RequireRateLimiting("auth");
        group.MapPost("/reset-password", ResetPasswordAsync).RequireRateLimiting("auth");

        return endpoints;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        IAppEmailSender emailSender,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length < 3 ||
            request.FullName.Length > 180 ||
            !new EmailAddressAttribute().IsValid(request.Email) ||
            string.IsNullOrWhiteSpace(request.GradeCode))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["request"] = ["البيانات المدخلة غير مكتملة أو غير صحيحة."]
            });
        }

        var grade = await db.Grades.SingleOrDefaultAsync(
            item => item.Code == request.GradeCode && item.IsActive, cancellationToken);
        if (grade is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["gradeCode"] = ["الصف الدراسي المحدد غير متاح."]
            });
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            EmailConfirmed = false
        };

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            return Results.ValidationProblem(created.Errors
                .GroupBy(error => error.Code)
                .ToDictionary(grouping => grouping.Key, grouping => grouping.Select(error => error.Description).ToArray()));
        }

        db.StudentProfiles.Add(new StudentProfile
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            FullName = request.FullName.Trim(),
            GradeId = grade.Id
        });
        await db.SaveChangesAsync(cancellationToken);

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var frontendBaseUrl = configuration["Frontend:BaseUrl"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(frontendBaseUrl))
        {
            await userManager.DeleteAsync(user);
            return Results.Problem(
                title: "إعدادات البريد غير مكتملة",
                detail: "لم يتم إعداد رابط واجهة المنصة لإرسال رسالة التحقق.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var confirmationUrl = $"{frontendBaseUrl}/auth/confirm-email?userId={user.Id}&token={Uri.EscapeDataString(token)}";
        var safeName = WebUtility.HtmlEncode(request.FullName.Trim());
        var safeUrl = WebUtility.HtmlEncode(confirmationUrl);
        try
        {
            await emailSender.SendAsync(
                user.Email!,
                "تأكيد البريد الإلكتروني - Dr Abdallah",
                $"<p>مرحباً {safeName}،</p><p>لتفعيل حسابك، اضغط الرابط التالي:</p><p><a href=\"{safeUrl}\">تأكيد البريد الإلكتروني</a></p>",
                cancellationToken);
        }
        catch
        {
            await userManager.DeleteAsync(user);
            return Results.Problem(
                title: "تعذر إرسال رسالة التحقق",
                detail: "لم يتم إنشاء الحساب. حاول لاحقاً أو تواصل مع الدعم.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        return Results.Accepted(value: new { message = "تم إنشاء الحساب. تحقق من بريدك الإلكتروني لتفعيله." });
    }

    private static async Task<IResult> ConfirmEmailAsync(
        ConfirmEmailRequest request,
        UserManager<ApplicationUser> userManager)
    {
        var user = await userManager.FindByIdAsync(request.UserId);
        if (user is null)
            return Results.BadRequest(new { message = "رابط التحقق غير صالح أو منتهي الصلاحية." });

        var result = await userManager.ConfirmEmailAsync(user, request.Token);
        return result.Succeeded
            ? Results.Ok(new { message = "تم تفعيل بريدك الإلكتروني بنجاح." })
            : Results.BadRequest(new { message = "رابط التحقق غير صالح أو منتهي الصلاحية." });
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        SignInManager<ApplicationUser> signInManager)
    {
        var result = await signInManager.PasswordSignInAsync(
            request.Email.Trim(), request.Password, request.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
            return Results.Ok(new { message = "تم تسجيل الدخول بنجاح." });
        if (result.IsLockedOut)
            return Results.Problem(title: "تم إيقاف المحاولات مؤقتاً", statusCode: StatusCodes.Status423Locked);
        if (result.IsNotAllowed)
            return Results.Problem(title: "يجب تأكيد البريد الإلكتروني قبل تسجيل الدخول.", statusCode: StatusCodes.Status403Forbidden);

        return Results.Unauthorized();
    }

    private static async Task<IResult> LogoutAsync(SignInManager<ApplicationUser> signInManager)
    {
        await signInManager.SignOutAsync();
        return Results.Ok(new { message = "تم تسجيل الخروج." });
    }

    private static async Task<IResult> GetCurrentUserAsync(
        System.Security.Claims.ClaimsPrincipal principal,
        UserManager<ApplicationUser> userManager,
        AppDbContext db)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
            return Results.Unauthorized();

        var profile = await db.StudentProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == user.Id);

        return Results.Ok(new
        {
            id = user.Id,
            email = user.Email,
            emailConfirmed = user.EmailConfirmed,
            fullName = profile?.FullName,
            gradeId = profile?.GradeId
        });
    }

    private static async Task<IResult> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        UserManager<ApplicationUser> userManager,
        IAppEmailSender emailSender,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var genericResponse = Results.Ok(new
        {
            message = "إذا كان البريد مسجلاً ومفعلاً، فستصلك تعليمات إعادة تعيين كلمة المرور."
        });

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.EmailConfirmed)
            return genericResponse;

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var frontendBaseUrl = configuration["Frontend:BaseUrl"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(frontendBaseUrl))
            return genericResponse;

        var resetUrl = $"{frontendBaseUrl}/auth/reset-password?userId={user.Id}&token={Uri.EscapeDataString(token)}";
        var safeUrl = WebUtility.HtmlEncode(resetUrl);
        try
        {
            await emailSender.SendAsync(
                user.Email!,
                "إعادة تعيين كلمة المرور - Dr Abdallah",
                $"<p>لتعيين كلمة مرور جديدة، اضغط الرابط التالي:</p><p><a href=\"{safeUrl}\">إعادة تعيين كلمة المرور</a></p>",
                cancellationToken);
        }
        catch
        {
            // Keep the response identical to avoid disclosing account existence.
        }

        return genericResponse;
    }

    private static async Task<IResult> ResetPasswordAsync(
        ResetPasswordRequest request,
        UserManager<ApplicationUser> userManager)
    {
        var user = await userManager.FindByIdAsync(request.UserId);
        if (user is null)
            return Results.BadRequest(new { message = "رابط إعادة التعيين غير صالح أو منتهي الصلاحية." });

        var result = await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        return result.Succeeded
            ? Results.Ok(new { message = "تم تغيير كلمة المرور بنجاح." })
            : Results.ValidationProblem(result.Errors
                .GroupBy(error => error.Code)
                .ToDictionary(grouping => grouping.Key, grouping => grouping.Select(error => error.Description).ToArray()));
    }
}

public sealed record RegisterRequest(string FullName, string Email, string Password, string GradeCode);
public sealed record ConfirmEmailRequest(string UserId, string Token);
public sealed record LoginRequest(string Email, string Password, bool RememberMe = true);
public sealed record ForgotPasswordRequest(string Email);
public sealed record ResetPasswordRequest(string UserId, string Token, string NewPassword);
