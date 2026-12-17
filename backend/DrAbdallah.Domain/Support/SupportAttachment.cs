namespace DrAbdallah.Domain.Support;

public sealed class SupportAttachment
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public Guid MessageId { get; set; }
    public Guid UploadedBy { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long Length { get; set; }
    public byte[] Content { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
