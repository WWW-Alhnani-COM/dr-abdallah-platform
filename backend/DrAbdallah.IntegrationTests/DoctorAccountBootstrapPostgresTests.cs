using DrAbdallah.Api.Bootstrap;
using DrAbdallah.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DrAbdallah.IntegrationTests;

public sealed class DoctorAccountBootstrapPostgresTests : IClassFixture<PostgresApiFactory>
{
    private readonly PostgresApiFactory _factory;

    public DoctorAccountBootstrapPostgresTests(PostgresApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Bootstrap_creates_doctor_and_is_idempotent_without_resetting_password()
    {
        await _factory.SeedAsync();
        var email = $"bootstrap-{Guid.NewGuid():N}@example.test";
        var firstPassword = "TemporaryAdmin123";
        var configuration = CreateConfiguration(email, firstPassword);

        await DoctorAccountBootstrap.RunAsync(_factory.Services, configuration);

        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);

        Assert.NotNull(user);
        Assert.True(await users.IsInRoleAsync(user!, "Doctor"));
        Assert.True(await users.CheckPasswordAsync(user!, firstPassword));

        // A second run must not reset credentials or mutate an existing Doctor account.
        var secondConfiguration = CreateConfiguration(email, "DifferentPassword456");
        await DoctorAccountBootstrap.RunAsync(_factory.Services, secondConfiguration);

        user = await users.FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.True(await users.CheckPasswordAsync(user!, firstPassword));
        Assert.False(await users.CheckPasswordAsync(user!, "DifferentPassword456"));
    }

    [Fact]
    public async Task Bootstrap_refuses_to_promote_an_existing_non_doctor_account()
    {
        await _factory.SeedAsync();
        var email = $"student-{Guid.NewGuid():N}@example.test";

        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var student = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        var create = await users.CreateAsync(student, "StudentPassword123");
        Assert.True(create.Succeeded);
        Assert.True(await roles.RoleExistsAsync("Student"));
        Assert.True((await users.AddToRoleAsync(student, "Student")).Succeeded);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DoctorAccountBootstrap.RunAsync(
                _factory.Services,
                CreateConfiguration(email, "AnotherPassword123")));

        Assert.Contains("without the Doctor role", exception.Message);
        Assert.False(await users.IsInRoleAsync(student, "Doctor"));
    }

    [Fact]
    public async Task Bootstrap_is_disabled_by_default()
    {
        await _factory.SeedAsync();
        var email = $"disabled-{Guid.NewGuid():N}@example.test";
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Bootstrap:Doctor:Email"] = email,
                ["Bootstrap:Doctor:Password"] = "TemporaryAdmin123"
            })
            .Build();

        await DoctorAccountBootstrap.RunAsync(_factory.Services, configuration);

        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Null(await users.FindByEmailAsync(email));
    }

    private static IConfiguration CreateConfiguration(string email, string password) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Bootstrap:Doctor:Enabled"] = "true",
                ["Bootstrap:Doctor:Email"] = email,
                ["Bootstrap:Doctor:Password"] = password,
                ["Bootstrap:Doctor:FullName"] = "Integration Test Doctor"
            })
            .Build();
}
