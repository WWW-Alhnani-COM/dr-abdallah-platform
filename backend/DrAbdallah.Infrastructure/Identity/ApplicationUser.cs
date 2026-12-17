using Microsoft.AspNetCore.Identity;

namespace DrAbdallah.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string LanguageCode { get; set; } = "ar";
    public string? FullName { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Governorate { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
