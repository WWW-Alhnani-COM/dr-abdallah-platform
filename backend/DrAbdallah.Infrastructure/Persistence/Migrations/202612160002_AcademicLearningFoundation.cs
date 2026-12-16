using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612160002_AcademicLearningFoundation")]
public sealed class AcademicLearningFoundation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE course_lessons (
                id uuid PRIMARY KEY,
                course_id uuid NOT NULL REFERENCES courses(id) ON DELETE CASCADE,
                title_ar varchar(180) NOT NULL,
                title_en varchar(180) NOT NULL,
                description_ar text,
                description_en text,
                sort_order integer NOT NULL,
                is_published boolean NOT NULL DEFAULT false,
                available_at timestamptz,
                created_at timestamptz NOT NULL,
                updated_at timestamptz NOT NULL,
                CONSTRAINT ck_course_lessons_sort_order CHECK (sort_order >= 0)
            );
            CREATE UNIQUE INDEX ix_course_lessons_course_sort_order ON course_lessons(course_id, sort_order);
            CREATE INDEX ix_course_lessons_course_published ON course_lessons(course_id, is_published);

            CREATE TABLE course_entitlements (
                id uuid PRIMARY KEY,
                student_id uuid NOT NULL REFERENCES "AspNetUsers"("Id") ON DELETE CASCADE,
                course_id uuid NOT NULL REFERENCES courses(id) ON DELETE CASCADE,
                source_type varchar(32) NOT NULL,
                status varchar(24) NOT NULL,
                starts_at timestamptz NOT NULL,
                ends_at timestamptz,
                created_at timestamptz NOT NULL,
                CONSTRAINT ck_course_entitlements_source_type CHECK (source_type IN ('course_purchase', 'subscription', 'admin_grant')),
                CONSTRAINT ck_course_entitlements_date_range CHECK (ends_at IS NULL OR ends_at > starts_at)
            );
            CREATE INDEX ix_course_entitlements_student_course_status ON course_entitlements(student_id, course_id, status);
            CREATE INDEX ix_course_entitlements_active_window ON course_entitlements(student_id, starts_at, ends_at) WHERE status = 'active';

            CREATE TABLE student_lesson_progress (
                id uuid PRIMARY KEY,
                student_id uuid NOT NULL REFERENCES "AspNetUsers"("Id") ON DELETE CASCADE,
                lesson_id uuid NOT NULL REFERENCES course_lessons(id) ON DELETE CASCADE,
                watched_seconds integer NOT NULL DEFAULT 0,
                last_position_seconds integer NOT NULL DEFAULT 0,
                is_completed boolean NOT NULL DEFAULT false,
                last_viewed_at timestamptz NOT NULL,
                completed_at timestamptz,
                CONSTRAINT ck_student_lesson_progress_watched CHECK (watched_seconds >= 0),
                CONSTRAINT ck_student_lesson_progress_position CHECK (last_position_seconds >= 0)
            );
            CREATE UNIQUE INDEX ix_student_lesson_progress_student_lesson ON student_lesson_progress(student_id, lesson_id);

            CREATE TABLE audit_events (
                id uuid PRIMARY KEY,
                actor_user_id uuid,
                action varchar(120) NOT NULL,
                entity_type varchar(80) NOT NULL,
                entity_id uuid NOT NULL,
                details_json jsonb,
                created_at timestamptz NOT NULL
            );
            CREATE INDEX ix_audit_events_entity_created ON audit_events(entity_type, entity_id, created_at DESC);
            CREATE INDEX ix_audit_events_actor_created ON audit_events(actor_user_id, created_at DESC);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TABLE IF EXISTS audit_events;
            DROP TABLE IF EXISTS student_lesson_progress;
            DROP TABLE IF EXISTS course_entitlements;
            DROP TABLE IF EXISTS course_lessons;
            """);
    }
}
