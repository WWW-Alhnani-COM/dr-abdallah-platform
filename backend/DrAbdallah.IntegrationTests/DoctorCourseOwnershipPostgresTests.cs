using Xunit;
using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using DrAbdallah.Domain.Academic;
using DrAbdallah.Domain.Assessments;
using DrAbdallah.Infrastructure.Identity;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace DrAbdallah.IntegrationTests;

public sealed class DoctorCourseOwnershipPostgresTests : IClassFixture<PostgresApiFactory>
{
    private readonly PostgresApiFactory _factory;

    public DoctorCourseOwnershipPostgresTests(PostgresApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Doctor_endpoints_enforce_course_ownership_and_ownership_migration_can_roll_back_and_forward()
    {
        var data = await _factory.SeedAsync();
        using var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Add("X-Test-User", data.OwnerDoctorId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-Role", "Doctor");
        var ownerResponse = await client.GetAsync($"/api/v1/admin/courses/{data.OwnedCourseId}/homework");
        Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);

        client.DefaultRequestHeaders.Remove("X-Test-User");
        client.DefaultRequestHeaders.Add("X-Test-User", data.OtherDoctorId.ToString());
        var otherDoctorResponse = await client.GetAsync($"/api/v1/admin/courses/{data.OwnedCourseId}/homework");
        Assert.Equal(HttpStatusCode.Forbidden, otherDoctorResponse.StatusCode);

        var unassignedResponse = await client.GetAsync($"/api/v1/admin/courses/{data.UnassignedCourseId}/homework");
        Assert.Equal(HttpStatusCode.Forbidden, unassignedResponse.StatusCode);

        var otherDoctorPublish = await client.PostAsync($"/api/v1/admin/homework/{data.AssignmentId}/publish", content: null);
        Assert.Equal(HttpStatusCode.Forbidden, otherDoctorPublish.StatusCode);

        var otherDoctorReview = await client.PostAsJsonAsync(
            $"/api/v1/admin/homework/submissions/{data.SubmissionId}/review",
            new { decision = "revision", score = (decimal?)null, feedback = "يرجى التعديل" });
        Assert.Equal(HttpStatusCode.Forbidden, otherDoctorReview.StatusCode);

        client.DefaultRequestHeaders.Remove("X-Test-User");
        client.DefaultRequestHeaders.Add("X-Test-User", data.OwnerDoctorId.ToString());
        var ownerPublish = await client.PostAsync($"/api/v1/admin/homework/{data.AssignmentId}/publish", content: null);
        Assert.Equal(HttpStatusCode.OK, ownerPublish.StatusCode);

        // Verify the ownership migration was applied to the real PostgreSQL schema
        // and that seeded ownership values round-trip through PostgreSQL.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var appliedMigrations = await db.Database.GetAppliedMigrationsAsync();
            Assert.Contains(appliedMigrations, id => id.Contains("CourseDoctorOwnership", StringComparison.Ordinal));

            var owners = await db.Courses.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.OwnerDoctorId);
            Assert.Equal(data.OwnerDoctorId, owners[data.OwnedCourseId]);
            Assert.Equal(data.OtherDoctorId, owners[data.OtherCourseId]);
            Assert.Null(owners[data.UnassignedCourseId]);

            // Exercise the actual EF migration Down and Up paths against PostgreSQL.
            // This is intentionally performed after all ownership assertions because
            // rolling the column back removes the test ownership values.
            var migrator = scope.ServiceProvider
                .GetRequiredService<Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade>()
                .GetService<IMigrator>();
            await migrator.MigrateAsync("202612160007_AssessmentsAndHomework");

            await using var connection = new NpgsqlConnection(db.Database.GetConnectionString());
            await connection.OpenAsync();
            await using (var columnCheck = new NpgsqlCommand("""
                SELECT COUNT(*)
                FROM information_schema.columns
                WHERE table_schema = current_schema()
                  AND table_name = 'courses'
                  AND column_name = 'owner_doctor_id'
                """, connection))
            {
                Assert.Equal(0L, (long)(await columnCheck.ExecuteScalarAsync())!);
            }

            await migrator.MigrateAsync("202612170008_CourseDoctorOwnership");
            await using (var columnCheck = new NpgsqlCommand("""
                SELECT COUNT(*)
                FROM information_schema.columns
                WHERE table_schema = current_schema()
                  AND table_name = 'courses'
                  AND column_name = 'owner_doctor_id'
                """, connection))
            {
                Assert.Equal(1L, (long)(await columnCheck.ExecuteScalarAsync())!);
            }
        }
    }
}

