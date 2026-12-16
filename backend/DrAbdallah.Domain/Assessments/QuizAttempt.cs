namespace DrAbdallah.Domain.Assessments;

public sealed class QuizAttempt
{
    public Guid Id { get; set; }
    public Guid QuizId { get; set; }
    public Quiz Quiz { get; set; } = null!;
    public Guid StudentId { get; set; }
    public int AttemptNumber { get; set; }
    public string Status { get; set; } = "in_progress";
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? GradedAt { get; set; }
    public decimal? Score { get; set; }
    public decimal MaxScore { get; set; }
    public bool? IsPassed { get; set; }
}
