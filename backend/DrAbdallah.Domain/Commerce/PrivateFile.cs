namespace DrAbdallah.Domain.Commerce;

public sealed class PrivateFile
{
    public Guid Id { get; set; }
    public Guid OwnerUserId { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long ByteLength { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public string Status { get; set; } = "ready";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
