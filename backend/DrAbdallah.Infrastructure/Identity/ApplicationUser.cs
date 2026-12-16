using Microsoft.AspNetCore.Identity;

namespace DrAbdallah.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string LanguageCode { get; set; } = "ar";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
