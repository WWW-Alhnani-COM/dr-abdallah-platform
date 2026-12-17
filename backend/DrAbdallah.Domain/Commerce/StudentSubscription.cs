namespace DrAbdallah.Domain.Commerce;

public sealed class StudentSubscription
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid CoursePlanId { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public string? PlanNameArSnapshot { get; set; }
    public string? PlanNameEnSnapshot { get; set; }
    public string Status { get; set; } = "active";
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
