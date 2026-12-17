namespace DrAbdallah.Domain.Assessments;

public sealed class QuizQuestion
{
    public Guid Id { get; set; }
    public Guid QuizId { get; set; }
    public string QuestionType { get; set; } = "multiple_choice";
    public string TextAr { get; set; } = string.Empty;
    public string TextEn { get; set; } = string.Empty;
    public string? CorrectAnswerText { get; set; }
    public string? ExplanationAr { get; set; }
    public string? ExplanationEn { get; set; }
    public decimal Score { get; set; }
    public int SortOrder { get; set; }
    public bool IsRequired { get; set; } = true;
}
