namespace DrAbdallah.Domain.Assessments;

public sealed class QuizQuestionOption
{
    public Guid Id { get; set; }
    public Guid QuestionId { get; set; }
    public string TextAr { get; set; } = string.Empty;
    public string TextEn { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int SortOrder { get; set; }
}
