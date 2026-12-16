namespace DrAbdallah.Domain.Academic;

public sealed class Course
{
    public Guid Id { get; set; }
    public Guid GradeId { get; set; }
    public Guid? OwnerDoctorId { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string TitleAr { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string? DescriptionAr { get; set; }
    public string? DescriptionEn { get; set; }
    public string? CoverStorageKey { get; set; }
    public string Status { get; set; } = "draft";
    public bool IsPurchasable { get; set; }
    public decimal? PriceAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
