using DrAbdallah.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.MapHealthChecks("/health");
app.MapOpenApi();

app.MapGet("/", () => Results.Ok(new
{
    name = "Dr Abdallah API",
    status = "running",
    version = "0.2.0"
}));

app.MapGet("/api/v1/meta", () => Results.Ok(new
{
    apiVersion = "v1",
    platform = "Dr Abdallah",
    defaultLanguage = "ar",
    supportedLanguages = new[] { "ar", "en" }
}));

app.Run();

public partial class Program { }
