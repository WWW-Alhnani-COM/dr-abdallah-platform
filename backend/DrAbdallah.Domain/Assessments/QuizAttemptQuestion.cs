namespace DrAbdallah.Domain.Assessments;

public sealed class QuizAttemptQuestion
{
    public Guid Id { get; set; }
    public Guid AttemptId { get; set; }
    public Guid SourceQuestionId { get; set; }
    public string QuestionType { get; set; } = string.Empty;
    public string TextAr { get; set; } = string.Empty;
    public string TextEn { get; set; } = string.Empty;
    public string OptionsSnapshotJson { get; set; } = "[]";
    public Guid? CorrectOptionId { get; set; }
    public string? CorrectAnswerText { get; set; }
    public string? ExplanationAr { get; set; }
    public string? ExplanationEn { get; set; }
    public decimal Score { get; set; }
    public int SortOrder { get; set; }
    public bool IsRequired { get; set; } = true;
}
