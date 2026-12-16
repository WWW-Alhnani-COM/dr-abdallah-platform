namespace DrAbdallah.Domain.Commerce;

public sealed class PurchaseOrder
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string ItemType { get; set; } = "course";
    public Guid ItemId { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string? PlanNameArSnapshot { get; set; }
    public string? PlanNameEnSnapshot { get; set; }
    public int? PlanDurationMonthsSnapshot { get; set; }
    public string? PlanCoursesSnapshot { get; set; }
    public string Status { get; set; } = "pending_payment";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ApprovedAt { get; set; }
}
