using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using DrAbdallah.Domain.Auditing;
using DrAbdallah.Domain.Support;
using DrAbdallah.Infrastructure.Identity;
using DrAbdallah.Infrastructure.Notifications;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DrAbdallah.Api.Support;

public static class SupportEndpoints
{
    private const long MaxAttachmentBytes = 10 * 1024 * 1024;
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
        { "application/pdf", "image/jpeg", "image/png" };
    private static readonly string[] Statuses = ["new", "under_review", "awaiting_student", "replied", "closed"];

    public static IEndpointRouteBuilder MapSupportEndpoints(this IEndpointRouteBuilder app)
    {
        var student = app.MapGroup("/api/v1/student/support/tickets").RequireAuthorization(p => p.RequireRole("Student"));
        student.MapGet("/", StudentListAsync);
        student.MapPost("/", StudentCreateAsync).DisableAntiforgery();
        student.MapGet("/{id:guid}", StudentDetailAsync);
        student.MapPost("/{id:guid}/messages", StudentReplyAsync).DisableAntiforgery();

        var doctor = app.MapGroup("/api/v1/admin/support/tickets").RequireAuthorization(p => p.RequireRole("Doctor"));
        doctor.MapGet("/", DoctorListAsync);
        doctor.MapGet("/{id:guid}", DoctorDetailAsync);
        doctor.MapPost("/{id:guid}/messages", DoctorReplyAsync).DisableAntiforgery();
        doctor.MapPatch("/{id:guid}/status", DoctorStatusAsync);

        app.MapGet("/api/v1/support/attachments/{id:guid}", DownloadAttachmentAsync).RequireAuthorization();
        return app;
    }

    private static Guid UserId(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static object TicketDto(SupportTicket t) => new { t.Id, t.ReferenceNumber, t.Subject, t.Category, t.Status, t.CreatedAt, t.UpdatedAt };

    private static async Task<IResult> StudentListAsync(ClaimsPrincipal user, AppDbContext db, CancellationToken ct, int page = 1, int pageSize = 15, string? status = null)
    {
        page = Math.Clamp(page, 1, 100000); pageSize = Math.Clamp(pageSize, 1, 50);
        var q = db.SupportTickets.AsNoTracking().Where(x => x.StudentId == UserId(user));
        if (!string.IsNullOrWhiteSpace(status) && Statuses.Contains(status)) q = q.Where(x => x.Status == status);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.UpdatedAt).Skip((page - 1) * pageSize).Take(pageSize).Select(x => new {
            x.Id, x.ReferenceNumber, x.Subject, x.Category, x.Status, x.CreatedAt, x.UpdatedAt
        }).ToListAsync(ct);
        return Results.Ok(new { items, totalCount = total, page, pageSize, totalPages = (int)Math.Ceiling(total / (double)pageSize) });
    }

