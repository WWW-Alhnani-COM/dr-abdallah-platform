namespace DrAbdallah.Domain.Assessments;

public sealed class HomeworkSubmission
{
    public Guid Id { get; set; }
    public Guid AssignmentId { get; set; }
    public HomeworkAssignment Assignment { get; set; } = null!;
    public Guid StudentId { get; set; }
    public int AttemptNumber { get; set; }
    public string? TextContent { get; set; }
    public string Status { get; set; } = "submitted";
    public bool IsLate { get; set; }
    public decimal? Score { get; set; }
    public string? Feedback { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReviewedAt { get; set; }
}
