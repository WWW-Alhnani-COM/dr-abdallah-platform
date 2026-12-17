namespace DrAbdallah.Domain.Media;

public sealed class VideoProcessingJob
{
    public Guid Id { get; set; }
    public Guid UploadSessionId { get; set; }
    public string Status { get; set; } = "pending";
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
