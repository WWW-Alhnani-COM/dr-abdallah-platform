namespace DrAbdallah.Domain.Commerce;

public sealed class PaymentSubmission
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public PurchaseOrder Order { get; set; } = null!;
    public string MethodCode { get; set; } = string.Empty;
    public string TransferReference { get; set; } = string.Empty;
    public string Status { get; set; } = "awaiting_evidence";
    public Guid? EvidenceFileId { get; set; }
    public string? DoctorNote { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
