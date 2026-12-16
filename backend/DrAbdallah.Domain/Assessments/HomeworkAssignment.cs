namespace DrAbdallah.Domain.Assessments;

public sealed class HomeworkAssignment
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid? LessonId { get; set; }
    public string TitleAr { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string InstructionsAr { get; set; } = string.Empty;
    public string InstructionsEn { get; set; } = string.Empty;
    public DateTimeOffset? DueAt { get; set; }
    public int AttemptLimit { get; set; }
    public bool AllowLateSubmission { get; set; }
    public decimal MaxScore { get; set; }
    public bool IsPublished { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
