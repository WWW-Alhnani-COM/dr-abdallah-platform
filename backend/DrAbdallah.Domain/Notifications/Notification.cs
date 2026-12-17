namespace DrAbdallah.Domain.Notifications;

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public string Type { get; set; } = "system";
    public string TitleAr { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string BodyAr { get; set; } = string.Empty;
    public string BodyEn { get; set; } = string.Empty;
    public string? TargetUrl { get; set; }
    public Guid? ActorUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReadAt { get; set; }
    public DateTimeOffset? PushSentAt { get; set; }
    public DateTimeOffset? PushNextAttemptAt { get; set; }
    public int PushAttemptCount { get; set; }
    public string PushStatus { get; set; } = "pending";
    public string? PushLastError { get; set; }
}
