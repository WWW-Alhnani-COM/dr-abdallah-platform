namespace DrAbdallah.Infrastructure.Identity;

public sealed class EmailOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string? FromAddress { get; set; }
    public string? FromName { get; set; } = "Dr Abdallah";
    public bool EnableSsl { get; set; } = true;
}
