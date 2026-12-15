namespace DrAbdallah.Infrastructure.Identity;

public interface IAppEmailSender
{
    Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
