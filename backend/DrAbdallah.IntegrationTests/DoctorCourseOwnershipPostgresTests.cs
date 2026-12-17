using Xunit;
using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using DrAbdallah.Domain.Academic;
using DrAbdallah.Domain.Assessments;
using DrAbdallah.Domain.Commerce;
using DrAbdallah.Domain.Media;
using DrAbdallah.Infrastructure.Identity;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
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
    public async Task Doctor_endpoints_enforce_course_ownership_and_ownership_migration_is_applied()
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

        var otherDoctorResources = await client.GetAsync($"/api/v1/admin/lessons/{data.LessonId}/resources");
        Assert.Equal(HttpStatusCode.Forbidden, otherDoctorResources.StatusCode);

        var otherDoctorResourcePublish = await client.PostAsync($"/api/v1/admin/resources/{data.ResourceId}/publish", content: null);
        Assert.Equal(HttpStatusCode.Forbidden, otherDoctorResourcePublish.StatusCode);

        var otherDoctorUploadStatus = await client.GetAsync($"/api/v1/admin/videos/uploads/{data.UploadId}");
        Assert.Equal(HttpStatusCode.Forbidden, otherDoctorUploadStatus.StatusCode);

        var otherDoctorVideoPublish = await client.PostAsync($"/api/v1/admin/videos/assets/{data.AssetId}/publish", content: null);
        Assert.Equal(HttpStatusCode.Forbidden, otherDoctorVideoPublish.StatusCode);

        client.DefaultRequestHeaders.Remove("X-Test-User");
        client.DefaultRequestHeaders.Add("X-Test-User", data.OwnerDoctorId.ToString());
        var ownerPublish = await client.PostAsync($"/api/v1/admin/homework/{data.AssignmentId}/publish", content: null);
        Assert.Equal(HttpStatusCode.OK, ownerPublish.StatusCode);

        // Exercise real concurrent student requests against PostgreSQL. Quiz starts
        // must produce one attempt; homework submissions must never exceed the limit.
        using var studentClient = _factory.CreateClient();
        studentClient.DefaultRequestHeaders.Add("X-Test-User", data.StudentId.ToString());
        studentClient.DefaultRequestHeaders.Add("X-Test-Role", "Student");

        var quizResponses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            studentClient.PostAsync($"/api/v1/student/quizzes/{data.QuizId}/attempts", content: null)));
        Assert.Contains(quizResponses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.All(quizResponses, response => Assert.Contains(response.StatusCode,
            new[] { HttpStatusCode.Created, HttpStatusCode.OK, HttpStatusCode.Conflict }));

        var homeworkResponses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            studentClient.PostAsJsonAsync($"/api/v1/student/homework/{data.AssignmentId}/submissions",
                new { textContent = "Concurrent submission" })));
        Assert.Contains(homeworkResponses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.All(homeworkResponses, response => Assert.Contains(response.StatusCode,
            new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await db.QuizAttempts.CountAsync(x => x.QuizId == data.QuizId && x.StudentId == data.StudentId));
            Assert.Equal(2, await db.HomeworkSubmissions.CountAsync(x => x.AssignmentId == data.AssignmentId && x.StudentId == data.StudentId));
        }

        // Race more than five valid attachments against the same submission.
        // Serialization conflicts are retried in later batches; the persisted count
        // must stop exactly at the configured five-file cap.
        var pngSignature = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        for (var batch = 0; batch < 8; batch++)
        {
            var uploadResponses = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Put, $"/api/v1/student/homework/submissions/{data.SubmissionId}/files");
                request.Content = new ByteArrayContent(pngSignature);
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                return await studentClient.SendAsync(request);
            }));
            Assert.All(uploadResponses, response => Assert.Contains(response.StatusCode,
                new[] { HttpStatusCode.OK, HttpStatusCode.BadRequest, HttpStatusCode.Conflict }));

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var attachmentCount = await db.HomeworkSubmissionFiles.CountAsync(x => x.SubmissionId == data.SubmissionId);
            if (attachmentCount == 5) break;
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(5, await db.HomeworkSubmissionFiles.CountAsync(x => x.SubmissionId == data.SubmissionId));
        }

        using (var overflowRequest = new HttpRequestMessage(
            HttpMethod.Put, $"/api/v1/student/homework/submissions/{data.SubmissionId}/files"))
        {
            overflowRequest.Content = new ByteArrayContent(pngSignature);
            overflowRequest.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            var overflowResponse = await studentClient.SendAsync(overflowRequest);
            Assert.Equal(HttpStatusCode.BadRequest, overflowResponse.StatusCode);
        }

        // Verify pagination envelopes, stable page sizes, and total counts for
        // student and doctor assessment/homework listing endpoints.
        await AssertPagedResponseAsync(
            await studentClient.GetAsync($"/api/v1/student/courses/{data.OwnedCourseId}/homework?page=1&pageSize=1"), 1);
        await AssertPagedResponseAsync(
            await studentClient.GetAsync($"/api/v1/student/courses/{data.OwnedCourseId}/quizzes?page=1&pageSize=1"), 1);
        await AssertPagedResponseAsync(
            await client.GetAsync($"/api/v1/admin/courses/{data.OwnedCourseId}/homework?page=1&pageSize=1"), 1);
        await AssertPagedResponseAsync(
            await client.GetAsync($"/api/v1/admin/homework/{data.AssignmentId}/submissions?page=1&pageSize=1"), 2);
        await AssertPagedResponseAsync(
            await client.GetAsync($"/api/v1/admin/courses/{data.OwnedCourseId}/quizzes?page=1&pageSize=1"), 1);
        await AssertPagedResponseAsync(
            await client.GetAsync($"/api/v1/admin/quizzes/{data.QuizId}/attempts?page=1&pageSize=1"), 1);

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


        }
    }

    [Fact]
    public async Task Manual_payment_lifecycle_is_postgres_atomic_and_grants_course_access_once()
    {
        var data = await _factory.SeedAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var course = await db.Courses.SingleAsync(x => x.Id == data.OtherCourseId);
        course.Status = "published";
        course.IsPurchasable = true;
        course.PriceAmount = 125m;
        course.CurrencyCode = "YER";

        var rejectedCourse = await db.Courses.SingleAsync(x => x.Id == data.UnassignedCourseId);
        rejectedCourse.Status = "published";
        rejectedCourse.IsPurchasable = true;
        rejectedCourse.PriceAmount = 75m;
        rejectedCourse.CurrencyCode = "YER";

        db.PaymentMethodSettings.Add(new PaymentMethodSetting
        {
            Id = Guid.NewGuid(), MethodCode = "instapay",
            DisplayNameAr = "إنستاباي", DisplayNameEn = "InstaPay",
            AccountIdentifier = "integration-test-account", IsEnabled = true
        });
        await db.SaveChangesAsync();

        using var student = _factory.CreateClient();
        student.DefaultRequestHeaders.Add("X-Test-User", data.StudentId.ToString());
        student.DefaultRequestHeaders.Add("X-Test-Role", "Student");

        var orderResponse = await student.PostAsync($"/api/v1/student/orders/course/{data.OtherCourseId}", content: null);
        Assert.Equal(HttpStatusCode.Created, orderResponse.StatusCode);
        var orderId = await ReadGuidPropertyAsync(orderResponse, "id");

        var submissionResponses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            student.PostAsJsonAsync($"/api/v1/student/orders/{orderId}/payment-submissions",
                new { methodCode = "instapay", transferReference = "TEST-TRANSFER-001" })));
        Assert.All(submissionResponses, response => Assert.Contains(response.StatusCode,
            new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));
        var createdResponse = submissionResponses.First(x => x.StatusCode == HttpStatusCode.Created);
        var submissionId = await ReadGuidPropertyAsync(createdResponse, "id");

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await verifyDb.PaymentSubmissions.CountAsync(x =>
                x.OrderId == orderId && x.Status == "awaiting_evidence"));
        }

        var pngSignature = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        var evidenceUploadResponses = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            using var upload = new HttpRequestMessage(HttpMethod.Put,
                $"/api/v1/student/payment-submissions/{submissionId}/evidence");
            upload.Content = new ByteArrayContent(pngSignature);
            upload.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return await student.SendAsync(upload);
        }));
        Assert.Contains(evidenceUploadResponses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.All(evidenceUploadResponses, response => Assert.Contains(response.StatusCode,
            new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));

        using var doctor = _factory.CreateClient();
        doctor.DefaultRequestHeaders.Add("X-Test-User", data.OtherDoctorId.ToString());
        doctor.DefaultRequestHeaders.Add("X-Test-Role", "Doctor");

        var evidenceResponse = await doctor.GetAsync($"/api/v1/admin/payments/submissions/{submissionId}/evidence");
        Assert.Equal(HttpStatusCode.OK, evidenceResponse.StatusCode);
        Assert.True(evidenceResponse.Headers.CacheControl?.Private);
        Assert.True(evidenceResponse.Headers.CacheControl?.NoStore);
        Assert.Equal(pngSignature, await evidenceResponse.Content.ReadAsByteArrayAsync());

        var approvalResponses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            doctor.PostAsJsonAsync($"/api/v1/admin/payments/submissions/{submissionId}/approve",
                new { note = "Verified in PostgreSQL integration test" })));
        Assert.Contains(approvalResponses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.All(approvalResponses, response => Assert.Contains(response.StatusCode,
            new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var persistedSubmission = await verifyDb.PaymentSubmissions.SingleAsync(x => x.Id == submissionId);
            var persistedOrder = await verifyDb.PurchaseOrders.SingleAsync(x => x.Id == orderId);
            Assert.Equal("approved", persistedSubmission.Status);
            Assert.Equal("approved", persistedOrder.Status);
            Assert.Equal(1, await verifyDb.CourseEntitlements.CountAsync(x =>
                x.StudentId == data.StudentId && x.CourseId == data.OtherCourseId &&
                x.SourceReferenceId == orderId && x.Status == "active"));
            Assert.Equal(1, await verifyDb.AuditEvents.CountAsync(x =>
                x.EntityType == "payment_submission" && x.EntityId == submissionId && x.Action == "payment.approved"));
        }

        // A separate purchase follows the rejection path; it must never grant access.
        var rejectedOrderResponse = await student.PostAsync(
            $"/api/v1/student/orders/course/{data.UnassignedCourseId}", content: null);
        Assert.Equal(HttpStatusCode.Created, rejectedOrderResponse.StatusCode);
        var rejectedOrderId = await ReadGuidPropertyAsync(rejectedOrderResponse, "id");
        var rejectedSubmissionResponse = await student.PostAsJsonAsync(
            $"/api/v1/student/orders/{rejectedOrderId}/payment-submissions",
            new { methodCode = "instapay", transferReference = "TEST-TRANSFER-REJECT" });
        Assert.Equal(HttpStatusCode.Created, rejectedSubmissionResponse.StatusCode);
        var rejectedSubmissionId = await ReadGuidPropertyAsync(rejectedSubmissionResponse, "id");

        using (var upload = new HttpRequestMessage(HttpMethod.Put,
            $"/api/v1/student/payment-submissions/{rejectedSubmissionId}/evidence"))
        {
            upload.Content = new ByteArrayContent(pngSignature);
            upload.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            Assert.Equal(HttpStatusCode.OK, (await student.SendAsync(upload)).StatusCode);
        }

        var rejectionResponses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            doctor.PostAsJsonAsync(
                $"/api/v1/admin/payments/submissions/{rejectedSubmissionId}/reject",
                new { note = "Test rejection reason" })));
        Assert.Contains(rejectionResponses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.All(rejectionResponses, response => Assert.Contains(response.StatusCode,
            new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var rejectedSubmission = await verifyDb.PaymentSubmissions.SingleAsync(x => x.Id == rejectedSubmissionId);
            var rejectedOrder = await verifyDb.PurchaseOrders.SingleAsync(x => x.Id == rejectedOrderId);
            Assert.Equal("rejected", rejectedSubmission.Status);
            Assert.Equal("rejected", rejectedOrder.Status);
            Assert.Equal(0, await verifyDb.CourseEntitlements.CountAsync(x =>
                x.StudentId == data.StudentId && x.CourseId == data.UnassignedCourseId &&
                x.SourceReferenceId == rejectedOrderId));
            Assert.Equal(1, await verifyDb.AuditEvents.CountAsync(x =>
                x.EntityType == "payment_submission" && x.EntityId == rejectedSubmissionId && x.Action == "payment.rejected"));
        }
    }

    [Fact]
    public async Task Plan_order_uses_immutable_snapshot_after_plan_changes()
    {
        var data = await _factory.SeedAsync();
        const string methodCode = "instapay";
        var createdPaymentMethod = false;
        var previousPaymentMethodEnabled = false;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Courses.SingleAsync(x => x.Id == data.OtherCourseId)).Status = "published";
            (await db.Courses.SingleAsync(x => x.Id == data.UnassignedCourseId)).Status = "published";
            var method = await db.PaymentMethodSettings.SingleOrDefaultAsync(x => x.MethodCode == methodCode);
            if (method is null)
            {
                db.PaymentMethodSettings.Add(new PaymentMethodSetting
                {
                    Id = Guid.NewGuid(), MethodCode = methodCode,
                    DisplayNameAr = "إنستاباي", DisplayNameEn = "InstaPay",
                    AccountIdentifier = "integration-test-account", IsEnabled = true
                });
                createdPaymentMethod = true;
            }
            else
            {
                previousPaymentMethodEnabled = method.IsEnabled;
                method.IsEnabled = true;
            }
            await db.SaveChangesAsync();
        }

        try
        {
        using var doctor = _factory.CreateClient();
        doctor.DefaultRequestHeaders.Add("X-Test-User", data.OtherDoctorId.ToString());
        doctor.DefaultRequestHeaders.Add("X-Test-Role", "Doctor");
        var createPlan = await doctor.PostAsJsonAsync("/api/v1/admin/plans", new
        {
            planCode = "snapshot-" + Guid.NewGuid().ToString("N")[..10],
            nameAr = "الخطة الأصلية", nameEn = "Original plan",
            durationMonths = 1, priceAmount = 150m, currencyCode = "YER",
            courseIds = new[] { data.OtherCourseId }
        });
        Assert.Equal(HttpStatusCode.Created, createPlan.StatusCode);
        var planId = await ReadGuidPropertyAsync(createPlan, "id");

        using var student = _factory.CreateClient();
        student.DefaultRequestHeaders.Add("X-Test-User", data.StudentId.ToString());
        student.DefaultRequestHeaders.Add("X-Test-Role", "Student");
        var orderResponse = await student.PostAsync($"/api/v1/student/orders/plan/{planId}", content: null);
        Assert.Equal(HttpStatusCode.Created, orderResponse.StatusCode);
        var orderId = await ReadGuidPropertyAsync(orderResponse, "id");
        using (var orderJson = JsonDocument.Parse(await orderResponse.Content.ReadAsStringAsync()))
        {
            var root = orderJson.RootElement;
            Assert.Equal("الخطة الأصلية", root.GetProperty("planNameArSnapshot").GetString());
            Assert.Equal("Original plan", root.GetProperty("planNameEnSnapshot").GetString());
            Assert.Equal(1, root.GetProperty("planDurationMonthsSnapshot").GetInt32());
            using var courses = JsonDocument.Parse(root.GetProperty("planCoursesSnapshot").GetString()!);
            Assert.Equal(data.OtherCourseId, courses.RootElement[0].GetProperty("id").GetGuid());
        }

        // Change every mutable plan term after checkout; approval must use the order snapshot.
        using (var editScope = _factory.Services.CreateScope())
        {
            var editDb = editScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var plan = await editDb.CoursePlans.SingleAsync(x => x.Id == planId);
            plan.NameAr = "الخطة المعدلة";
            plan.NameEn = "Changed plan";
            plan.DurationMonths = 12;
            plan.PriceAmount = 999m;
            plan.CurrencyCode = "USD";
            plan.IsActive = false;
            await editDb.CoursePlanCourses.Where(x => x.CoursePlanId == planId).ExecuteDeleteAsync();
            editDb.CoursePlanCourses.Add(new CoursePlanCourse { CoursePlanId = planId, CourseId = data.UnassignedCourseId });
            await editDb.SaveChangesAsync();
        }

        var submissionResponse = await student.PostAsJsonAsync(
            $"/api/v1/student/orders/{orderId}/payment-submissions",
            new { methodCode, transferReference = "SNAPSHOT-TEST-" + Guid.NewGuid().ToString("N")[..8] });
        Assert.Equal(HttpStatusCode.Created, submissionResponse.StatusCode);
        var submissionId = await ReadGuidPropertyAsync(submissionResponse, "id");
        var pngSignature = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        using (var upload = new HttpRequestMessage(HttpMethod.Put,
            $"/api/v1/student/payment-submissions/{submissionId}/evidence"))
        {
            upload.Content = new ByteArrayContent(pngSignature);
            upload.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            Assert.Equal(HttpStatusCode.OK, (await student.SendAsync(upload)).StatusCode);
        }

        var approval = await doctor.PostAsJsonAsync(
            $"/api/v1/admin/payments/submissions/{submissionId}/approve",
            new { note = "Approved against immutable order snapshot" });
        Assert.Equal(HttpStatusCode.OK, approval.StatusCode);

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var order = await verifyDb.PurchaseOrders.SingleAsync(x => x.Id == orderId);
            var subscription = await verifyDb.StudentSubscriptions.SingleAsync(x => x.PurchaseOrderId == orderId);
            Assert.Equal(150m, order.Amount);
            Assert.Equal("YER", order.CurrencyCode);
            Assert.Equal("الخطة الأصلية", order.PlanNameArSnapshot);
            Assert.Equal("Original plan", order.PlanNameEnSnapshot);
            Assert.Equal(1, order.PlanDurationMonthsSnapshot);
            Assert.Equal("الخطة الأصلية", subscription.PlanNameArSnapshot);
            Assert.Equal("Original plan", subscription.PlanNameEnSnapshot);
            Assert.Equal(subscription.StartsAt.AddMonths(1), subscription.EndsAt);
            Assert.Equal(1, await verifyDb.CourseEntitlements.CountAsync(x =>
                x.StudentId == data.StudentId && x.CourseId == data.OtherCourseId &&
                x.SourceType == "subscription" && x.Status == "active"));
            Assert.Equal(0, await verifyDb.CourseEntitlements.CountAsync(x =>
                x.StudentId == data.StudentId && x.CourseId == data.UnassignedCourseId &&
                x.SourceType == "subscription"));
        }

        var history = await student.GetFromJsonAsync<JsonElement[]>("/api/v1/student/orders");
        var savedOrder = Assert.Single(history!, x => x.GetProperty("id").GetGuid() == orderId);
        Assert.Equal("الخطة الأصلية", savedOrder.GetProperty("itemTitle").GetString());
        Assert.Equal("الخطة الأصلية", savedOrder.GetProperty("planNameArSnapshot").GetString());
        Assert.Equal(1, savedOrder.GetProperty("planDurationMonthsSnapshot").GetInt32());

        var subscriptions = await student.GetFromJsonAsync<JsonElement[]>("/api/v1/student/subscriptions");
        var savedSubscription = Assert.Single(subscriptions!, x =>
            x.GetProperty("planNameAr").GetString() == "الخطة الأصلية");
        Assert.Equal("الخطة الأصلية", savedSubscription.GetProperty("planNameAr").GetString());
        Assert.Equal("Original plan", savedSubscription.GetProperty("planNameEn").GetString());
        }
        finally
        {
            using var cleanupScope = _factory.Services.CreateScope();
            var cleanupDb = cleanupScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var method = await cleanupDb.PaymentMethodSettings.SingleOrDefaultAsync(x => x.MethodCode == methodCode);
            if (method is not null)
            {
                if (createdPaymentMethod)
                    cleanupDb.PaymentMethodSettings.Remove(method);
                else
                    method.IsEnabled = previousPaymentMethodEnabled;
                await cleanupDb.SaveChangesAsync();
            }
        }
    }

    private static async Task<Guid> ReadGuidPropertyAsync(HttpResponseMessage response, string property)
    {
        using var document = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty(property).GetGuid();
    }

    private static async Task AssertPagedResponseAsync(HttpResponseMessage response, int expectedTotalCount)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.Equal(expectedTotalCount, root.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, root.GetProperty("page").GetInt32());
        Assert.Equal(1, root.GetProperty("pageSize").GetInt32());
        Assert.Equal(expectedTotalCount, root.GetProperty("totalPages").GetInt32());
        Assert.InRange(root.GetProperty("items").GetArrayLength(), 0, 1);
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
        // The class fixture keeps one isolated schema alive across test methods.
        // Use per-seed slugs so repeated SeedAsync calls cannot collide on IX_courses_slug.
        var seedKey = Guid.NewGuid().ToString("N")[..10];
        var ownedCourse = NewCourse($"owner-course-{seedKey}", gradeId, owner.Id);
        var otherCourse = NewCourse($"other-course-{seedKey}", gradeId, other.Id);
        var unassignedCourse = NewCourse($"unassigned-course-{seedKey}", gradeId, null);
        db.Courses.AddRange(ownedCourse, otherCourse, unassignedCourse);

        var lesson = new CourseLesson
        {
            Id = Guid.NewGuid(), CourseId = ownedCourse.Id,
            TitleAr = "درس", TitleEn = "Lesson", SortOrder = 1, IsPublished = true
        };
        db.CourseLessons.Add(lesson);
        var resource = new LearningResource
        {
            Id = Guid.NewGuid(), LessonId = lesson.Id,
            TitleAr = "ملف", TitleEn = "Resource", SortOrder = 1
        };
        var upload = new VideoUploadSession
        {
            Id = Guid.NewGuid(), LessonId = lesson.Id, DoctorId = owner.Id,
            FileName = "lesson.mp4", ContentType = "video/mp4", TotalBytes = 4,
            ChunkSize = 4, ExpectedChunkCount = 1, Status = "uploading"
        };
        var asset = new MediaAsset
        {
            Id = Guid.NewGuid(), LessonId = lesson.Id, Version = 1, Kind = "source",
            FileName = "lesson.mp4", ContentType = "video/mp4", ByteLength = 4,
            Sha256 = new string('a', 64), Status = "ready"
        };
        db.LearningResources.Add(resource);
        db.VideoUploadSessions.Add(upload);
        db.MediaAssets.Add(asset);

        db.CourseEntitlements.Add(new CourseEntitlement
        {
            Id = Guid.NewGuid(), StudentId = student.Id, CourseId = ownedCourse.Id,
            SourceType = "admin_grant", Status = "active", StartsAt = DateTimeOffset.UtcNow
        });

        var quiz = new Quiz
        {
            Id = Guid.NewGuid(), CourseId = ownedCourse.Id, TitleAr = "اختبار", TitleEn = "Quiz",
            TimeLimitMinutes = 30, AttemptLimit = 1, PassingScorePercent = 50,
            IsPublished = true
        };
        var quizQuestion = new QuizQuestion
        {
            Id = Guid.NewGuid(), QuizId = quiz.Id, QuestionType = "multiple_choice",
            TextAr = "سؤال", TextEn = "Question", Score = 10, SortOrder = 0, IsRequired = true
        };
        db.Quizzes.Add(quiz);
        db.QuizQuestions.Add(quizQuestion);
        db.QuizQuestionOptions.AddRange(
            new QuizQuestionOption { Id = Guid.NewGuid(), QuestionId = quizQuestion.Id, TextAr = "صحيح", TextEn = "Correct", IsCorrect = true, SortOrder = 0 },
            new QuizQuestionOption { Id = Guid.NewGuid(), QuestionId = quizQuestion.Id, TextAr = "خطأ", TextEn = "Wrong", IsCorrect = false, SortOrder = 1 });

        var assignment = new HomeworkAssignment
        {
            Id = Guid.NewGuid(), CourseId = ownedCourse.Id,
            TitleAr = "واجب", TitleEn = "Homework",
            InstructionsAr = "تعليمات", InstructionsEn = "Instructions",
            AttemptLimit = 2, MaxScore = 10, IsPublished = true
        };
        db.HomeworkAssignments.Add(assignment);
        var submission = new HomeworkSubmission
        {
            Id = Guid.NewGuid(), AssignmentId = assignment.Id, StudentId = student.Id,
            AttemptNumber = 1, TextContent = "Answer", Status = "awaiting_grading"
        };
        db.HomeworkSubmissions.Add(submission);
        await db.SaveChangesAsync();

        return new SeededOwnershipData(owner.Id, other.Id, ownedCourse.Id, otherCourse.Id, unassignedCourse.Id,
            assignment.Id, submission.Id, quiz.Id, student.Id, lesson.Id, resource.Id, upload.Id, asset.Id);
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
    Guid UnassignedCourseId, Guid AssignmentId, Guid SubmissionId, Guid QuizId, Guid StudentId,
    Guid LessonId, Guid ResourceId, Guid UploadId, Guid AssetId);

public sealed class HeaderTestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public new const string Scheme = "IntegrationTest";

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
