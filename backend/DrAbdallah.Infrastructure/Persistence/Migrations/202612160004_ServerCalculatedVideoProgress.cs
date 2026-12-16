using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612160004_ServerCalculatedVideoProgress")]
public sealed class ServerCalculatedVideoProgress : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE student_lesson_progress
                ADD COLUMN last_progress_at timestamptz NULL;
            CREATE INDEX ix_student_lesson_progress_last_progress_at
                ON student_lesson_progress(last_progress_at)
                WHERE last_progress_at IS NOT NULL;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP INDEX IF EXISTS ix_student_lesson_progress_last_progress_at;
            ALTER TABLE student_lesson_progress DROP COLUMN IF EXISTS last_progress_at;
            """);
    }
}
