namespace DrAbdallah.Domain.Media;

public sealed class MediaChunk
{
    public Guid Id { get; set; }
    public Guid? UploadSessionId { get; set; }
    public Guid? AssetId { get; set; }
    public int ChunkIndex { get; set; }
    public byte[] Data { get; set; } = [];
    public int ByteLength { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
