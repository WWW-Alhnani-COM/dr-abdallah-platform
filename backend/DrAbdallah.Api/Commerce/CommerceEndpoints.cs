using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using DrAbdallah.Domain.Academic;
using DrAbdallah.Domain.Auditing;
using DrAbdallah.Domain.Commerce;
using DrAbdallah.Infrastructure.Notifications;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DrAbdallah.Api.Commerce;

public static class CommerceEndpoints
{
    private const int EvidenceLimitBytes = 10 * 1024 * 1024;
    private const int PrivateChunkBytes = 1024 * 1024;
    private static readonly JsonSerializerOptions SnapshotJsonOptions = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapCommerceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var doctor = endpoints.MapGroup("/api/v1/admin")
            .WithTags("Commerce and payment review")
            .RequireAuthorization(policy => policy.RequireRole("Doctor"));
        doctor.MapPut("/courses/{courseId:guid}/pricing", SetCoursePricingAsync);
        doctor.MapGet("/plans", GetAdminPlansAsync);
        doctor.MapPost("/plans", CreatePlanAsync);
        doctor.MapPut("/plans/{planId:guid}", UpdatePlanAsync);
        doctor.MapPut("/plans/{planId:guid}/pricing", SetPlanPricingAsync);
        doctor.MapPut("/plans/{planId:guid}/courses", SetPlanCoursesAsync);
        doctor.MapPut("/payment-methods/{methodCode}", ConfigurePaymentMethodAsync);
        doctor.MapGet("/payment-methods", GetAdminPaymentMethodsAsync);
        doctor.MapGet("/payments/pending", GetPendingPaymentsAsync);
        doctor.MapGet("/payments/submissions/{submissionId:guid}/evidence", GetPaymentEvidenceAsync);
        doctor.MapPost("/payments/submissions/{submissionId:guid}/approve", ApprovePaymentAsync);
        doctor.MapPost("/payments/submissions/{submissionId:guid}/reject", RejectPaymentAsync);

