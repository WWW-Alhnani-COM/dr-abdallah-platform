using Microsoft.AspNetCore.Identity;

namespace DrAbdallah.Domain.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
