namespace DrAbdallah.Domain.Achievements;

public sealed class PublicProfileConsent
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string PolicyVersion { get; set; } = string.Empty;
    public bool DisplayNameAllowed { get; set; }
    public bool AvatarAllowed { get; set; }
    public bool GuardianApprovalVerified { get; set; }
    public DateTimeOffset GrantedAt { get; set; }
    public DateTimeOffset? WithdrawnAt { get; set; }
    public string? WithdrawalReason { get; set; }
}
