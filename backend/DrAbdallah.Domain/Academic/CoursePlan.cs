namespace DrAbdallah.Domain.Academic;

public sealed class CoursePlan
{
    public Guid Id { get; set; }
    public string PlanCode { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public int DurationMonths { get; set; }
    public decimal? PriceAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public bool IsActive { get; set; } = true;
}
