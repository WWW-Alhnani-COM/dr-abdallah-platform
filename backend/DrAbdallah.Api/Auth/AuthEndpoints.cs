using System.ComponentModel.DataAnnotations;
using System.Net;
using DrAbdallah.Domain.Students;
using DrAbdallah.Infrastructure.Identity;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.DependencyInjection;

namespace DrAbdallah.Api.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/auth").WithTags("Authentication");
        group.AddEndpointFilter(async (context, next) =>
        {
            if (HttpMethods.IsPost(context.HttpContext.Request.Method))
            {
                try
                {
                    var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
                    await antiforgery.ValidateRequestAsync(context.HttpContext);
                }
                catch (AntiforgeryValidationException)
                {
                    return Results.BadRequest(new { message = "تعذر التحقق الأمني من الطلب. حدّث الصفحة وحاول مجدداً." });
                }
            }

            return await next(context);
        });

        group.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new { requestToken = tokens.RequestToken });
        });
        group.MapGet("/google", StartGoogleSignIn);
        group.MapGet("/google/callback", CompleteGoogleCallback);
        group.MapPost("/google/complete", CompleteGoogleRegistration).RequireRateLimiting("auth");
        group.MapPost("/register", RegisterAsync).RequireRateLimiting("auth");
        group.MapPost("/confirm-email", ConfirmEmailAsync).RequireRateLimiting("auth");
        group.MapPost("/login", LoginAsync).RequireRateLimiting("auth");
        group.MapPost("/logout", LogoutAsync).RequireAuthorization();
        group.MapGet("/me", GetCurrentUserAsync).RequireAuthorization();
        group.MapPost("/forgot-password", ForgotPasswordAsync).RequireRateLimiting("auth");
        group.MapPost("/reset-password", ResetPasswordAsync).RequireRateLimiting("auth");

        return endpoints;
    }

    private static IResult StartGoogleSignIn(
        SignInManager<ApplicationUser> signInManager,
        IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientId"]) ||
            string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientSecret"]))
        {
            return Results.Problem(
                title: "تسجيل الدخول باستخدام Google غير مهيأ بعد.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var properties = signInManager.ConfigureExternalAuthenticationProperties(
            "Google", "/api/v1/auth/google/callback");
        return Results.Challenge(properties, ["Google"]);
    }

    private static async Task<IResult> CompleteGoogleCallback(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        HttpContext httpContext)
    {
        var frontendBaseUrl = configuration["Frontend:BaseUrl"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(frontendBaseUrl))
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable);

        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
            return Results.Redirect($"{frontendBaseUrl}/auth/login?google=failed");

        var existingLogin = await signInManager.ExternalLoginSignInAsync(
            info.LoginProvider, info.ProviderKey, isPersistent: true, bypassTwoFactor: true);
        if (existingLogin.Succeeded)
            return Results.Redirect($"{frontendBaseUrl}/");

        var email = info.Principal.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        var emailVerified = info.Principal.FindFirst("email_verified")?.Value;
        if (string.IsNullOrWhiteSpace(email) || !string.Equals(emailVerified, "true", StringComparison.OrdinalIgnoreCase))
        {
            await httpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            return Results.Redirect($"{frontendBaseUrl}/auth/login?google=email-unverified");
        }

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
            return Results.Redirect($"{frontendBaseUrl}/auth/login?google=account-exists");

        return Results.Redirect($"{frontendBaseUrl}/auth/complete-google-registration");
    }

    private static async Task<IResult> CompleteGoogleRegistration(
        CompleteGoogleRegistrationRequest request,
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        AppDbContext db,
        HttpContext httpContext)
    {
        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
            return Results.Unauthorized();

        var email = info.Principal.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        var name = info.Principal.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
        var emailVerified = info.Principal.FindFirst("email_verified")?.Value;
        if (string.IsNullOrWhiteSpace(email) ||
            !string.Equals(emailVerified, "true", StringComparison.OrdinalIgnoreCase))
            return Results.BadRequest(new { message = "تعذر التحقق من البريد الإلكتروني لدى Google." });

        var grade = await db.Grades.SingleOrDefaultAsync(
            item => item.Code == request.GradeCode && item.IsActive);
        if (grade is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["gradeCode"] = ["الصف الدراسي المحدد غير متاح."] });

        if (await userManager.FindByEmailAsync(email) is not null)
            return Results.Conflict(new { message = "يوجد حساب بهذا البريد. سجّل الدخول بالبريد وكلمة المرور أولاً." });

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };
        var created = await userManager.CreateAsync(user);
        if (!created.Succeeded)
            return Results.ValidationProblem(created.Errors.GroupBy(error => error.Code)
                .ToDictionary(grouping => grouping.Key, grouping => grouping.Select(error => error.Description).ToArray()));

        var studentRole = await roleManager.FindByNameAsync("Student");
        if (studentRole is null || !(await userManager.AddToRoleAsync(user, "Student")).Succeeded)
        {
            await userManager.DeleteAsync(user);
            return Results.Problem(title: "دور الطالب غير مهيأ في قاعدة البيانات.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var linked = await userManager.AddLoginAsync(user, info);
        if (!linked.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return Results.Problem(title: "تعذر ربط حساب Google.", statusCode: StatusCodes.Status400BadRequest);
        }

        db.StudentProfiles.Add(new StudentProfile
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            GradeId = grade.Id,
            FullName = string.IsNullOrWhiteSpace(name) ? email : name
        });
        await db.SaveChangesAsync();
        await signInManager.SignInAsync(user, isPersistent: true);
        await httpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        return Results.Ok(new { message = "تم إنشاء الحساب وتسجيل الدخول باستخدام Google." });
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        AppDbContext db,
        IAppEmailSender emailSender,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var fullName = request.FullName?.Trim();
        var email = request.Email?.Trim();
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length < 3 || fullName.Length > 180 ||
            string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email) ||
            string.IsNullOrWhiteSpace(request.Password) || string.IsNullOrWhiteSpace(request.GradeCode))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["request"] = ["البيانات المدخلة غير مكتملة أو غير صحيحة."]
            });
        }

        var frontendBaseUrl = configuration["Frontend:BaseUrl"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(frontendBaseUrl))
        {
            return Results.Problem(
                title: "إعدادات المنصة غير مكتملة",
                detail: "لم يتم إعداد رابط واجهة المنصة لإرسال رسالة التحقق.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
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

        // Recover only an unconfirmed Student account created by an earlier interrupted signup.
        // The original password is required before a new confirmation message can be issued.
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null &&
            (existingUser.EmailConfirmed ||
             !await userManager.IsInRoleAsync(existingUser, "Student") ||
             !await userManager.CheckPasswordAsync(existingUser, request.Password)))
        {
            return Results.Conflict(new
            {
                message = "يوجد حساب بهذا البريد أو لا يمكن إكمال التسجيل. سجّل الدخول أو استخدم استعادة كلمة المرور."
            });
        }

        ApplicationUser user;
        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            if (existingUser is not null)
            {
                user = existingUser;
            }
            else
            {
                user = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = email,
                    Email = email,
                    EmailConfirmed = false
                };

                var created = await userManager.CreateAsync(user, request.Password);
                if (!created.Succeeded)
                {
                    return Results.ValidationProblem(created.Errors
                        .GroupBy(error => error.Code)
                        .ToDictionary(
                            grouping => grouping.Key,
                            grouping => grouping.Select(error => error.Description).ToArray()));
                }

                var roleResult = await userManager.AddToRoleAsync(user, "Student");
                if (!roleResult.Succeeded)
                {
                    return Results.Problem(
                        title: "تعذر إعداد حساب الطالب",
                        detail: "دور الطالب غير مهيأ في قاعدة البيانات.",
                        statusCode: StatusCodes.Status503ServiceUnavailable);
                }
            }

            var profile = await db.StudentProfiles.SingleOrDefaultAsync(
                item => item.UserId == user.Id, cancellationToken);
            if (profile is null)
            {
                db.StudentProfiles.Add(new StudentProfile
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    FullName = fullName,
                    GradeId = grade.Id
                });
                await db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var confirmationUrl =
            $"{frontendBaseUrl}/auth/confirm-email?userId={user.Id}&token={Uri.EscapeDataString(token)}";
        var safeName = WebUtility.HtmlEncode(fullName);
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
            // Keep the pending account so the student can retry with the same email/password.
            return Results.Problem(
                title: "تعذر إرسال رسالة التحقق",
                detail: "تم حفظ الحساب لكنه لم يُفعّل بعد. أعد محاولة التسجيل بالبريد وكلمة المرور نفسيهما لإعادة إرسال رسالة التحقق.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        return Results.Accepted(value: new
        {
            message = "تم إنشاء الحساب. تحقق من بريدك الإلكتروني لتفعيله."
        });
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
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["credentials"] = ["أدخل البريد الإلكتروني وكلمة المرور."]
            });
        }

        var result = await signInManager.PasswordSignInAsync(
            request.Email.Trim(), request.Password, request.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
            return Results.Ok(new { message = "تم تسجيل الدخول بنجاح." });
        if (result.IsLockedOut)
            return Results.Problem(title: "تم إيقاف المحاولات مؤقتاً", statusCode: StatusCodes.Status423Locked);
        if (result.IsNotAllowed)
            return Results.Problem(title: "يجب تأكيد البريد الإلكتروني قبل تسجيل الدخول.", statusCode: StatusCodes.Status403Forbidden);

        return Results.Problem(
            title: "البريد الإلكتروني أو كلمة المرور غير صحيحة.",
            statusCode: StatusCodes.Status401Unauthorized);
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

public sealed record CompleteGoogleRegistrationRequest(string GradeCode);
public sealed record RegisterRequest(string FullName, string Email, string Password, string GradeCode);
public sealed record ConfirmEmailRequest(string UserId, string Token);
public sealed record LoginRequest(string Email, string Password, bool RememberMe = true);
public sealed record ForgotPasswordRequest(string Email);
public sealed record ResetPasswordRequest(string UserId, string Token, string NewPassword);
