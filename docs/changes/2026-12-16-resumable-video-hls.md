# Resumable video upload and HLS delivery — 2026-12-16

## Implemented in this change
- Doctor-only upload-session creation for MP4, WebM, and QuickTime video sources.
- Chunk upload with configurable per-request chunk size (default 4 MiB, capped at 8 MiB), indexed chunks, per-chunk SHA-256, and idempotent retries for an identical chunk.
- Upload status returns received and missing chunk indexes so the client can resume.
- Completion verifies contiguous chunk indexes, total byte count, and a server-computed SHA-256 over the full original.
- Original bytes are stored in PostgreSQL BYTEA chunk rows; no full video is accepted in a single HTTP request.
- A durable database processing job is queued after upload completion.
- A background worker reconstructs the source into temporary disk storage, invokes FFmpeg, and creates HLS renditions at 360p, 480p, 720p, and 1080p.
- HLS manifests are stored as text and generated media segments are chunked into PostgreSQL BYTEA rows.
- Doctor can publish a processed source version. Publishing a replacement keeps the previous version in the database; rollback uses the same publish operation on a previous ready source.
- Student playback endpoints require Student role and verify the active course entitlement before returning master playlists, rendition playlists, or segments.
- Doctor interface supports selecting a file, uploading/resuming chunks, checking processing state, and publishing the ready version.
- Student interface uses Hls.js for adaptive playback and exposes manual quality selection.
- Playback heartbeat endpoint records server-timed position advancement, requires current course entitlement, caps implausible progress jumps, and marks completion after the configurable `Learning:VideoCompletionThresholdPercent` (default 80%). The explicit manual-completion route refuses to complete lessons that have an active video.

## API
- `POST /api/v1/admin/lessons/{lessonId}/videos/uploads`
- `PUT /api/v1/admin/videos/uploads/{uploadId}/chunks/{chunkIndex}`
- `GET /api/v1/admin/videos/uploads/{uploadId}`
- `POST /api/v1/admin/videos/uploads/{uploadId}/complete`
- `POST /api/v1/admin/videos/assets/{assetId}/publish`
- `POST /api/v1/admin/videos/assets/{assetId}/rollback`
- `GET /api/v1/admin/courses/{courseId}/lessons`
- `GET /api/v1/student/lessons/{lessonId}/playback`
- `GET /api/v1/student/videos/{sourceAssetId}/master.m3u8`
- `GET /api/v1/student/videos/renditions/{renditionId}.m3u8`
- `GET /api/v1/student/videos/segments/{segmentId}`

## Database
Migration: `202612160003_ResumableVideoAndHls`.
Creates `video_upload_sessions`, `media_assets`, `media_chunks`, `video_processing_jobs`, and adds `course_lessons.active_video_asset_id`.
The source, renditions, and segments are chunked; manifests are stored as text metadata.

## Operational constraints and known gaps
- The worker is hosted in the API process and assumes one active worker instance per database. Multi-instance deployment requires a PostgreSQL advisory-lock/lease claim strategy before scaling.
- The worker requeues jobs left in processing state on startup; a hard crash during partially completed output can leave orphan rendition/segment rows. Cleanup and idempotent processing recovery still need implementation.
- FFmpeg is installed in the backend runtime image. The worker requires CPU, temporary disk, and adequate database write capacity.
- Each HLS segment is currently loaded into memory during processing and reassembled into memory during playback. Segment size is bounded by HLS segment duration in typical media but requires measurement; a streaming database-backed response should replace this before high concurrency.
- Four fixed-height outputs are generated; source aspect ratio and source resolution normalization need media fixture tests. A source lower than target height may be upscaled.
- There is no automated upload-session expiry/abandoned-chunk cleanup yet.
- Playback heartbeats are an anti-abuse signal, not cryptographic proof of human attention; a determined client can still manipulate browser playback events.
- A failed job is visible as failed but does not yet have a doctor retry endpoint.
- No claim is made that screen capture or external recording can be prevented.
- The PostgreSQL media design increases database storage, backup, restore, and replication requirements. It must pass representative capacity and restore tests before production use.

## Validation still required
- Run CI for the latest PR head.
- Apply and roll back the migration against a disposable PostgreSQL instance.
- Upload a real short MP4 and verify all four FFmpeg playlists and segments.
- Test interruption/resume, duplicate chunk retry, bad chunk hash, bad whole-file hash, incomplete upload, unauthorized doctor/student access, and expired/revoked entitlement.
- Test HLS playback and manual quality switching on current Chrome, Firefox, Safari/iOS, Android Chrome.
- Benchmark DB growth, worker CPU/temp disk, segment latency, concurrent playback, backup and restore.
- Do not enable production uploads until capacity limits/monitoring and restore evidence are accepted.
