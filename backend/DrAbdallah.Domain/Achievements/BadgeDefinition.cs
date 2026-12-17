namespace DrAbdallah.Domain.Achievements;

public sealed class BadgeDefinition
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string RuleType { get; set; } = string.Empty;
    public int Threshold { get; set; }
    public bool IsActive { get; set; } = true;
}