public sealed class PostgresApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _schema = "it_" + Guid.NewGuid().ToString("N");
    private readonly string _adminConnectionString =
        Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION")
        ?? "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres";

    public string TestConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        if (!string.IsNullOrWhiteSpace(TestConnectionString)) return;
        var adminBuilder = new NpgsqlConnectionStringBuilder(_adminConnectionString);
        await using var connection = new NpgsqlConnection(adminBuilder.ConnectionString);
        await connection.OpenAsync();
        await using (var command = new NpgsqlCommand($"CREATE SCHEMA \"{_schema}\"", connection))
            await command.ExecuteNonQueryAsync();

        adminBuilder.SearchPath = _schema;
        TestConnectionString = adminBuilder.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", TestConnectionString);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = TestConnectionString,
                ["Database:ApplyMigrationsOnStartup"] = "true"
            }));

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = HeaderTestAuthHandler.Scheme;
                options.DefaultChallengeScheme = HeaderTestAuthHandler.Scheme;
                options.DefaultForbidScheme = HeaderTestAuthHandler.Scheme;
                options.DefaultScheme = HeaderTestAuthHandler.Scheme;
            }).AddScheme<AuthenticationSchemeOptions, HeaderTestAuthHandler>(
                HeaderTestAuthHandler.Scheme, _ => { });
        });
    }

    public async Task<SeededOwnershipData> SeedAsync()
    {
        if (string.IsNullOrWhiteSpace(TestConnectionString))
            await InitializeAsync();
        using var client = CreateClient(); // Starts the API and applies all migrations to this test schema.
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var doctorRole = await db.Roles.SingleAsync(x => x.NormalizedName == "DOCTOR");
        var studentRole = await db.Roles.SingleAsync(x => x.NormalizedName == "STUDENT");
        var owner = NewUser("owner-doctor");
        var other = NewUser("other-doctor");
        var student = NewUser("test-student");
        db.Users.AddRange(owner, other, student);
        await db.SaveChangesAsync();

        db.UserRoles.AddRange(
            new IdentityUserRole<Guid> { UserId = owner.Id, RoleId = doctorRole.Id },
            new IdentityUserRole<Guid> { UserId = other.Id, RoleId = doctorRole.Id },
            new IdentityUserRole<Guid> { UserId = student.Id, RoleId = studentRole.Id });

        var gradeId = Guid.Parse("11111111-1111-4111-8111-111111111111");
        var ownedCourse = NewCourse("owner-course", gradeId, owner.Id);
        var otherCourse = NewCourse("other-course", gradeId, other.Id);
        var unassignedCourse = NewCourse("unassigned-course", gradeId, null);
        db.Courses.AddRange(ownedCourse, otherCourse, unassignedCourse);

        var assignment = new HomeworkAssignment
        {
            Id = Guid.NewGuid(), CourseId = ownedCourse.Id,
            TitleAr = "واجب", TitleEn = "Homework",
            InstructionsAr = "تعليمات", InstructionsEn = "Instructions",
            AttemptLimit = 2, MaxScore = 10
        };
        db.HomeworkAssignments.Add(assignment);
        var submission = new HomeworkSubmission
        {
            Id = Guid.NewGuid(), AssignmentId = assignment.Id, StudentId = student.Id,
            AttemptNumber = 1, TextContent = "Answer", Status = "awaiting_grading"
        };
        db.HomeworkSubmissions.Add(submission);
        await db.SaveChangesAsync();

        return new SeededOwnershipData(owner.Id, other.Id, ownedCourse.Id, otherCourse.Id, unassignedCourse.Id, assignment.Id, submission.Id);
    }

    private static ApplicationUser NewUser(string prefix)
    {
        var id = Guid.NewGuid();
        return new ApplicationUser
        {
            Id = id,
            UserName = prefix + "-" + id.ToString("N"),
            NormalizedUserName = (prefix + "-" + id.ToString("N")).ToUpperInvariant(),
            Email = prefix + "-" + id.ToString("N") + "@example.test",
            NormalizedEmail = (prefix + "-" + id.ToString("N") + "@example.test").ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString("N"),
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
    }

    private static Course NewCourse(string slug, Guid gradeId, Guid? ownerId) => new()
    {
        Id = Guid.NewGuid(), GradeId = gradeId, OwnerDoctorId = ownerId,
        Slug = slug, TitleAr = "كورس " + slug, TitleEn = "Course " + slug, Status = "draft"
    };

    public new async Task DisposeAsync()
    {
        base.Dispose();
        var builder = new NpgsqlConnectionStringBuilder(_adminConnectionString) { SearchPath = "public" };
        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP SCHEMA IF EXISTS \"{_schema}\" CASCADE", connection);
        await command.ExecuteNonQueryAsync();
    }
}

public sealed record SeededOwnershipData(
    Guid OwnerDoctorId, Guid OtherDoctorId, Guid OwnedCourseId, Guid OtherCourseId,
    Guid UnassignedCourseId, Guid AssignmentId, Guid SubmissionId);

public sealed class HeaderTestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Scheme = "IntegrationTest";

    public HeaderTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var userId = Request.Headers["X-Test-User"].ToString();
        var role = Request.Headers["X-Test-Role"].ToString();
        if (!Guid.TryParse(userId, out _) || string.IsNullOrWhiteSpace(role))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, "PostgreSQL integration test"),
            new Claim(ClaimTypes.Role, role)
        };
        var identity = new ClaimsIdentity(claims, Scheme, ClaimTypes.Name, ClaimTypes.Role);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
