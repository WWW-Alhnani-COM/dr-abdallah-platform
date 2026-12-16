namespace DrAbdallah.Domain.Academic;

public sealed class CourseEntitlement
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid CourseId { get; set; }
    public string SourceType { get; set; } = "course_purchase";
    public string Status { get; set; } = "active";
    public Guid? SourceReferenceId { get; set; }
    public DateTimeOffset StartsAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EndsAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
