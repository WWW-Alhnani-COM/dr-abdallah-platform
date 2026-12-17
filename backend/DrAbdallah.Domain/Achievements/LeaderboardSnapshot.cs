namespace DrAbdallah.Domain.Achievements;

public sealed class LeaderboardSnapshot
{
    public Guid Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public Guid StudentId { get; set; }
    public decimal MetricValue { get; set; }
    public int Rank { get; set; }
    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;
}
