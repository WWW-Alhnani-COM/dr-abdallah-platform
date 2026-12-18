namespace DrAbdallah.Domain.Academic;

public sealed class CourseLesson
{
    public Course Course { get; set; } = null!;
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public string TitleAr { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string? DescriptionAr { get; set; }
    public string? DescriptionEn { get; set; }
    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
    public Guid? ActiveVideoAssetId { get; set; }
    public string? ScreenPalVideoId { get; set; }
    public DateTimeOffset? AvailableAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
