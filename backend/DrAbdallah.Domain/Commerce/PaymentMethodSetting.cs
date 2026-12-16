namespace DrAbdallah.Domain.Commerce;

public sealed class PaymentMethodSetting
{
    public Guid Id { get; set; }
    public string MethodCode { get; set; } = string.Empty;
    public string DisplayNameAr { get; set; } = string.Empty;
    public string DisplayNameEn { get; set; } = string.Empty;
    public string? AccountName { get; set; }
    public string? AccountIdentifier { get; set; }
    public string? InstructionsAr { get; set; }
    public string? InstructionsEn { get; set; }
    public bool IsEnabled { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
