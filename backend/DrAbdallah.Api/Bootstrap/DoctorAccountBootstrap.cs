using DrAbdallah.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace DrAbdallah.Api.Bootstrap;

/// <summary>
/// Creates the first Doctor account only when explicitly enabled through deployment
/// configuration. This is a startup operation, not a publicly reachable endpoint.
/// </summary>
public static class DoctorAccountBootstrap
{
    private const string DoctorRole = "Doctor";

    public static async Task RunAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("Bootstrap:Doctor:Enabled"))
            return;

        var email = configuration["Bootstrap:Doctor:Email"]?.Trim();
        var password = configuration["Bootstrap:Doctor:Password"];
        var fullName = configuration["Bootstrap:Doctor:FullName"]?.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Doctor bootstrap is enabled, but Bootstrap:Doctor:Email or Bootstrap:Doctor:Password is missing.");
        }

        await using var scope = services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("DoctorAccountBootstrap");

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            if (!await userManager.IsInRoleAsync(existingUser, DoctorRole))
            {
                throw new InvalidOperationException(
                    "Doctor bootstrap refused: the configured email already belongs to an account without the Doctor role.");
            }

            logger.LogInformation("Doctor bootstrap skipped because the configured Doctor account already exists.");
            return;
        }

        if (!await roleManager.RoleExistsAsync(DoctorRole))
        {
            throw new InvalidOperationException(
                "Doctor bootstrap cannot continue because the Doctor role does not exist.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = string.IsNullOrWhiteSpace(fullName) ? email : fullName
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(error => error.Code));
            throw new InvalidOperationException(
                $"Doctor bootstrap could not create the account. Identity validation errors: {errors}");
        }

        var roleResult = await userManager.AddToRoleAsync(user, DoctorRole);
        if (!roleResult.Succeeded)
        {
            var rollbackResult = await userManager.DeleteAsync(user);
            var rollbackStatus = rollbackResult.Succeeded ? "The newly created account was rolled back." : "The newly created account could not be rolled back; manual cleanup is required.";
            var errors = string.Join("; ", roleResult.Errors.Select(error => error.Code));
            throw new InvalidOperationException(
                $"Doctor bootstrap could not assign the Doctor role. {rollbackStatus} Identity errors: {errors}");
        }

        logger.LogInformation("The initial Doctor account was created successfully.");
    }
}