        var student = endpoints.MapGroup("/api/v1/student")
            .WithTags("Student purchases and subscriptions")
            .RequireAuthorization(policy => policy.RequireRole("Student"));
        student.MapGet("/payment-methods", GetEnabledPaymentMethodsAsync);
        student.MapGet("/plans", GetStudentPlansAsync);
        student.MapGet("/purchasable-courses", GetPurchasableCoursesAsync);
        student.MapPost("/orders/course/{courseId:guid}", CreateCourseOrderAsync);
        student.MapPost("/orders/plan/{planId:guid}", CreatePlanOrderAsync);
        student.MapGet("/orders", GetStudentOrdersAsync);
        student.MapGet("/subscriptions", GetStudentSubscriptionsAsync);
        student.MapPost("/orders/{orderId:guid}/payment-submissions", CreatePaymentSubmissionAsync);
        student.MapPut("/payment-submissions/{submissionId:guid}/evidence", UploadPaymentEvidenceAsync);
        return endpoints;
    }

    private static async Task<IResult> SetCoursePricingAsync(
        Guid courseId, CoursePricingRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var course = await db.Courses.SingleOrDefaultAsync(x => x.Id == courseId, cancellationToken);
        if (course is null) return Results.NotFound();
        if (request.IsPurchasable && (!ValidPrice(request.PriceAmount, request.CurrencyCode)))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["price"] = ["حدد سعراً موجباً ورمز عملة من ثلاثة أحرف كبيرة قبل تفعيل الشراء."] });
        course.IsPurchasable = request.IsPurchasable;
        if (ValidPrice(request.PriceAmount, request.CurrencyCode))
        {
            course.PriceAmount = request.PriceAmount;
            course.CurrencyCode = request.CurrencyCode!.ToUpperInvariant();
        }
        course.UpdatedAt = DateTimeOffset.UtcNow;
        db.AuditEvents.Add(NewAudit(principal, "course.pricing.updated", "course", course.Id));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { course.Id, course.IsPurchasable, course.PriceAmount, course.CurrencyCode });
    }

    private static async Task<IResult> SetPlanPricingAsync(
        Guid planId, PlanPricingRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var plan = await db.CoursePlans.SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
        if (plan is null) return Results.NotFound();
        if (request.IsActive && !ValidPrice(request.PriceAmount, request.CurrencyCode))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["price"] = ["حدد سعراً موجباً ورمز عملة من ثلاثة أحرف كبيرة."] });
        plan.IsActive = request.IsActive;
        if (ValidPrice(request.PriceAmount, request.CurrencyCode))
        {
            plan.PriceAmount = request.PriceAmount;
            plan.CurrencyCode = request.CurrencyCode!.ToUpperInvariant();
        }
        db.AuditEvents.Add(NewAudit(principal, "plan.pricing.updated", "course_plan", plan.Id));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { plan.Id, plan.IsActive, plan.PriceAmount, plan.CurrencyCode });
    }

    private static async Task<IResult> GetAdminPlansAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var plans = await db.CoursePlans.AsNoTracking().OrderBy(x => x.DurationMonths)
            .Select(x => new
            {
                x.Id, x.PlanCode, x.NameAr, x.NameEn, x.DurationMonths, x.IsActive,
                x.PriceAmount, x.CurrencyCode,
                CourseIds = db.CoursePlanCourses.Where(pc => pc.CoursePlanId == x.Id).Select(pc => pc.CourseId).ToList()
            }).ToListAsync(cancellationToken);
        return Results.Ok(plans);
    }

    private static async Task<IResult> CreatePlanAsync(
        PlanWriteRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PlanCode) || string.IsNullOrWhiteSpace(request.NameAr) ||
            string.IsNullOrWhiteSpace(request.NameEn) || request.DurationMonths is not (1 or 12) ||
            !ValidPrice(request.PriceAmount, request.CurrencyCode) || request.CourseIds is null || request.CourseIds.Length == 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["plan"] = ["بيانات الخطة غير مكتملة. المدة المسموحة شهر أو 12 شهراً، ويجب تحديد السعر والعملة والكورسات."] });

        var courseIds = request.CourseIds.Distinct().ToArray();
        var publishedCount = await db.Courses.CountAsync(x => courseIds.Contains(x.Id) && x.Status == "published", cancellationToken);
        if (publishedCount != courseIds.Length) return Results.BadRequest(new { message = "تحتوي الخطة على كورسات غير موجودة أو غير منشورة." });
        if (await db.CoursePlans.AnyAsync(x => x.PlanCode == request.PlanCode.Trim(), cancellationToken))
            return Results.Conflict(new { message = "رمز الخطة مستخدم بالفعل." });

        var plan = new CoursePlan
        {
            Id = Guid.NewGuid(), PlanCode = request.PlanCode.Trim(),
            NameAr = request.NameAr.Trim(), NameEn = request.NameEn.Trim(),
            DurationMonths = request.DurationMonths, PriceAmount = request.PriceAmount,
            CurrencyCode = request.CurrencyCode.ToUpperInvariant(), IsActive = true
        };
        db.CoursePlans.Add(plan);
        db.CoursePlanCourses.AddRange(courseIds.Select(courseId => new CoursePlanCourse { CoursePlanId = plan.Id, CourseId = courseId }));
        db.AuditEvents.Add(NewAudit(principal, "plan.created", "course_plan", plan.Id));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/v1/admin/plans/{plan.Id}", new { plan.Id, plan.PlanCode, plan.DurationMonths, plan.PriceAmount, plan.CurrencyCode });
    }

    private static async Task<IResult> UpdatePlanAsync(
        Guid planId, UpdatePlanRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.NameAr) || string.IsNullOrWhiteSpace(request.NameEn) ||
            request.DurationMonths is not (1 or 12) || !ValidPrice(request.PriceAmount, request.CurrencyCode) ||
            request.CourseIds is null || request.CourseIds.Length == 0)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["plan"] = ["بيانات الخطة غير مكتملة. تحقق من الأسماء والمدة والسعر والعملة والكورسات."]
            });

        var courseIds = request.CourseIds.Distinct().ToArray();
        var publishedCount = await db.Courses.CountAsync(
            x => courseIds.Contains(x.Id) && x.Status == "published", cancellationToken);
        if (publishedCount != courseIds.Length)
            return Results.BadRequest(new { message = "تحتوي الخطة على كورسات غير موجودة أو غير منشورة." });

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            var plan = await db.CoursePlans.SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
            if (plan is null) return Results.NotFound();

            plan.NameAr = request.NameAr.Trim();
            plan.NameEn = request.NameEn.Trim();
            plan.DurationMonths = request.DurationMonths;
            plan.PriceAmount = request.PriceAmount;
            plan.CurrencyCode = request.CurrencyCode!.ToUpperInvariant();
            plan.IsActive = request.IsActive;

            await db.CoursePlanCourses.Where(x => x.CoursePlanId == planId).ExecuteDeleteAsync(cancellationToken);
            db.CoursePlanCourses.AddRange(courseIds.Select(courseId =>
                new CoursePlanCourse { CoursePlanId = planId, CourseId = courseId }));
            db.AuditEvents.Add(NewAudit(principal, "plan.updated", "course_plan", plan.Id));

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Results.Ok(new
            {
                plan.Id, plan.PlanCode, plan.NameAr, plan.NameEn, plan.DurationMonths,
                plan.PriceAmount, plan.CurrencyCode, plan.IsActive, CourseIds = courseIds
            });
        }
        catch (Exception exception) when (IsPostgresConcurrencyConflict(exception))
        {
            return Results.Conflict(new { message = "تعارض تعديل الخطة مع عملية أخرى. أعد تحميل الخطط وحاول مجدداً." });
        }
    }

    private static async Task<IResult> SetPlanCoursesAsync(
        Guid planId, PlanCoursesRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var plan = await db.CoursePlans.SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
        if (plan is null) return Results.NotFound();
        if (request.CourseIds is null || request.CourseIds.Length == 0)
            return Results.BadRequest(new { message = "يجب أن تحتوي الخطة على كورس واحد على الأقل." });
        var ids = request.CourseIds.Distinct().ToArray();
        var count = await db.Courses.CountAsync(x => ids.Contains(x.Id) && x.Status == "published", cancellationToken);
        if (count != ids.Length) return Results.BadRequest(new { message = "توجد كورسات غير منشورة أو غير موجودة." });
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        var existing = db.CoursePlanCourses.Where(x => x.CoursePlanId == planId);
        await existing.ExecuteDeleteAsync(cancellationToken);
        db.CoursePlanCourses.AddRange(ids.Select(id => new CoursePlanCourse { CoursePlanId = planId, CourseId = id }));
        db.AuditEvents.Add(NewAudit(principal, "plan.courses.updated", "course_plan", planId));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new { planId, courseIds = ids });
    }

    private static async Task<IResult> ConfigurePaymentMethodAsync(
        string methodCode, PaymentMethodSettingRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        methodCode = methodCode.ToLowerInvariant();
        if (methodCode is not ("instapay" or "vodafone_cash")) return Results.NotFound();
        if (string.IsNullOrWhiteSpace(request.DisplayNameAr) || string.IsNullOrWhiteSpace(request.DisplayNameEn) ||
            (request.IsEnabled && string.IsNullOrWhiteSpace(request.AccountIdentifier)))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["paymentMethod"] = ["أدخل اسمي طريقة الدفع، وبيانات الحساب قبل تفعيلها."] });

        var setting = await db.PaymentMethodSettings.SingleOrDefaultAsync(x => x.MethodCode == methodCode, cancellationToken);
        if (setting is null)
        {
            setting = new PaymentMethodSetting { Id = Guid.NewGuid(), MethodCode = methodCode };
            db.PaymentMethodSettings.Add(setting);
        }
        setting.DisplayNameAr = request.DisplayNameAr.Trim();
        setting.DisplayNameEn = request.DisplayNameEn.Trim();
        setting.AccountName = request.AccountName?.Trim();
        setting.AccountIdentifier = request.AccountIdentifier?.Trim();
        setting.InstructionsAr = request.InstructionsAr;
        setting.InstructionsEn = request.InstructionsEn;
        setting.IsEnabled = request.IsEnabled;
        setting.UpdatedAt = DateTimeOffset.UtcNow;
        db.AuditEvents.Add(NewAudit(principal, "payment_method.configured", "payment_method", setting.Id));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { setting.MethodCode, setting.DisplayNameAr, setting.DisplayNameEn, setting.IsEnabled });
    }

    private static async Task<IResult> GetAdminPaymentMethodsAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var methods = await db.PaymentMethodSettings.AsNoTracking().OrderBy(x => x.MethodCode).ToListAsync(cancellationToken);
        return Results.Ok(methods);
    }

    private static async Task<IResult> GetEnabledPaymentMethodsAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var methods = await db.PaymentMethodSettings.AsNoTracking().Where(x => x.IsEnabled)
            .OrderBy(x => x.MethodCode)
            .Select(x => new
            {
                x.MethodCode, x.DisplayNameAr, x.DisplayNameEn, x.AccountName,
                x.AccountIdentifier, x.InstructionsAr, x.InstructionsEn
            }).ToListAsync(cancellationToken);
        return Results.Ok(methods);
    }

    private static async Task<IResult> GetPurchasableCoursesAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var courses = await db.Courses.AsNoTracking()
            .Where(x => x.Status == "published" && x.IsPurchasable && x.PriceAmount != null && x.CurrencyCode != null)
            .OrderBy(x => x.TitleAr)
            .Select(x => new { x.Id, x.Slug, x.TitleAr, x.TitleEn, x.DescriptionAr, x.DescriptionEn, x.GradeId, x.PriceAmount, x.CurrencyCode })
            .ToListAsync(cancellationToken);
        return Results.Ok(courses);
    }

    private static async Task<IResult> GetStudentPlansAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var plans = await db.CoursePlans.AsNoTracking()
            .Where(x => x.IsActive && x.PriceAmount != null && x.CurrencyCode != null)
            .OrderBy(x => x.DurationMonths)
            .Select(x => new
            {
                x.Id, x.PlanCode, x.NameAr, x.NameEn, x.DurationMonths,
                x.PriceAmount, x.CurrencyCode,
                Courses = db.CoursePlanCourses.Where(pc => pc.CoursePlanId == x.Id)
                    .Join(db.Courses, pc => pc.CourseId, c => c.Id, (pc, course) => new { course.Id, course.TitleAr, course.TitleEn })
                    .ToList()
            }).ToListAsync(cancellationToken);
        return Results.Ok(plans);
    }

    private static async Task<IResult> CreateCourseOrderAsync(
        Guid courseId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var course = await db.Courses.AsNoTracking().SingleOrDefaultAsync(
            x => x.Id == courseId && x.Status == "published" && x.IsPurchasable &&
                x.PriceAmount != null && x.CurrencyCode != null, cancellationToken);
        if (course is null) return Results.NotFound(new { message = "الكورس غير متاح للشراء حالياً." });
        var now = DateTimeOffset.UtcNow;
        if (await db.CourseEntitlements.AnyAsync(x => x.StudentId == studentId.Value && x.CourseId == courseId &&
            x.Status == "active" && x.StartsAt <= now && (x.EndsAt == null || x.EndsAt > now), cancellationToken))
            return Results.Conflict(new { message = "لديك صلاحية وصول فعالة لهذا الكورس بالفعل." });

        if (!await db.PaymentMethodSettings.AnyAsync(x => x.IsEnabled, cancellationToken))
            return Results.Conflict(new { message = "لم يتم إعداد طرق الدفع بعد. يرجى المحاولة لاحقاً." });
        var order = new PurchaseOrder
        {
            Id = Guid.NewGuid(), StudentId = studentId.Value, ItemType = "course", ItemId = course.Id,
            Amount = course.PriceAmount!.Value, CurrencyCode = course.CurrencyCode!, Status = "pending_payment"
        };
        db.PurchaseOrders.Add(order);
        db.AuditEvents.Add(NewAudit(principal, "purchase_order.created", "purchase_order", order.Id));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/v1/student/orders/{order.Id}", new { order.Id, order.ItemType, order.ItemId, order.Amount, order.CurrencyCode, order.Status });
    }

    private static async Task<IResult> CreatePlanOrderAsync(
        Guid planId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            var plan = await db.CoursePlans.AsNoTracking().SingleOrDefaultAsync(
                x => x.Id == planId && x.IsActive && x.PriceAmount != null && x.CurrencyCode != null, cancellationToken);
            if (plan is null) return Results.NotFound(new { message = "خطة الاشتراك غير متاحة حالياً." });

            var courseSnapshots = await db.CoursePlanCourses.AsNoTracking()
                .Where(x => x.CoursePlanId == planId)
                .Join(db.Courses.AsNoTracking(), link => link.CourseId, course => course.Id,
                    (link, course) => new PlanCourseSnapshot(course.Id, course.TitleAr, course.TitleEn))
                .OrderBy(x => x.TitleAr)
                .ToListAsync(cancellationToken);
            if (courseSnapshots.Count == 0)
                return Results.Conflict(new { message = "الخطة لا تحتوي على كورسات." });
            if (!await db.PaymentMethodSettings.AnyAsync(x => x.IsEnabled, cancellationToken))
                return Results.Conflict(new { message = "لم يتم إعداد طرق الدفع بعد. يرجى المحاولة لاحقاً." });

            var order = new PurchaseOrder
            {
                Id = Guid.NewGuid(), StudentId = studentId.Value, ItemType = "plan", ItemId = plan.Id,
                Amount = plan.PriceAmount!.Value, CurrencyCode = plan.CurrencyCode!,
                PlanNameArSnapshot = plan.NameAr, PlanNameEnSnapshot = plan.NameEn,
                PlanDurationMonthsSnapshot = plan.DurationMonths,
                PlanCoursesSnapshot = JsonSerializer.Serialize(courseSnapshots, SnapshotJsonOptions),
                Status = "pending_payment"
            };
            db.PurchaseOrders.Add(order);
            db.AuditEvents.Add(NewAudit(principal, "purchase_order.created", "purchase_order", order.Id));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Results.Created($"/api/v1/student/orders/{order.Id}", new
            {
                order.Id, order.ItemType, order.ItemId, order.Amount, order.CurrencyCode, order.Status,
                order.PlanNameArSnapshot, order.PlanNameEnSnapshot, order.PlanDurationMonthsSnapshot,
                order.PlanCoursesSnapshot
            });
        }
        catch (Exception exception) when (IsPostgresConcurrencyConflict(exception))
        {
            return Results.Conflict(new { message = "تغيرت الخطة أثناء إنشاء الطلب. حدّث الصفحة وحاول مجدداً." });
        }
    }

    private static async Task<IResult> GetStudentOrdersAsync(
        ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var orders = await db.PurchaseOrders.AsNoTracking().Where(x => x.StudentId == studentId.Value)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new
            {
                x.Id, x.ItemType, x.ItemId, x.Amount, x.CurrencyCode, x.Status, x.CreatedAt, x.ApprovedAt,
                ItemTitle = x.ItemType == "course"
                    ? db.Courses.Where(c => c.Id == x.ItemId).Select(c => c.TitleAr).FirstOrDefault()
                    : x.PlanNameArSnapshot ?? db.CoursePlans.Where(p => p.Id == x.ItemId).Select(p => p.NameAr).FirstOrDefault(),
                x.PlanNameArSnapshot, x.PlanNameEnSnapshot, x.PlanDurationMonthsSnapshot, x.PlanCoursesSnapshot,
                LatestSubmission = db.PaymentSubmissions.Where(s => s.OrderId == x.Id).OrderByDescending(s => s.CreatedAt)
                    .Select(s => new { s.Id, s.MethodCode, s.TransferReference, s.Status, s.DoctorNote, s.ReviewedAt })
                    .FirstOrDefault()
            }).ToListAsync(cancellationToken);
        return Results.Ok(orders);
    }

    private static async Task<IResult> GetStudentSubscriptionsAsync(
        ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var subscriptions = await db.StudentSubscriptions.AsNoTracking()
            .Where(x => x.StudentId == studentId.Value)
            .OrderByDescending(x => x.StartsAt)
            .Select(x => new
            {
                x.Id, Status = x.EndsAt <= DateTimeOffset.UtcNow ? "expired" : x.Status, x.StartsAt, x.EndsAt,
                PlanNameAr = x.PlanNameArSnapshot ?? db.CoursePlans.Where(p => p.Id == x.CoursePlanId).Select(p => p.NameAr).FirstOrDefault(),
                PlanNameEn = x.PlanNameEnSnapshot ?? db.CoursePlans.Where(p => p.Id == x.CoursePlanId).Select(p => p.NameEn).FirstOrDefault()
            }).ToListAsync(cancellationToken);
        return Results.Ok(subscriptions);
    }

    private static async Task<IResult> CreatePaymentSubmissionAsync(
        Guid orderId, PaymentSubmissionRequest request, ClaimsPrincipal principal,
        AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        if (string.IsNullOrWhiteSpace(request.MethodCode)) return Results.BadRequest(new { message = "طريقة الدفع مطلوبة." });
        if (string.IsNullOrWhiteSpace(request.TransferReference))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["transferReference"] = ["رقم أو مرجع التحويل مطلوب."] });

        var method = request.MethodCode.Trim().ToLowerInvariant();
        var reference = request.TransferReference.Trim();
        if (reference.Length > 180)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["transferReference"] = ["مرجع التحويل يتجاوز الحد المسموح."] });

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            var order = await db.PurchaseOrders.SingleOrDefaultAsync(
                x => x.Id == orderId && x.StudentId == studentId.Value, cancellationToken);
            if (order is null) return Results.NotFound();
            if (order.Status is not ("pending_payment" or "rejected" or "awaiting_evidence"))
                return Results.Conflict(new { message = "لا يمكن إرسال إثبات دفع لهذا الطلب في حالته الحالية." });
            if (!await db.PaymentMethodSettings.AnyAsync(x => x.MethodCode == method && x.IsEnabled, cancellationToken))
                return Results.BadRequest(new { message = "طريقة الدفع غير مفعّلة حالياً." });

            var submission = await db.PaymentSubmissions
                .Where(x => x.OrderId == orderId && x.Status == "awaiting_evidence" && x.EvidenceFileId == null)
                .OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
            if (submission is null)
            {
                submission = new PaymentSubmission
                {
                    Id = Guid.NewGuid(), OrderId = orderId, MethodCode = method,
                    TransferReference = reference, Status = "awaiting_evidence"
                };
                db.PaymentSubmissions.Add(submission);
                db.AuditEvents.Add(NewAudit(principal, "payment_submission.created", "payment_submission", submission.Id));
            }
            else
            {
                submission.MethodCode = method;
                submission.TransferReference = reference;
            }

            order.Status = "awaiting_evidence";
            order.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Created($"/api/v1/student/payment-submissions/{submission.Id}", new { submission.Id, submission.Status });
        }
        catch (Exception exception) when (IsPostgresConcurrencyConflict(exception))
        {
            return Results.Conflict(new { message = "يوجد طلب دفع آخر قيد المعالجة لهذا الطلب. حدّث الصفحة وحاول مجدداً." });
        }
    }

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

    private static async Task<IResult> UploadPaymentEvidenceAsync(
        Guid submissionId, HttpRequest request, ClaimsPrincipal principal,
        AppDbContext db, CancellationToken cancellationToken)
    {
        var studentId = GetUserId(principal);
        if (studentId is null) return Results.Unauthorized();
        var contentType = request.ContentType?.Split(';')[0].Trim().ToLowerInvariant();
        if (contentType is not ("application/pdf" or "image/jpeg" or "image/png"))
            return Results.BadRequest(new { message = "الملفات المسموحة: PDF أو JPG أو PNG." });
        if (request.ContentLength is null or <= 0 || request.ContentLength > EvidenceLimitBytes)
            return Results.BadRequest(new { message = "حجم الإثبات يجب ألا يتجاوز 10 ميجابايت." });

        await using var input = new MemoryStream();
        await request.Body.CopyToAsync(input, cancellationToken);
        var bytes = input.ToArray();
        if (bytes.LongLength != request.ContentLength || !ValidEvidenceSignature(bytes, contentType))
            return Results.BadRequest(new { message = "الملف غير صالح أو لم يكتمل رفعه." });

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, cancellationToken);
            var submission = await db.PaymentSubmissions.Include(x => x.Order)
                .SingleOrDefaultAsync(x => x.Id == submissionId && x.Order.StudentId == studentId.Value, cancellationToken);
            if (submission is null) return Results.NotFound();
            if (submission.Status != "awaiting_evidence" || submission.EvidenceFileId is not null)
                return Results.Conflict(new { message = "طلب الدفع لا ينتظر إثباتاً جديداً." });

            var file = new PrivateFile
            {
                Id = Guid.NewGuid(), OwnerUserId = studentId.Value, Purpose = "payment_evidence",
                FileName = $"payment-proof-{submission.Id:N}", ContentType = contentType,
                ByteLength = bytes.LongLength,
                Sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
                Status = "ready"
            };
            db.PrivateFiles.Add(file);
            for (var offset = 0; offset < bytes.Length; offset += PrivateChunkBytes)
            {
                var length = Math.Min(PrivateChunkBytes, bytes.Length - offset);
                var chunk = bytes.AsSpan(offset, length).ToArray();
                db.PrivateFileChunks.Add(new PrivateFileChunk
                {
                    Id = Guid.NewGuid(), FileId = file.Id, ChunkIndex = offset / PrivateChunkBytes,
                    Data = chunk, ByteLength = length,
                    Sha256 = Convert.ToHexString(SHA256.HashData(chunk)).ToLowerInvariant()
                });
            }
            submission.EvidenceFileId = file.Id;
            db.AuditEvents.Add(NewAudit(principal, "payment_evidence.uploaded", "payment_submission", submission.Id));
            submission.Status = "pending_review";
            submission.Order.Status = "pending_review";
            submission.Order.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(new { submission.Id, submission.Status, order = new { status = submission.Order.Status } });
        }
        catch (Exception exception) when (IsPostgresConcurrencyConflict(exception))
        {
            return Results.Conflict(new
            {
                message = "تم رفع إثبات آخر لهذا الطلب بالتزامن. حدّث الصفحة للتحقق من حالة الرفع."
            });
        }
    }

    private static async Task<IResult> GetPendingPaymentsAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var pending = await db.PaymentSubmissions.AsNoTracking()
            .Where(x => x.Status == "pending_review" && x.EvidenceFileId != null)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new
            {
                x.Id, x.OrderId, x.MethodCode, x.TransferReference, x.CreatedAt,
                x.Order.StudentId, x.Order.Amount, x.Order.CurrencyCode, x.Order.ItemType, x.Order.ItemId,
                StudentName = db.StudentProfiles.Where(p => p.UserId == x.Order.StudentId).Select(p => p.FullName).FirstOrDefault(),
                ItemTitle = x.Order.ItemType == "course"
                    ? db.Courses.Where(c => c.Id == x.Order.ItemId).Select(c => c.TitleAr).FirstOrDefault()
                    : x.Order.PlanNameArSnapshot ?? db.CoursePlans.Where(p => p.Id == x.Order.ItemId).Select(p => p.NameAr).FirstOrDefault()
            }).ToListAsync(cancellationToken);
        return Results.Ok(pending);
    }

    private static async Task<IResult> GetPaymentEvidenceAsync(
        Guid submissionId, AppDbContext db, HttpResponse response, CancellationToken cancellationToken)
    {
        var fileId = await db.PaymentSubmissions.AsNoTracking()
            .Where(x => x.Id == submissionId && x.Status == "pending_review" && x.EvidenceFileId != null)
            .Select(x => x.EvidenceFileId).SingleOrDefaultAsync(cancellationToken);
        if (fileId is null) return Results.NotFound();
        var file = await db.PrivateFiles.AsNoTracking().SingleOrDefaultAsync(
            x => x.Id == fileId && x.Purpose == "payment_evidence" && x.Status == "ready", cancellationToken);
        if (file is null) return Results.NotFound();

        // Verify the complete stored object before sending any bytes. This prevents
        // a corrupt/truncated object from being partially delivered with HTTP 200.
        using (var wholeFileHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            long verifiedBytes = 0;
            var expectedChunkIndex = 0;
            await foreach (var chunk in db.PrivateFileChunks.AsNoTracking()
                .Where(x => x.FileId == file.Id)
                .OrderBy(x => x.ChunkIndex)
                .AsAsyncEnumerable()
                .WithCancellation(cancellationToken))
            {
                if (chunk.ChunkIndex != expectedChunkIndex++ ||
                    chunk.ByteLength != chunk.Data.LongLength ||
                    !string.Equals(
                        Convert.ToHexString(SHA256.HashData(chunk.Data)).ToLowerInvariant(),
                        chunk.Sha256, StringComparison.Ordinal))
                    return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);

                wholeFileHash.AppendData(chunk.Data);
                verifiedBytes += chunk.Data.LongLength;
            }

            var actualHash = Convert.ToHexString(wholeFileHash.GetHashAndReset()).ToLowerInvariant();
            if (verifiedBytes != file.ByteLength ||
                !string.Equals(actualHash, file.Sha256, StringComparison.Ordinal))
                return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        response.Headers.CacheControl = "private, no-store";
        response.Headers["X-Content-Type-Options"] = "nosniff";
        response.Headers.ContentDisposition = "inline";
        response.ContentLength = file.ByteLength;

        return Results.Stream(async output =>
        {
            await foreach (var chunk in db.PrivateFileChunks.AsNoTracking()
                .Where(x => x.FileId == file.Id)
                .OrderBy(x => x.ChunkIndex)
                .AsAsyncEnumerable()
                .WithCancellation(cancellationToken))
            {
                await output.WriteAsync(chunk.Data, cancellationToken);
            }
        }, file.ContentType);
    }

    private static async Task<IResult> ApprovePaymentAsync(
        Guid submissionId, PaymentReviewRequest request, ClaimsPrincipal principal,
        AppDbContext db, NotificationService notifications, CancellationToken cancellationToken)
    {
        var doctorId = GetUserId(principal);
        if (doctorId is null) return Results.Unauthorized();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
        var submission = await db.PaymentSubmissions.Include(x => x.Order)
            .SingleOrDefaultAsync(x => x.Id == submissionId, cancellationToken);
        if (submission is null) return Results.NotFound();
        if (submission.Status != "pending_review" || submission.EvidenceFileId is null ||
            !await db.PrivateFiles.AnyAsync(x => x.Id == submission.EvidenceFileId && x.Status == "ready", cancellationToken))
            return Results.Conflict(new { message = "لا يمكن اعتماد طلب دون إثبات صالح قيد المراجعة." });
        if (submission.Order.Status != "pending_review") return Results.Conflict(new { message = "حالة الطلب لا تسمح بالاعتماد." });

        var now = DateTimeOffset.UtcNow;
        if (submission.Order.ItemType == "course")
        {
            var course = await db.Courses.SingleOrDefaultAsync(x => x.Id == submission.Order.ItemId && x.Status == "published", cancellationToken);
            if (course is null) return Results.Conflict(new { message = "الكورس غير منشور أو لم يعد متاحاً." });
            var hasActive = await db.CourseEntitlements.AnyAsync(x => x.StudentId == submission.Order.StudentId &&
                x.CourseId == course.Id && x.Status == "active" && x.StartsAt <= now && (x.EndsAt == null || x.EndsAt > now), cancellationToken);
            if (!hasActive)
                db.CourseEntitlements.Add(new CourseEntitlement
                {
                    Id = Guid.NewGuid(), StudentId = submission.Order.StudentId, CourseId = course.Id,
                    SourceType = "course_purchase", SourceReferenceId = submission.Order.Id,
                    Status = "active", StartsAt = now
                });
        }
        else
        {
            var plan = await db.CoursePlans.SingleOrDefaultAsync(
                x => x.Id == submission.Order.ItemId, cancellationToken);
            if (plan is null) return Results.Conflict(new { message = "الخطة الأصلية غير موجودة." });

            var orderSnapshot = submission.Order;
            if (orderSnapshot.PlanDurationMonthsSnapshot is not int durationMonths || durationMonths <= 0 ||
                string.IsNullOrWhiteSpace(orderSnapshot.PlanNameArSnapshot) ||
                string.IsNullOrWhiteSpace(orderSnapshot.PlanNameEnSnapshot) ||
                string.IsNullOrWhiteSpace(orderSnapshot.PlanCoursesSnapshot))
                return Results.Conflict(new { message = "تفاصيل خطة الشراء المحفوظة غير مكتملة؛ لا يمكن اعتماد الطلب بأمان." });

            var courseSnapshots = JsonSerializer.Deserialize<List<PlanCourseSnapshot>>(
                orderSnapshot.PlanCoursesSnapshot, SnapshotJsonOptions) ?? [];
            var courseIds = courseSnapshots.Select(x => x.Id).Distinct().ToArray();
            if (courseIds.Length == 0 || courseIds.Length != courseSnapshots.Count)
                return Results.Conflict(new { message = "قائمة الكورسات المحفوظة في الطلب غير صالحة." });

            var endsAt = now.AddMonths(durationMonths);
            var subscription = new StudentSubscription
            {
                Id = Guid.NewGuid(), StudentId = submission.Order.StudentId, CoursePlanId = plan.Id,
                PurchaseOrderId = submission.Order.Id,
                PlanNameArSnapshot = orderSnapshot.PlanNameArSnapshot,
                PlanNameEnSnapshot = orderSnapshot.PlanNameEnSnapshot,
                Status = "active", StartsAt = now, EndsAt = endsAt
            };
            db.StudentSubscriptions.Add(subscription);
            foreach (var courseId in courseIds)
            {
                db.CourseEntitlements.Add(new CourseEntitlement
                {
                    Id = Guid.NewGuid(), StudentId = submission.Order.StudentId, CourseId = courseId,
                    SourceType = "subscription", SourceReferenceId = subscription.Id,
                    Status = "active", StartsAt = now, EndsAt = endsAt
                });
            }
        }

        submission.Status = "approved";
        submission.DoctorNote = request.Note;
        submission.ReviewedBy = doctorId;
        submission.ReviewedAt = now;
        submission.Order.Status = "approved";
        submission.Order.ApprovedAt = now;
        submission.Order.UpdatedAt = now;
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(), ActorUserId = doctorId, Action = "payment.approved",
            EntityType = "payment_submission", EntityId = submission.Id
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.CreateAsync(submission.Order.StudentId, $"payment-approved:{submission.Id:N}", "payment", "تم اعتماد الدفع", "Payment approved", "تم اعتماد إثبات الدفع وتفعيل صلاحيات الوصول إلى المحتوى.", "Your payment was approved and course access is now active.", "/student/subscriptions", doctorId, cancellationToken);
        return Results.Ok(new { submission.Id, submission.Status, orderId = submission.OrderId, message = "تم اعتماد الدفع وتفعيل الصلاحيات." });
        }
        catch (Exception exception) when (IsPostgresConcurrencyConflict(exception))
        {
            return Results.Conflict(new { message = "تمت معالجة طلب الدفع بالتزامن. حدّث الحالة قبل إعادة المحاولة." });
        }
    }

    private static async Task<IResult> RejectPaymentAsync(
        Guid submissionId, PaymentReviewRequest request, ClaimsPrincipal principal,
        AppDbContext db, NotificationService notifications, CancellationToken cancellationToken)
    {
        var doctorId = GetUserId(principal);
        if (doctorId is null) return Results.Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Note)) return Results.BadRequest(new { message = "سبب الرفض مطلوب." });

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, cancellationToken);
            var submission = await db.PaymentSubmissions.Include(x => x.Order)
                .SingleOrDefaultAsync(x => x.Id == submissionId, cancellationToken);
            if (submission is null) return Results.NotFound();
            if (submission.Status != "pending_review" || submission.Order.Status != "pending_review")
                return Results.Conflict(new { message = "تمت مراجعة هذا الإثبات مسبقاً." });

            var now = DateTimeOffset.UtcNow;
            submission.Status = "rejected";
            submission.DoctorNote = request.Note.Trim();
            submission.ReviewedBy = doctorId;
            submission.ReviewedAt = now;
            submission.Order.Status = "rejected";
            submission.Order.UpdatedAt = now;
            db.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(), ActorUserId = doctorId, Action = "payment.rejected",
                EntityType = "payment_submission", EntityId = submission.Id
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            await notifications.CreateAsync(submission.Order.StudentId, $"payment-rejected:{submission.Id:N}", "payment", "تم رفض إثبات الدفع", "Payment evidence rejected", $"تم رفض إثبات الدفع. السبب: {submission.DoctorNote}", $"Your payment evidence was rejected. Reason: {submission.DoctorNote}", "/student/subscriptions", doctorId, cancellationToken);
            return Results.Ok(new { submission.Id, submission.Status, submission.DoctorNote });
        }
        catch (Exception exception) when (IsPostgresConcurrencyConflict(exception))
        {
            return Results.Conflict(new
            {
                message = "تمت مراجعة طلب الدفع بالتزامن. حدّث الحالة قبل إعادة المحاولة."
            });
        }
    }

    private static AuditEvent NewAudit(ClaimsPrincipal principal, string action, string entityType, Guid entityId) =>
        new()
        {
            Id = Guid.NewGuid(), ActorUserId = GetUserId(principal),
            Action = action, EntityType = entityType, EntityId = entityId
        };

    private static bool ValidPrice(decimal? amount, string? currency) =>
        amount is > 0 && currency is { Length: 3 } && currency.All(c => c is >= 'A' and <= 'Z');

    private static bool ValidEvidenceSignature(byte[] bytes, string contentType) =>
        contentType switch
        {
            "application/pdf" => bytes.Length >= 5 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D,
            "image/jpeg" => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            "image/png" => bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A,
            _ => false
        };

    private static Guid? GetUserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}

public sealed record CoursePricingRequest(bool IsPurchasable, decimal? PriceAmount, string? CurrencyCode);
internal sealed record PlanCourseSnapshot(Guid Id, string TitleAr, string TitleEn);

public sealed record PlanWriteRequest(string PlanCode, string NameAr, string NameEn, int DurationMonths, decimal PriceAmount, string CurrencyCode, Guid[] CourseIds);
public sealed record PlanCoursesRequest(Guid[] CourseIds);
public sealed record UpdatePlanRequest(
    string NameAr, string NameEn, int DurationMonths, decimal PriceAmount, string CurrencyCode,
    Guid[] CourseIds, bool IsActive);
public sealed record PlanPricingRequest(bool IsActive, decimal? PriceAmount, string? CurrencyCode);
public sealed record PaymentMethodSettingRequest(
    string DisplayNameAr, string DisplayNameEn, string? AccountName, string? AccountIdentifier,
    string? InstructionsAr, string? InstructionsEn, bool IsEnabled);
public sealed record PaymentSubmissionRequest(string MethodCode, string TransferReference);
public sealed record PaymentReviewRequest(string? Note);
