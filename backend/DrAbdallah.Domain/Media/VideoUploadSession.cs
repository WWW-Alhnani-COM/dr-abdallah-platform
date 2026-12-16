namespace DrAbdallah.Domain.Media;

public sealed class VideoUploadSession
{
    public Guid Id { get; set; }
    public Guid LessonId { get; set; }
    public Guid DoctorId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "video/mp4";
    public long TotalBytes { get; set; }
    public string? ExpectedSha256 { get; set; }
    public int ChunkSize { get; set; }
    public int ExpectedChunkCount { get; set; }
    public string Status { get; set; } = "uploading";
    public Guid? SourceAssetId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
}
