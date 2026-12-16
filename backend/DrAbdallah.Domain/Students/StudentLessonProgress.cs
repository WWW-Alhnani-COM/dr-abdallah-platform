namespace DrAbdallah.Domain.Students;

public sealed class StudentLessonProgress
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid LessonId { get; set; }
    public int WatchedSeconds { get; set; }
    public int LastPositionSeconds { get; set; }
    public bool IsCompleted { get; set; }
    public DateTimeOffset LastViewedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
}
