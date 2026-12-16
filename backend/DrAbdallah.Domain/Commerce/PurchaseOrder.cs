namespace DrAbdallah.Domain.Commerce;

public sealed class PurchaseOrder
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string ItemType { get; set; } = "course";
    public Guid ItemId { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string? PlanSnapshotJson { get; set; }
    public string Status { get; set; } = "pending_payment";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ApprovedAt { get; set; }
}

public sealed record CoursePlanOrderSnapshot(
    string PlanCode,
    string NameAr,
    string NameEn,
    int DurationMonths,
    decimal Amount,
    string CurrencyCode,
    Guid[] CourseIds);
