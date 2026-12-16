namespace DrAbdallah.Domain.Assessments;

public sealed class QuizAnswer
{
    public Guid Id { get; set; }
    public Guid AttemptQuestionId { get; set; }
    public string? AnswerText { get; set; }
    public Guid? SelectedOptionId { get; set; }
    public decimal? AwardedScore { get; set; }
    public string? ManualFeedback { get; set; }
    public bool IsManuallyGraded { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
