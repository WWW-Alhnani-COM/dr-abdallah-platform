using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DrAbdallah.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612160003_ResumableVideoAndHls")]
public sealed class ResumableVideoAndHls : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE media_assets (
                id uuid PRIMARY KEY,
                lesson_id uuid NOT NULL REFERENCES course_lessons(id) ON DELETE CASCADE,
                parent_asset_id uuid NULL REFERENCES media_assets(id) ON DELETE CASCADE,
                version integer NOT NULL,
                kind varchar(20) NOT NULL CHECK (kind IN ('source','rendition','segment')),
                rendition_height integer NULL,
                segment_index integer NULL,
                file_name varchar(500) NOT NULL,
                content_type varchar(160) NOT NULL,
                byte_length bigint NOT NULL DEFAULT 0 CHECK (byte_length >= 0),
                sha256 varchar(64) NOT NULL,
                status varchar(24) NOT NULL,
                is_published boolean NOT NULL DEFAULT false,
                manifest_text text NULL,
                created_at timestamptz NOT NULL
            );
            CREATE INDEX ix_media_assets_lesson_version_kind ON media_assets(lesson_id, version, kind);
            CREATE INDEX ix_media_assets_parent_kind_height ON media_assets(parent_asset_id, kind, rendition_height);
            CREATE INDEX ix_media_assets_parent_segment ON media_assets(parent_asset_id, segment_index);

            CREATE TABLE video_upload_sessions (
                id uuid PRIMARY KEY,
                lesson_id uuid NOT NULL REFERENCES course_lessons(id) ON DELETE CASCADE,
                doctor_id uuid NOT NULL REFERENCES "AspNetUsers"("Id") ON DELETE RESTRICT,
                file_name varchar(500) NOT NULL,
                content_type varchar(160) NOT NULL,
                total_bytes bigint NOT NULL CHECK (total_bytes > 0),
                expected_sha256 varchar(64),
                chunk_size integer NOT NULL CHECK (chunk_size > 0 AND chunk_size <= 8388608),
                expected_chunk_count integer NOT NULL CHECK (expected_chunk_count > 0),
                status varchar(24) NOT NULL,
                source_asset_id uuid NULL REFERENCES media_assets(id) ON DELETE SET NULL,
                created_at timestamptz NOT NULL,
                completed_at timestamptz
            );
            CREATE INDEX ix_video_upload_sessions_lesson_status_created ON video_upload_sessions(lesson_id, status, created_at);

            CREATE TABLE media_chunks (
                id uuid PRIMARY KEY,
                upload_session_id uuid NULL REFERENCES video_upload_sessions(id) ON DELETE CASCADE,
                asset_id uuid NULL REFERENCES media_assets(id) ON DELETE CASCADE,
                chunk_index integer NOT NULL CHECK (chunk_index >= 0),
                data bytea NOT NULL,
                byte_length integer NOT NULL CHECK (byte_length > 0),
                sha256 varchar(64) NOT NULL,
                created_at timestamptz NOT NULL,
                CONSTRAINT ck_media_chunks_single_owner CHECK (
                    (upload_session_id IS NOT NULL AND asset_id IS NULL) OR
                    (upload_session_id IS NULL AND asset_id IS NOT NULL))
            );
            CREATE UNIQUE INDEX ix_media_chunks_upload_index ON media_chunks(upload_session_id, chunk_index) WHERE upload_session_id IS NOT NULL;
            CREATE UNIQUE INDEX ix_media_chunks_asset_index ON media_chunks(asset_id, chunk_index) WHERE asset_id IS NOT NULL;

            CREATE TABLE video_processing_jobs (
                id uuid PRIMARY KEY,
                upload_session_id uuid NOT NULL UNIQUE REFERENCES video_upload_sessions(id) ON DELETE CASCADE,
                status varchar(24) NOT NULL,
                attempts integer NOT NULL DEFAULT 0,
                last_error text,
                created_at timestamptz NOT NULL,
                started_at timestamptz,
                completed_at timestamptz
            );
            CREATE INDEX ix_video_processing_jobs_status_created ON video_processing_jobs(status, created_at);

            ALTER TABLE course_lessons ADD COLUMN active_video_asset_id uuid NULL;
            ALTER TABLE course_lessons ADD CONSTRAINT fk_course_lessons_active_video
                FOREIGN KEY (active_video_asset_id) REFERENCES media_assets(id) ON DELETE SET NULL;
            CREATE INDEX ix_course_lessons_active_video_asset_id ON course_lessons(active_video_asset_id);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP INDEX IF EXISTS ix_course_lessons_active_video_asset_id;
            ALTER TABLE course_lessons DROP CONSTRAINT IF EXISTS fk_course_lessons_active_video;
            ALTER TABLE course_lessons DROP COLUMN IF EXISTS active_video_asset_id;
            DROP TABLE IF EXISTS video_processing_jobs;
            DROP TABLE IF EXISTS media_chunks;
            DROP TABLE IF EXISTS video_upload_sessions;
            DROP TABLE IF EXISTS media_assets;
            """);
    }
}
