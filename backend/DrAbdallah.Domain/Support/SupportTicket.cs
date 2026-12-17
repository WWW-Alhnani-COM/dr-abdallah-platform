namespace DrAbdallah.Domain.Support;

public sealed class SupportTicket
{
    public Guid Id { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public Guid StudentId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = "general";
    public string Status { get; set; } = "new";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ClosedAt { get; set; }
    public Guid? AssignedDoctorId { get; set; }
}
