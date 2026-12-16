namespace DrAbdallah.Domain.Assessments;

public sealed class Quiz
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid? LessonId { get; set; }
    public string TitleAr { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string? DescriptionAr { get; set; }
    public string? DescriptionEn { get; set; }
    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public int TimeLimitMinutes { get; set; }
    public int AttemptLimit { get; set; }
    public decimal PassingScorePercent { get; set; }
    public bool RandomizeQuestions { get; set; }
    public bool RevealAnswersAfterSubmission { get; set; }
    public bool ShowResultsImmediately { get; set; }
    public DateTimeOffset? ResultsReleasedAt { get; set; }
    public bool IsPublished { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
