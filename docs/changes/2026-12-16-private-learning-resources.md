# Private PDF learning resources — 2026-12-16

## Implemented
- Doctor can create resource metadata for a lesson, upload a PDF, publish it, or archive it.
- Upload validates the HTTP content type and the PDF file signature (`%PDF-`), enforces a configurable per-file size ceiling, computes SHA-256, and stores the bytes in ordered PostgreSQL BYTEA chunks.
- Replacing a resource creates a new immutable `MediaAsset` version and updates the resource's active asset reference. The previous asset remains stored for rollback/retention.
- Student resource listing and content delivery require Student role, published course/lesson/resource state, and an active course entitlement.
- The student course lesson view embeds the protected PDF endpoint in an in-page viewer.
- Doctor management UI is integrated into the lesson editor.

## API
- `GET /api/v1/admin/lessons/{lessonId}/resources`
- `POST /api/v1/admin/lessons/{lessonId}/resources`
- `PUT /api/v1/admin/resources/{resourceId}/content` (raw `application/pdf` request body)
- `POST /api/v1/admin/resources/{resourceId}/publish`
- `POST /api/v1/admin/resources/{resourceId}/archive`
- `GET /api/v1/student/lessons/{lessonId}/resources`
- `GET /api/v1/student/resources/{resourceId}/content`

## Database
Migration: `202612160005_PrivateLessonResources`.
- Creates `learning_resources`.
- Extends the media asset kind constraint to include `resource`.
- Reuses `media_assets` and `media_chunks` to store content bytes and SHA-256 metadata.

## Storage decision boundary
The SRS/architecture recommends private object storage for PDFs and images, but the production provider is still an owner decision. To avoid public URLs or fake provider credentials, this implementation uses the existing PostgreSQL private media tables as an interim adapter. The current default maximum is 50 MiB per resource, configurable using `Storage:MaxLearningResourceBytes`. This is not an assertion that database storage is the preferred long-term cost/performance choice.

## Remaining validation
- Apply and roll back migration against PostgreSQL.
- Test valid/invalid PDF signatures, truncated uploads, chunk integrity, replacement, archive, and unauthorized/expired-entitlement requests.
- Test inline PDF viewing on Android Chrome, iOS Safari, desktop Chrome/Firefox/Safari.
- Benchmark 50 MiB uploads, memory use during PDF delivery, database growth, backup/restore, and concurrent access.
- Add malware/content scanning and move to the owner-selected private object storage provider before high-volume production use.
- No production migration or deployment has been performed.