    private static async Task<IResult> DoctorListAsync(AppDbContext db, CancellationToken ct, int page = 1, int pageSize = 20, string? status = null)
    {
        page = Math.Clamp(page, 1, 100000); pageSize = Math.Clamp(pageSize, 1, 100);
        var q = db.SupportTickets.AsNoTracking().Join(db.Users, t => t.StudentId, u => u.Id, (t, u) => new { Ticket = t, Student = u });
        if (!string.IsNullOrWhiteSpace(status) && Statuses.Contains(status)) q = q.Where(x => x.Ticket.Status == status);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.Ticket.UpdatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Ticket.Id, x.Ticket.ReferenceNumber, x.Ticket.Subject, x.Ticket.Category, x.Ticket.Status,
                x.Ticket.CreatedAt, x.Ticket.UpdatedAt, StudentName = x.Student.UserName ?? x.Student.Email ?? "طالب" }).ToListAsync(ct);
        return Results.Ok(new { items, totalCount = total, page, pageSize, totalPages = (int)Math.Ceiling(total / (double)pageSize) });
    }

    private static Task<IResult> StudentDetailAsync(Guid id, ClaimsPrincipal user, AppDbContext db, CancellationToken ct) =>
        DetailAsync(id, UserId(user), false, db, ct);
    private static Task<IResult> DoctorDetailAsync(Guid id, AppDbContext db, CancellationToken ct) =>
        DetailAsync(id, null, true, db, ct);

    private static async Task<IResult> DetailAsync(Guid id, Guid? studentId, bool doctor, AppDbContext db, CancellationToken ct)
    {
        var q = db.SupportTickets.AsNoTracking().Where(x => x.Id == id);
        if (!doctor) q = q.Where(x => x.StudentId == studentId);
        var ticket = await q.Select(x => new { x.Id, x.ReferenceNumber, x.Subject, x.Category, x.Status, x.CreatedAt, x.UpdatedAt,
            StudentName = db.Users.Where(u => u.Id == x.StudentId).Select(u => u.UserName ?? u.Email).FirstOrDefault() }).SingleOrDefaultAsync(ct);
        if (ticket is null) return Results.NotFound();
        var messages = await db.SupportMessages.AsNoTracking().Where(x => x.TicketId == id).OrderBy(x => x.CreatedAt)
            .Select(x => new { x.Id, x.Body, x.SenderRole, x.CreatedAt,
                Attachments = db.SupportAttachments.Where(a => a.MessageId == x.Id)
                    .Select(a => new { a.Id, a.FileName, a.ContentType, a.Length, DownloadUrl = $"/api/v1/support/attachments/{a.Id}" }).ToList() }).ToListAsync(ct);
        return Results.Ok(new { ticket.Id, ticket.ReferenceNumber, ticket.Subject, ticket.Category, ticket.Status, ticket.CreatedAt, ticket.UpdatedAt, ticket.StudentName, Messages = messages });
    }

    private static async Task<IResult> StudentCreateAsync([FromForm] CreateTicketForm form, ClaimsPrincipal user, AppDbContext db,
        NotificationService notifications, UserManager<ApplicationUser> users, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(form.Subject) || form.Subject.Trim().Length > 180 ||
            string.IsNullOrWhiteSpace(form.Body) || form.Body.Trim().Length > 5000 ||
            !new[] { "general", "technical", "payment", "course", "account" }.Contains(form.Category))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["ticket"] = ["تحقق من عنوان التذكرة والتصنيف والرسالة."] });
        var studentId = UserId(user); var id = Guid.NewGuid(); var now = DateTimeOffset.UtcNow;
        var ticket = new SupportTicket { Id = id, StudentId = studentId, ReferenceNumber = $"SUP-{now:yyMMdd}-{RandomNumberGenerator.GetInt32(100000, 999999)}",
            Subject = form.Subject.Trim(), Category = form.Category, Status = "new", CreatedAt = now, UpdatedAt = now };
        var message = new SupportMessage { Id = Guid.NewGuid(), TicketId = id, SenderId = studentId, SenderRole = "Student", Body = form.Body.Trim(), CreatedAt = now };
        db.SupportTickets.Add(ticket); db.SupportMessages.Add(message);
        var attachmentResult = await AddAttachmentAsync(form.File, ticket, message, studentId, db, ct);
        if (attachmentResult is not null) return attachmentResult;
        db.AuditEvents.Add(new AuditEvent { Id = Guid.NewGuid(), ActorUserId = studentId, Action = "support.ticket.created", EntityType = "support_ticket", EntityId = id, DetailsJson = JsonSerializer.Serialize(new { ticket.ReferenceNumber, ticket.Category }), CreatedAt = now });
        await db.SaveChangesAsync(ct);
        var doctors = await users.GetUsersInRoleAsync("Doctor");
        foreach (var doctor in doctors)
            await notifications.CreateAsync(doctor.Id, $"support-ticket-created:{id}:{doctor.Id}", "support",
                "تذكرة دعم جديدة", "New support ticket", $"وصلت تذكرة جديدة {ticket.ReferenceNumber}", $"A new ticket {ticket.ReferenceNumber} was created",
                "/admin/support", studentId, ct);
        return Results.Created($"/api/v1/student/support/tickets/{id}", TicketDto(ticket));
    }

    private static Task<IResult> StudentReplyAsync(Guid id, [FromForm] ReplyForm form, ClaimsPrincipal user, AppDbContext db,
        NotificationService notifications, CancellationToken ct) => ReplyAsync(id, form, UserId(user), false, db, notifications, ct);
    private static Task<IResult> DoctorReplyAsync(Guid id, [AsParameters] ReplyForm form, ClaimsPrincipal user, AppDbContext db,
        NotificationService notifications, CancellationToken ct) => ReplyAsync(id, form, UserId(user), true, db, notifications, ct);

    private static async Task<IResult> ReplyAsync(Guid id, ReplyForm form, Guid actorId, bool doctor, AppDbContext db,
        NotificationService notifications, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(form.Body) || form.Body.Trim().Length > 5000) return Results.BadRequest(new { message = "اكتب رسالة لا تتجاوز 5000 حرف." });
        var ticket = await db.SupportTickets.SingleOrDefaultAsync(x => x.Id == id && (doctor || x.StudentId == actorId), ct);
        if (ticket is null) return Results.NotFound();
        if (ticket.Status == "closed") return Results.Conflict(new { message = "هذه التذكرة مغلقة. أعد فتحها عبر طلب جديد." });
        var now = DateTimeOffset.UtcNow;
        var message = new SupportMessage { Id = Guid.NewGuid(), TicketId = id, SenderId = actorId, SenderRole = doctor ? "Doctor" : "Student", Body = form.Body.Trim(), CreatedAt = now };
        var oldStatus = ticket.Status;
        ticket.Status = doctor ? "replied" : "under_review"; ticket.UpdatedAt = now;
        var attachmentResult = await AddAttachmentAsync(form.File, ticket, message, actorId, db, ct);
        if (attachmentResult is not null) return attachmentResult;
        db.SupportMessages.Add(message);
        db.AuditEvents.Add(new AuditEvent { Id = Guid.NewGuid(), ActorUserId = actorId, Action = "support.message.created", EntityType = "support_ticket", EntityId = id, DetailsJson = JsonSerializer.Serialize(new { oldStatus, ticket.Status, doctor }), CreatedAt = now });
        await db.SaveChangesAsync(ct);
        var recipient = doctor ? ticket.StudentId : (Guid?)null;
        if (recipient is Guid student)
            await notifications.CreateAsync(student, $"support-reply:{message.Id}", "support", "رد جديد من الدعم", "New support reply", $"تم الرد على تذكرتك {ticket.ReferenceNumber}", $"Support replied to {ticket.ReferenceNumber}", $"/student/support/tickets/{id}", actorId, ct);
        return Results.Ok(new { message.Id, message.Body, message.SenderRole, message.CreatedAt,
            Attachments = await db.SupportAttachments.Where(x => x.MessageId == message.Id).Select(x => new { x.Id, x.FileName, x.ContentType, x.Length, DownloadUrl = $"/api/v1/support/attachments/{x.Id}" }).ToListAsync(ct) });
    }

    private static async Task<IResult> DoctorStatusAsync(Guid id, StatusRequest request, ClaimsPrincipal user, AppDbContext db,
        NotificationService notifications, CancellationToken ct)
    {
        if (!Statuses.Contains(request.Status)) return Results.BadRequest(new { message = "حالة التذكرة غير صالحة." });
        var ticket = await db.SupportTickets.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (ticket is null) return Results.NotFound();
        if (ticket.Status == "closed" && request.Status != "under_review") return Results.Conflict(new { message = "لا يمكن تغيير حالة التذكرة المغلقة إلا بإعادة فتحها للمراجعة." });
        var old = ticket.Status; var now = DateTimeOffset.UtcNow; ticket.Status = request.Status; ticket.UpdatedAt = now;
        ticket.ClosedAt = request.Status == "closed" ? now : null;
        if (ticket.AssignedDoctorId is null) ticket.AssignedDoctorId = UserId(user);
        db.AuditEvents.Add(new AuditEvent { Id = Guid.NewGuid(), ActorUserId = UserId(user), Action = "support.ticket.status_changed", EntityType = "support_ticket", EntityId = id, DetailsJson = JsonSerializer.Serialize(new { from = old, to = request.Status }), CreatedAt = now });
        await db.SaveChangesAsync(ct);
        await notifications.CreateAsync(ticket.StudentId, $"support-status:{id}:{now.ToUnixTimeMilliseconds()}", "support",
            "تحديث حالة تذكرة الدعم", "Support ticket updated", $"أصبحت حالة تذكرتك {ticket.ReferenceNumber}: {request.Status}", $"Ticket {ticket.ReferenceNumber} status: {request.Status}",
            $"/student/support/tickets/{id}", UserId(user), ct);
        return Results.Ok(TicketDto(ticket));
    }

    private static async Task<IResult?> AddAttachmentAsync(IFormFile? file, SupportTicket ticket, SupportMessage message, Guid actorId, AppDbContext db, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return null;
        if (file.Length > MaxAttachmentBytes || !AllowedTypes.Contains(file.ContentType) ||
            Path.GetFileName(file.FileName).Length > 180)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = ["يسمح بملف PDF أو JPG أو PNG بحد أقصى 10 ميجابايت."] });
        await using var stream = new MemoryStream(); await file.CopyToAsync(stream, ct);
        var bytes = stream.ToArray();
        var valid = file.ContentType switch
        {
            "application/pdf" => bytes.Length >= 5 && bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
            "image/jpeg" => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            "image/png" => bytes.Length >= 8 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            _ => false
        };
        if (!valid) return Results.BadRequest(new { message = "محتوى الملف لا يطابق نوعه." });
        db.SupportAttachments.Add(new SupportAttachment { Id = Guid.NewGuid(), TicketId = ticket.Id, MessageId = message.Id, UploadedBy = actorId,
            FileName = Path.GetFileName(file.FileName), ContentType = file.ContentType, Length = bytes.Length, Content = bytes });
        return null;
    }

    private static async Task<IResult> DownloadAttachmentAsync(Guid id, ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var query = db.SupportAttachments.AsNoTracking().Where(x => x.Id == id);
        if (!user.IsInRole("Doctor"))
        {
            if (!user.IsInRole("Student")) return Results.Forbid();
            var studentId = UserId(user);
            query = query.Where(x => db.SupportTickets.Any(t => t.Id == x.TicketId && t.StudentId == studentId));
        }
        var file = await query.Select(x => new { x.Content, x.FileName, x.ContentType }).SingleOrDefaultAsync(ct);
        if (file is null) return Results.NotFound();
        return Results.File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: false);
    }

    public sealed class CreateTicketForm { public string Subject { get; set; } = ""; public string Category { get; set; } = "general"; public string Body { get; set; } = ""; public IFormFile? File { get; set; } }
    public sealed class ReplyForm { public string Body { get; set; } = ""; public IFormFile? File { get; set; } }
    public sealed record StatusRequest(string Status);
}
