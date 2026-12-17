namespace DrAbdallah.Domain.Achievements;

public sealed class StudentBadgeAward
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string BadgeCode { get; set; } = string.Empty;
    public DateTimeOffset AwardedAt { get; set; } = DateTimeOffset.UtcNow;
    public string EvidenceJson { get; set; } = "{}";
}
