namespace DrAbdallah.Domain.Media;

public sealed class MediaAsset
{
    public Guid Id { get; set; }
    public Guid LessonId { get; set; }
    public Guid? ParentAssetId { get; set; }
    public int Version { get; set; }
    public string Kind { get; set; } = "source";
    public int? RenditionHeight { get; set; }
    public int? SegmentIndex { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long ByteLength { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public string Status { get; set; } = "processing";
    public bool IsPublished { get; set; }
    public string? ManifestText { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
