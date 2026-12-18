using System.Net;
using System.Text.Json;
using Xunit;

namespace DrAbdallah.IntegrationTests;

public sealed class AuthenticationRoleContractPostgresTests : IClassFixture<PostgresApiFactory>
{
    private readonly PostgresApiFactory _factory;

    public AuthenticationRoleContractPostgresTests(PostgresApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Current_user_returns_authoritative_roles_and_workspace_apis_reject_the_other_role()
    {
        var data = await _factory.SeedAsync();

        using var doctor = _factory.CreateClient();
        doctor.DefaultRequestHeaders.Add("X-Test-User", data.OwnerDoctorId.ToString());
        doctor.DefaultRequestHeaders.Add("X-Test-Role", "Doctor");

        var doctorIdentity = await doctor.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, doctorIdentity.StatusCode);
        using (var payload = JsonDocument.Parse(await doctorIdentity.Content.ReadAsStringAsync()))
        {
            var roles = payload.RootElement.GetProperty("roles").EnumerateArray()
                .Select(role => role.GetString()).ToArray();
            Assert.Contains("Doctor", roles);
            Assert.DoesNotContain("Student", roles);
        }

        Assert.Equal(HttpStatusCode.Forbidden,
            (await doctor.GetAsync("/api/v1/student/courses")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await doctor.GetAsync("/api/v1/admin/courses")).StatusCode);

        using var student = _factory.CreateClient();
        student.DefaultRequestHeaders.Add("X-Test-User", data.StudentId.ToString());
        student.DefaultRequestHeaders.Add("X-Test-Role", "Student");

        var studentIdentity = await student.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, studentIdentity.StatusCode);
        using (var payload = JsonDocument.Parse(await studentIdentity.Content.ReadAsStringAsync()))
        {
            var roles = payload.RootElement.GetProperty("roles").EnumerateArray()
                .Select(role => role.GetString()).ToArray();
            Assert.Contains("Student", roles);
            Assert.DoesNotContain("Doctor", roles);
        }

        Assert.Equal(HttpStatusCode.OK,
            (await student.GetAsync("/api/v1/student/courses")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await student.GetAsync("/api/v1/admin/courses")).StatusCode);
    }
}
