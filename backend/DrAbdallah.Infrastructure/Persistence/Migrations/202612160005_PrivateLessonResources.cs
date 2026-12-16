using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612160005_PrivateLessonResources")]
public sealed class PrivateLessonResources : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE media_assets DROP CONSTRAINT IF EXISTS media_assets_kind_check;
            ALTER TABLE media_assets DROP CONSTRAINT IF EXISTS ck_media_assets_kind;
            ALTER TABLE media_assets ADD CONSTRAINT ck_media_assets_kind
                CHECK (kind IN ('source', 'rendition', 'segment', 'resource'));

            CREATE TABLE learning_resources (
                id uuid PRIMARY KEY,
                lesson_id uuid NOT NULL REFERENCES course_lessons(id) ON DELETE CASCADE,
                asset_id uuid NULL REFERENCES media_assets(id) ON DELETE SET NULL,
                title_ar varchar(180) NOT NULL,
                title_en varchar(180) NOT NULL,
                description_ar text,
                description_en text,
                sort_order integer NOT NULL CHECK (sort_order >= 0),
                is_published boolean NOT NULL DEFAULT false,
                created_at timestamptz NOT NULL,
                updated_at timestamptz NOT NULL
            );
            CREATE UNIQUE INDEX ix_learning_resources_lesson_sort_order
                ON learning_resources(lesson_id, sort_order);
            CREATE INDEX ix_learning_resources_published_lesson
                ON learning_resources(lesson_id, is_published);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TABLE IF EXISTS learning_resources;
            ALTER TABLE media_assets DROP CONSTRAINT IF EXISTS ck_media_assets_kind;
            ALTER TABLE media_assets ADD CONSTRAINT ck_media_assets_kind
                CHECK (kind IN ('source', 'rendition', 'segment'));
            """);
    }
}
