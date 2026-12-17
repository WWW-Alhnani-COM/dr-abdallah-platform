using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DrAbdallah.Domain.Identity;
using DrAbdallah.Domain.Students;
using DrAbdallah.Infrastructure.Identity;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace DrAbdallah.Api.Accounts;

public static class AccountEndpoints
{
    private const string SessionClaim = "dr_session_id";
    private const long AvatarLimit = 3 * 1024 * 1024;

    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/account").WithTags("Account profile, sessions and preferences")
            .RequireAuthorization();
        group.AddEndpointFilter(async (context, next) =>
        {
            if (HttpMethods.IsPost(context.HttpContext.Request.Method) ||
                HttpMethods.IsPut(context.HttpContext.Request.Method) ||
                HttpMethods.IsDelete(context.HttpContext.Request.Method))
            {
                try
                {
                    await context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>()
                        .ValidateRequestAsync(context.HttpContext);
                }
                catch (AntiforgeryValidationException)
                {
                    return Results.BadRequest(new { message = "تعذر التحقق الأمني من الطلب. حدّث الصفحة وحاول مجدداً." });
                }
            }
            return await next(context);
        });

        group.MapGet("/profile", GetProfileAsync);
        group.MapPut("/profile", UpdateProfileAsync);
        group.MapGet("/avatar", GetAvatarAsync);
        group.MapPut("/avatar", UploadAvatarAsync);
        group.MapDelete("/avatar", DeleteAvatarAsync);
        group.MapPost("/email-change", RequestEmailChangeAsync).RequireRateLimiting("auth");
        group.MapGet("/sessions", ListSessionsAsync);
        group.MapDelete("/sessions/others", RevokeOtherSessionsAsync);
        group.MapDelete("/sessions/{sessionId:guid}", RevokeSessionAsync);
        group.MapPut("/language", UpdateLanguageAsync);
        app.MapPost("/api/v1/account/email-change/verify", VerifyEmailChangeAsync)
            .WithTags("Account profile, sessions and preferences")
            .RequireRateLimiting("auth")
            .AddEndpointFilter(async (context, next) =>
            {
                try
                {
                    await context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>()
                        .ValidateRequestAsync(context.HttpContext);
                }
                catch (AntiforgeryValidationException)
                {
                    return Results.BadRequest(new { message = "تعذر التحقق الأمني من الطلب." });
                }
                return await next(context);
            });
        return app;
    }

    public static async Task OnSigningInAsync(CookieSigningInContext context)
    {
        var userIdText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return;
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var now = DateTimeOffset.UtcNow;
        var sessionId = Guid.NewGuid();
        db.UserSessions.Add(new UserSession
        {
            Id = sessionId, UserId = userId,
            SessionKeyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sessionId.ToString("D")))),
            DeviceLabel = GetDeviceLabel(context.HttpContext.Request.Headers["User-Agent"].ToString()),
            UserAgent = Limit(context.HttpContext.Request.Headers.UserAgent.ToString(), 500),
            CreatedAt = now, LastActivityAt = now, ExpiresAt = now.AddDays(30)
        });
        await db.SaveChangesAsync(context.HttpContext.RequestAborted);
        var identity = context.Principal?.Identities.FirstOrDefault(x => x.IsAuthenticated);
        identity?.AddClaim(new Claim(SessionClaim, sessionId.ToString("D")));
    }

    public static async Task OnValidatePrincipalAsync(CookieValidatePrincipalContext context)
    {
        var idText = context.Principal?.FindFirstValue(SessionClaim);
        var userIdText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idText, out var sessionId) || !Guid.TryParse(userIdText, out var userId))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var session = await db.UserSessions.SingleOrDefaultAsync(x => x.Id == sessionId && x.UserId == userId,
            context.HttpContext.RequestAborted);
        var now = DateTimeOffset.UtcNow;
        if (session is null || session.RevokedAt is not null || session.ExpiresAt <= now)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            return;
        }

        if (session.LastActivityAt < now.AddMinutes(-5))
        {
            session.LastActivityAt = now;
            session.ExpiresAt = now.AddDays(30);
            await db.SaveChangesAsync(context.HttpContext.RequestAborted);
        }
    }

    public static async Task OnSigningOutAsync(CookieSigningOutContext context)
    {
        var idText = context.HttpContext.User.FindFirstValue(SessionClaim);
        if (!Guid.TryParse(idText, out var sessionId)) return;
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var session = await db.UserSessions.SingleOrDefaultAsync(x => x.Id == sessionId);
        if (session is not null && session.RevokedAt is null)
        {
            session.RevokedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(context.HttpContext.RequestAborted);
        }
    }

    private static async Task<IResult> GetProfileAsync(ClaimsPrincipal principal, AppDbContext db,
        UserManager<ApplicationUser> users, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var profile = await db.StudentProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
        return Results.Ok(new
        {
            fullName = profile?.FullName ?? user.FullName ?? string.Empty,
            phone = profile?.Phone ?? user.PhoneNumber,
            birthDate = (profile?.BirthDate ?? user.BirthDate)?.ToString("yyyy-MM-dd"),
            governorate = profile?.Governorate ?? user.Governorate,
            gradeId = profile?.GradeId,
            language = user.LanguageCode,
            email = user.Email, user.EmailConfirmed,
            hasAvatar = await db.ProfileAvatars.AnyAsync(x => x.UserId == user.Id, ct)
        });
    }

    private static async Task<IResult> UpdateProfileAsync(ProfileUpdateRequest request, ClaimsPrincipal principal,
        AppDbContext db, UserManager<ApplicationUser> users, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var fullName = request.FullName?.Trim();
        var phone = request.Phone?.Trim();
        var governorate = request.Governorate?.Trim();
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length is < 3 or > 180)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["fullName"] = ["الاسم يجب أن يكون بين 3 و180 حرفاً."] });
        if (phone?.Length > 32 || (phone is not null && phone.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(phone, @"^\+?[0-9 ()-]{7,32}$")))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["phone"] = ["رقم الهاتف غير صالح."] });
        if (governorate?.Length > 120)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["governorate"] = ["اسم المحافظة طويل جداً."] });
        DateOnly? birthDate = null;
        if (!string.IsNullOrWhiteSpace(request.BirthDate))
        {
            if (!DateOnly.TryParseExact(request.BirthDate, "yyyy-MM-dd", out var parsed) ||
                parsed >= DateOnly.FromDateTime(DateTime.UtcNow) || parsed < new DateOnly(1900, 1, 1))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["birthDate"] = ["تاريخ الميلاد غير صالح."] });
            birthDate = parsed;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        user.FullName = fullName;
        var normalizedPhone = string.IsNullOrWhiteSpace(phone) ? null : phone;
        if (!string.Equals(user.PhoneNumber, normalizedPhone, StringComparison.Ordinal))
            user.PhoneNumberConfirmed = false;
        user.PhoneNumber = normalizedPhone;
        user.BirthDate = birthDate;
        user.Governorate = string.IsNullOrWhiteSpace(governorate) ? null : governorate;
        var updated = await users.UpdateAsync(user);
        if (!updated.Succeeded)
            return Results.Problem(title: "تعذر حفظ بيانات الحساب.", statusCode: 500);

        var profile = await db.StudentProfiles.SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
        if (profile is not null)
        {
            profile.FullName = fullName;
            profile.Phone = user.PhoneNumber;
            profile.BirthDate = birthDate;
            profile.Governorate = user.Governorate;
            profile.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return Results.Ok(new { fullName, phone = user.PhoneNumber, birthDate = birthDate?.ToString("yyyy-MM-dd"), governorate = user.Governorate });
    }

    private static async Task<IResult> UploadAvatarAsync(HttpRequest request, ClaimsPrincipal principal,
        AppDbContext db, UserManager<ApplicationUser> users, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        if (!request.HasFormContentType) return Results.BadRequest(new { message = "يجب إرسال صورة بصيغة multipart/form-data." });
        var form = await request.ReadFormAsync(ct);
        var file = form.Files.GetFile("file");
        if (file is null || file.Length is <= 0 or > AvatarLimit)
            return Results.BadRequest(new { message = "اختر صورة لا يتجاوز حجمها 3 ميجابايت." });

        try
        {
            await using var input = file.OpenReadStream();
            using var codec = SKCodec.Create(input);
            if (codec is null)
                return Results.BadRequest(new { message = "محتوى الملف ليس صورة صالحة." });

            if (codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
                return Results.BadRequest(new { message = "الصيغ المدعومة هي JPEG وPNG وWebP فقط." });

            var imageInfo = codec.Info;
            if (imageInfo.Width < 32 || imageInfo.Height < 32 || imageInfo.Width > 8000 || imageInfo.Height > 8000 ||
                (long)imageInfo.Width * imageInfo.Height > 16_000_000)
                return Results.BadRequest(new { message = "أبعاد الصورة غير مقبولة." });

            using var image = SKBitmap.Decode(codec);
            if (image is null)
                return Results.BadRequest(new { message = "تعذر قراءة الصورة؛ اختر ملفاً سليماً." });

            var scale = Math.Min(512d / image.Width, 512d / image.Height);
            var targetWidth = Math.Max(1, (int)Math.Round(image.Width * scale));
            var targetHeight = Math.Max(1, (int)Math.Round(image.Height * scale));
            using var resized = image.Resize(
                new SKImageInfo(targetWidth, targetHeight, SKColorType.Rgba8888, SKAlphaType.Premul),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));
            if (resized is null)
                return Results.BadRequest(new { message = "تعذر معالجة الصورة." });

            using var encodedImage = SKImage.FromBitmap(resized);
            using var encoded = encodedImage.Encode(SKEncodedImageFormat.Jpeg, 82);
            if (encoded is null)
                return Results.BadRequest(new { message = "تعذر تحويل الصورة إلى الصيغة المطلوبة." });

            await using var output = new MemoryStream();
            encoded.SaveTo(output);
            var imageBytes = output.ToArray();
            var avatar = await db.ProfileAvatars.SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
            if (avatar is null)
                db.ProfileAvatars.Add(new ProfileAvatar
                {
                    Id = Guid.NewGuid(), UserId = user.Id, Content = imageBytes,
                    Width = resized.Width, Height = resized.Height, UpdatedAt = DateTimeOffset.UtcNow
                });
            else
            {
                avatar.Content = imageBytes;
                avatar.Width = resized.Width;
                avatar.Height = resized.Height;
                avatar.ContentType = "image/jpeg";
                avatar.UpdatedAt = DateTimeOffset.UtcNow;
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { message = "تم تحديث الصورة الشخصية.", url = "/api/v1/account/avatar" });
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException)
        {
            return Results.BadRequest(new { message = "تعذر قراءة الصورة؛ اختر ملفاً سليماً." });
        }
    }

    private static async Task<IResult> GetAvatarAsync(ClaimsPrincipal principal, HttpContext http, AppDbContext db,
        UserManager<ApplicationUser> users, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var avatar = await db.ProfileAvatars.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
        if (avatar is null) return Results.NotFound();
        http.Response.Headers["Cache-Control"] = "private, no-store";
        http.Response.Headers["X-Content-Type-Options"] = "nosniff";
        return Results.Bytes(avatar.Content, avatar.ContentType, enableRangeProcessing: false,
            lastModified: avatar.UpdatedAt, entityTag: new Microsoft.Net.Http.Headers.EntityTagHeaderValue("\"" +
            Convert.ToHexString(SHA256.HashData(avatar.Content)) + "\""));
    }

    private static async Task<IResult> DeleteAvatarAsync(ClaimsPrincipal principal, AppDbContext db,
        UserManager<ApplicationUser> users, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var avatar = await db.ProfileAvatars.SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
        if (avatar is not null) { db.ProfileAvatars.Remove(avatar); await db.SaveChangesAsync(ct); }
        return Results.Ok(new { message = "تم حذف الصورة الشخصية." });
    }

    private static async Task<IResult> RequestEmailChangeAsync(EmailChangeRequest request, ClaimsPrincipal principal,
        UserManager<ApplicationUser> users, AppDbContext db, IAppEmailSender sender,
        IConfiguration configuration, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var email = request.NewEmail?.Trim();
        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email) || email.Length > 256)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["newEmail"] = ["أدخل بريداً إلكترونياً صالحاً."] });
        if (string.Equals(email, user.Email, StringComparison.OrdinalIgnoreCase))
            return Results.BadRequest(new { message = "هذا هو بريد الحساب الحالي بالفعل." });
        if (await users.FindByEmailAsync(email) is not null)
            return Results.Conflict(new { message = "البريد الإلكتروني مستخدم في حساب آخر." });

        var token = await users.GenerateChangeEmailTokenAsync(user, email);
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        var now = DateTimeOffset.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var previous = await db.PendingEmailChanges.Where(x => x.UserId == user.Id && x.ConsumedAt == null).ToListAsync(ct);
        foreach (var old in previous) old.ConsumedAt = now;
        db.PendingEmailChanges.Add(new PendingEmailChange
        {
            Id = Guid.NewGuid(), UserId = user.Id, NewEmail = email, TokenHash = tokenHash,
            CreatedAt = now, ExpiresAt = now.AddHours(1)
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var frontend = configuration["Frontend:BaseUrl"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(frontend))
        {
            await InvalidatePendingEmailAsync(db, user.Id, ct);
            return Results.Problem(title: "خدمة روابط التحقق غير مهيأة.", statusCode: 503);
        }
        var url = $"{frontend}/account/verify-email?token={Uri.EscapeDataString(token)}";
        try
        {
            await sender.SendAsync(email, "Verify your new email - Dr Abdallah",
                $"<p>طلبت تغيير البريد الإلكتروني لحسابك.</p><p><a href=\"{System.Net.WebUtility.HtmlEncode(url)}\">Verify new email</a></p><p>This link expires in 60 minutes. If you did not request this, ignore this message.</p>", ct);
        }
        catch
        {
            await InvalidatePendingEmailAsync(db, user.Id, ct);
            return Results.Problem(title: "تعذر إرسال رسالة التحقق. لم يتم تغيير بريد حسابك.", statusCode: 503);
        }
        return Results.Ok(new { message = "أرسلنا رابط تحقق إلى البريد الجديد. سيظل بريدك الحالي فعالاً حتى إتمام التحقق.", expiresInMinutes = 60 });
    }

    private static async Task<IResult> VerifyEmailChangeAsync(VerifyEmailChangeRequest request,
        UserManager<ApplicationUser> users, AppDbContext db, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Token)) return Results.BadRequest(new { message = "رابط التحقق غير صالح." });
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var pending = await db.PendingEmailChanges.SingleOrDefaultAsync(x => x.TokenHash == hash && x.ConsumedAt == null, ct);
        if (pending is null || pending.ExpiresAt <= DateTimeOffset.UtcNow)
            return Results.BadRequest(new { message = "رابط التحقق غير صالح أو منتهي الصلاحية أو سبق استخدامه." });
        var user = await users.FindByIdAsync(pending.UserId.ToString());
        if (user is null) return Results.BadRequest(new { message = "تعذر العثور على الحساب المرتبط بطلب التغيير." });
        if (await users.FindByEmailAsync(pending.NewEmail) is { } other && other.Id != user.Id)
            return Results.Conflict(new { message = "تعذر اعتماد البريد؛ أصبح مستخدماً في حساب آخر." });
        var result = await users.ChangeEmailAsync(user, pending.NewEmail, request.Token);
        if (!result.Succeeded)
            return Results.BadRequest(new { message = "تعذر التحقق من البريد. اطلب رابطاً جديداً." });
        var rename = await users.SetUserNameAsync(user, pending.NewEmail);
        if (!rename.Succeeded)
            return Results.Conflict(new { message = "تعذر تحديث اسم الدخول. تواصل مع الدعم." });
        pending.ConsumedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Results.Ok(new { message = "تم التحقق من البريد وتحديثه بنجاح.", email = user.Email, emailConfirmed = user.EmailConfirmed });
    }

    private static async Task InvalidatePendingEmailAsync(AppDbContext db, Guid userId, CancellationToken ct)
    {
        var pending = await db.PendingEmailChanges.Where(x => x.UserId == userId && x.ConsumedAt == null).ToListAsync(ct);
        foreach (var item in pending) item.ConsumedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private static async Task<IResult> ListSessionsAsync(ClaimsPrincipal principal, HttpContext http,
        AppDbContext db, UserManager<ApplicationUser> users, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var currentId = Guid.TryParse(principal.FindFirstValue(SessionClaim), out var parsed) ? parsed : Guid.Empty;
        var now = DateTimeOffset.UtcNow;
        var sessions = await db.UserSessions.AsNoTracking().Where(x => x.UserId == user.Id &&
            x.RevokedAt == null && x.ExpiresAt > now).OrderByDescending(x => x.LastActivityAt)
            .Select(x => new { x.Id, x.DeviceLabel, x.CreatedAt, x.LastActivityAt, x.ExpiresAt })
            .ToListAsync(ct);
        return Results.Ok(sessions.Select(x => new { x.Id, x.DeviceLabel, x.CreatedAt, x.LastActivityAt,
            x.ExpiresAt, isCurrent = x.Id == currentId }));
    }

    private static async Task<IResult> RevokeOtherSessionsAsync(ClaimsPrincipal principal, AppDbContext db,
        UserManager<ApplicationUser> users, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var currentId = Guid.TryParse(principal.FindFirstValue(SessionClaim), out var parsed) ? parsed : Guid.Empty;
        var now = DateTimeOffset.UtcNow;
        var count = await db.UserSessions.Where(x => x.UserId == user.Id && x.Id != currentId &&
            x.RevokedAt == null).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, now), ct);
        return Results.Ok(new { revokedCount = count, message = "تم تسجيل الخروج من بقية الأجهزة." });
    }

    private static async Task<IResult> RevokeSessionAsync(Guid sessionId, ClaimsPrincipal principal,
        HttpContext http, AppDbContext db, UserManager<ApplicationUser> users, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var session = await db.UserSessions.SingleOrDefaultAsync(x => x.Id == sessionId && x.UserId == user.Id, ct);
        if (session is null) return Results.NotFound();
        if (session.RevokedAt is null) { session.RevokedAt = DateTimeOffset.UtcNow; await db.SaveChangesAsync(ct); }
        var currentId = Guid.TryParse(principal.FindFirstValue(SessionClaim), out var parsed) ? parsed : Guid.Empty;
        if (sessionId == currentId)
        {
            await http.SignOutAsync(IdentityConstants.ApplicationScheme);
            return Results.Ok(new { currentSessionRevoked = true, message = "تم إنهاء هذه الجلسة." });
        }
        return Results.Ok(new { currentSessionRevoked = false, message = "تم إنهاء الجلسة المحددة." });
    }

    private static async Task<IResult> UpdateLanguageAsync(LanguageUpdateRequest request, ClaimsPrincipal principal,
        UserManager<ApplicationUser> users, AppDbContext db, CancellationToken ct)
    {
        var language = request.Language?.Trim().ToLowerInvariant();
        if (language is not ("ar" or "en"))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["language"] = ["اللغة المدعومة هي العربية أو الإنجليزية."] });
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        user.LanguageCode = language;
        var updated = await users.UpdateAsync(user);
        if (!updated.Succeeded) return Results.Problem(title: "تعذر حفظ تفضيل اللغة.", statusCode: 500);
        var profile = await db.StudentProfiles.SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
        if (profile is not null) { profile.LanguageCode = language; profile.UpdatedAt = DateTimeOffset.UtcNow; await db.SaveChangesAsync(ct); }
        await transaction.CommitAsync(ct);
        return Results.Ok(new { language });
    }

    private static string GetDeviceLabel(string ua)
    {
        var browser = ua.Contains("Edg/", StringComparison.OrdinalIgnoreCase) ? "Edge" :
            ua.Contains("Firefox/", StringComparison.OrdinalIgnoreCase) ? "Firefox" :
            ua.Contains("Chrome/", StringComparison.OrdinalIgnoreCase) ? "Chrome" :
            ua.Contains("Safari/", StringComparison.OrdinalIgnoreCase) ? "Safari" : "Browser";
        var device = ua.Contains("Android", StringComparison.OrdinalIgnoreCase) ? "Android" :
            ua.Contains("iPhone", StringComparison.OrdinalIgnoreCase) || ua.Contains("iPad", StringComparison.OrdinalIgnoreCase) ? "iOS" :
            ua.Contains("Windows", StringComparison.OrdinalIgnoreCase) ? "Windows" :
            ua.Contains("Mac OS", StringComparison.OrdinalIgnoreCase) ? "macOS" :
            ua.Contains("Linux", StringComparison.OrdinalIgnoreCase) ? "Linux" : "Device";
        return $"{browser} · {device}";
    }
    private static string Limit(string value, int max) => value.Length <= max ? value : value[..max];
}

public sealed record ProfileUpdateRequest(string FullName, string? Phone, string? BirthDate, string? Governorate);
public sealed record EmailChangeRequest(string NewEmail);
public sealed record VerifyEmailChangeRequest(string Token);
public sealed record LanguageUpdateRequest(string Language);
