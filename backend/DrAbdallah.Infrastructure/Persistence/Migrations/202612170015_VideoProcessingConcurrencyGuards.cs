using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612170015_VideoProcessingConcurrencyGuards")]
public sealed class VideoProcessingConcurrencyGuards : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE UNIQUE INDEX IF NOT EXISTS ux_media_assets_source_lesson_version
                ON media_assets (lesson_id, version) WHERE kind = 'source';
            CREATE UNIQUE INDEX IF NOT EXISTS ux_media_assets_published_source_per_lesson
                ON media_assets (lesson_id) WHERE kind = 'source' AND is_published = TRUE;
            CREATE UNIQUE INDEX IF NOT EXISTS ux_media_assets_rendition_parent_height
                ON media_assets (parent_asset_id, rendition_height) WHERE kind = 'rendition';
            CREATE UNIQUE INDEX IF NOT EXISTS ux_media_assets_segment_parent_index
                ON media_assets (parent_asset_id, segment_index) WHERE kind = 'segment';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP INDEX IF EXISTS ux_media_assets_segment_parent_index;
            DROP INDEX IF EXISTS ux_media_assets_rendition_parent_height;
            DROP INDEX IF EXISTS ux_media_assets_published_source_per_lesson;
            DROP INDEX IF EXISTS ux_media_assets_source_lesson_version;
            """);
    }
}
