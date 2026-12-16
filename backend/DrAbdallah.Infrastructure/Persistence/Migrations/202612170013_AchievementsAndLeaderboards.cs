using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612170013_AchievementsAndLeaderboards")]
public sealed class AchievementsAndLeaderboards : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("badge_definitions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                name_ar = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                name_en = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                description_ar = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                description_en = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                rule_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                threshold = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false)
            }, constraints: table => table.PrimaryKey("pk_badge_definitions", x => x.id));
        migrationBuilder.InsertData(
            table: "badge_definitions",
            columns: new[] { "id", "code", "name_ar", "name_en", "description_ar", "description_en", "category", "rule_type", "threshold", "is_active" },
            values: new object[,]
            {
                { Guid.Parse("a0000000-0000-4000-8000-000000000001"), "first_lesson", "أول خطوة", "First Step", "أكملت درسك الأول.", "Completed your first lesson.", "lesson_engagement", "completed_lessons", 1, true },
                { Guid.Parse("a0000000-0000-4000-8000-000000000002"), "lesson_10", "مثابر", "Committed Learner", "أكملت 10 دروس.", "Completed 10 lessons.", "lesson_engagement", "completed_lessons", 10, true },
                { Guid.Parse("a0000000-0000-4000-8000-000000000003"), "lesson_25", "رحلة التعلم", "Learning Journey", "أكملت 25 درساً.", "Completed 25 lessons.", "lesson_engagement", "completed_lessons", 25, true },
                { Guid.Parse("a0000000-0000-4000-8000-000000000004"), "course_complete", "إتمام المسار", "Course Finisher", "أكملت جميع دروس كورس متاح لك.", "Completed all lessons in an enrolled course.", "course_completion", "completed_courses", 1, true },
                { Guid.Parse("a0000000-0000-4000-8000-000000000005"), "quiz_expert", "متفوق في الاختبارات", "Quiz Excellence", "حققت 90% أو أكثر في اختبار مصحح.", "Scored at least 90% on a graded quiz.", "quiz_excellence", "excellent_quizzes", 1, true },
                { Guid.Parse("a0000000-0000-4000-8000-000000000006"), "homework_5", "منجز الواجبات", "Homework Finisher", "أكملت خمسة واجبات تمت مراجعتها.", "Completed five reviewed homework assignments.", "homework_completion", "reviewed_homework", 5, true },
                { Guid.Parse("a0000000-0000-4000-8000-000000000007"), "consistent_3", "ثلاثة أيام من الالتزام", "Three-Day Streak", "نشاط تعليمي في ثلاثة أيام متتالية.", "Learning activity on three consecutive days.", "consistency", "streak_days", 3, true },
                { Guid.Parse("a0000000-0000-4000-8000-000000000008"), "consistent_7", "أسبوع من الالتزام", "Seven-Day Streak", "نشاط تعليمي في سبعة أيام متتالية.", "Learning activity on seven consecutive days.", "consistency", "streak_days", 7, true }
            });

        migrationBuilder.CreateTable("student_badge_awards",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                badge_code = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                awarded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                evidence_json = table.Column<string>(type: "jsonb", nullable: false)
            }, constraints: table =>
            {
                table.PrimaryKey("pk_student_badge_awards", x => x.id);
                table.ForeignKey("fk_student_badge_awards_AspNetUsers_student_id", x => x.student_id, "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("fk_student_badge_awards_badge_definitions_badge_code", x => x.badge_code, "badge_definitions", "code", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateTable("public_profile_consents",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                policy_version = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                display_name_allowed = table.Column<bool>(type: "boolean", nullable: false),
                avatar_allowed = table.Column<bool>(type: "boolean", nullable: false),
                guardian_approval_verified = table.Column<bool>(type: "boolean", nullable: false),
                granted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                withdrawn_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                withdrawal_reason = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true)
            }, constraints: table =>
            {
                table.PrimaryKey("pk_public_profile_consents", x => x.id);
                table.ForeignKey("fk_public_profile_consents_AspNetUsers_student_id", x => x.student_id, "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateTable("leaderboard_snapshots",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                period_start = table.Column<DateOnly>(type: "date", nullable: false),
                period_end = table.Column<DateOnly>(type: "date", nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                metric_value = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                rank = table.Column<int>(type: "integer", nullable: false),
                generated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            }, constraints: table =>
            {
                table.PrimaryKey("pk_leaderboard_snapshots", x => x.id);
                table.ForeignKey("fk_leaderboard_snapshots_AspNetUsers_student_id", x => x.student_id, "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex("ix_badge_definitions_code", "badge_definitions", "code", unique: true);
        migrationBuilder.CreateIndex("ix_student_badge_awards_student_id_badge_code", "student_badge_awards", new[] { "student_id", "badge_code" }, unique: true);
        migrationBuilder.CreateIndex("ix_student_badge_awards_badge_code", "student_badge_awards", "badge_code");
        migrationBuilder.CreateIndex("ix_public_profile_consents_student_id_granted_at", "public_profile_consents", new[] { "student_id", "granted_at" });
        migrationBuilder.CreateIndex("ix_public_profile_consents_student_id_withdrawn_at", "public_profile_consents", new[] { "student_id", "withdrawn_at" });
        migrationBuilder.CreateIndex("ix_leaderboard_snapshots_category_period_start_period_end_student_id", "leaderboard_snapshots", new[] { "category", "period_start", "period_end", "student_id" }, unique: true);
        migrationBuilder.CreateIndex("ix_leaderboard_snapshots_category_period_start_period_end_rank", "leaderboard_snapshots", new[] { "category", "period_start", "period_end", "rank" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("leaderboard_snapshots");
        migrationBuilder.DropTable("public_profile_consents");
        migrationBuilder.DropTable("student_badge_awards");
        migrationBuilder.DropTable("badge_definitions");
    }
}
