# Dr Abdallah Platform — PostgreSQL Data Model & ERD

**Document ID:** DR-DB  
**Version:** 0.1  
**Status:** Draft for owner review  
**Baseline:** SRS v0.1, Architecture Decisions v0.2, System Architecture v0.1  
**Scope:** Logical relational model, ER diagrams, keys, constraints, indexes, data lifecycle, and migration guidance.

> This document is a logical database design. It is not an executable migration and does not create database objects. Physical tuning and the video BYTEA prototype must be validated before production.

## 1. Design principles

1. PostgreSQL is the system of record.
2. Use UUID primary keys for domain entities; ASP.NET Core Identity retains its configured key type consistently across all user foreign keys. The implementation must choose one key type before the first migration. This draft assumes UUID for Identity users.
3. Use `timestamptz` and store timestamps in UTC.
4. Use `numeric(12,2)` only where fractional values are genuinely required; monetary values use integer minor units plus ISO 4217 currency code.
5. Use explicit foreign keys and check constraints. Do not rely on application validation alone for data integrity.
6. Use immutable snapshots for published quiz versions, purchase line items, and media versions.
7. Keep private student data out of public profile and leaderboard tables/DTOs.
8. Keep video source and HLS binary content in PostgreSQL BYTEA as explicitly chosen. Store non-video PDFs, images, and support attachments in private object storage; PostgreSQL stores their metadata and opaque storage keys.
9. Avoid cross-module direct writes. Domain modules own their tables; cross-module operations use application services and explicit transaction boundaries.
10. Prefer append-only audit/history records for sensitive decisions. Avoid destructive updates to financial and grading history.
11. Apply retention, deletion, and privacy policies before production, especially because many students may be minors.
12. No unapproved assumptions are made about currency, tax, invoice law, refund policy, or leaderboard scoring.

## 2. Naming and common columns

- Schema: `public` initially; module prefixes in table names provide ownership clarity. A later migration may separate schemas if operationally useful.
- Tables: plural snake_case, e.g. `student_profiles`.
- Columns: snake_case.
- PK: `id uuid primary key`.
- FK: `<entity>_id uuid not null references ...`.
- Creation/update: `created_at timestamptz not null default now()`, `updated_at timestamptz not null default now()`.
- Concurrency: `xmin` may be used for optimistic concurrency where appropriate, or an explicit `row_version bigint`.
- State fields: constrained values via PostgreSQL enum or checked text. Prefer checked text for states expected to evolve frequently.
- JSONB: only for bounded, versioned configuration or answer payloads that are genuinely variable; do not use JSONB instead of relational columns for core relationships.
- Large binary: `bytea` only for video chunks/segments as approved; stream in bounded buffers.

## 3. Entity relationship diagrams

### 3.1 Identity, student, grade and catalog

```mermaid
erDiagram
  ASP_NET_USERS ||--o| STUDENT_PROFILES : has
  GRADES ||--o{ STUDENT_GRADE_ENROLLMENTS : contains
  STUDENT_PROFILES ||--o{ STUDENT_GRADE_ENROLLMENTS : enrolls
  STUDENT_PROFILES ||--o{ STUDENT_CONSENTS : grants
  GRADES ||--o{ COURSES : offers
  COURSES ||--o{ COURSE_LESSONS : contains
  COURSES ||--o{ COURSE_PRICES : priced_by
  COURSE_PLANS ||--o{ COURSE_PRICES : priced_by
  COURSE_LESSONS ||--o{ LESSON_RESOURCES : provides
  COURSE_LESSONS ||--o{ MEDIA_ASSETS : has

  ASP_NET_USERS {
    uuid id PK
    string email UK
    boolean email_confirmed
  }
  STUDENT_PROFILES {
    uuid id PK
    uuid user_id FK,UK
    string full_name
    string phone
    date birth_date
    string governorate
  }
  GRADES {
    uuid id PK
    string code UK
    int sort_order
  }
  STUDENT_GRADE_ENROLLMENTS {
    uuid id PK
    uuid student_id FK
    uuid grade_id FK
    timestamptz started_at
    timestamptz ended_at
  }
  STUDENT_CONSENTS {
    uuid id PK
    uuid student_id FK
    string consent_type
    string policy_version
    timestamptz granted_at
    timestamptz withdrawn_at
  }
  COURSES {
    uuid id PK
    uuid grade_id FK
    string slug UK
    string publication_status
  }
  COURSE_LESSONS {
    uuid id PK
    uuid course_id FK
    int order_index
    string publication_status
  }
  COURSE_PLANS {
    uuid id PK
    string plan_code UK
    int duration_months
  }
  COURSE_PRICES {
    uuid id PK
    uuid course_id FK
    uuid plan_id FK
    bigint amount_minor
    string currency_code
  }
  LESSON_RESOURCES {
    uuid id PK
    uuid lesson_id FK
    string resource_type
    string storage_key
  }
  MEDIA_ASSETS {
    uuid id PK
    uuid lesson_id FK
    uuid current_version_id FK
  }
```

### 3.2 Media upload, immutable versions and playback

```mermaid
erDiagram
  COURSE_LESSONS ||--o{ MEDIA_ASSETS : owns
  MEDIA_ASSETS ||--o{ MEDIA_VERSIONS : versions
  MEDIA_VERSIONS ||--o{ MEDIA_RENDITIONS : generates
  MEDIA_VERSIONS ||--o{ MEDIA_UPLOAD_SESSIONS : uploaded_through
  MEDIA_UPLOAD_SESSIONS ||--o{ MEDIA_UPLOAD_CHUNKS : receives
  MEDIA_RENDITIONS ||--o{ MEDIA_OBJECTS : stores
  MEDIA_VERSIONS ||--o{ MEDIA_OBJECTS : contains
  ASP_NET_USERS ||--o{ MEDIA_UPLOAD_SESSIONS : uploads
  STUDENT_PROFILES ||--o{ PLAYBACK_GRANTS : receives
  MEDIA_VERSIONS ||--o{ PLAYBACK_GRANTS : grants
  STUDENT_PROFILES ||--o{ PLAYBACK_PROGRESS_EVENTS : generates
  MEDIA_VERSIONS ||--o{ PLAYBACK_PROGRESS_EVENTS : tracks

  MEDIA_ASSETS {
    uuid id PK
    uuid lesson_id FK
    uuid current_version_id FK
    string state
  }
  MEDIA_VERSIONS {
    uuid id PK
    uuid asset_id FK
    int version_number
    string processing_state
    bytea source_metadata
    string source_sha256
  }
  MEDIA_RENDITIONS {
    uuid id PK
    uuid media_version_id FK
    string rendition_key
    int width
    int height
    bigint total_bytes
  }
  MEDIA_UPLOAD_SESSIONS {
    uuid id PK
    uuid media_version_id FK
    uuid uploader_user_id FK
    bigint expected_bytes
    string state
  }
  MEDIA_UPLOAD_CHUNKS {
    uuid id PK
    uuid upload_session_id FK
    int chunk_index
    bytea payload
    string sha256
  }
  MEDIA_OBJECTS {
    uuid id PK
    uuid media_version_id FK
    uuid rendition_id FK
    string object_type
    int sequence_number
    bytea payload
  }
  PLAYBACK_GRANTS {
    uuid id PK
    uuid student_id FK
    uuid media_version_id FK
    string token_hash
    timestamptz expires_at
  }
  PLAYBACK_PROGRESS_EVENTS {
    uuid id PK
    uuid student_id FK
    uuid media_version_id FK
    int position_seconds
    string deduplication_key
  }
```

### 3.3 Orders, manual payments and entitlements

```mermaid
erDiagram
  STUDENT_PROFILES ||--o{ PURCHASE_ORDERS : places
  PURCHASE_ORDERS ||--|{ PURCHASE_ITEMS : contains
  PURCHASE_ORDERS ||--o{ PAYMENT_SUBMISSIONS : paid_by
  PAYMENT_METHODS ||--o{ PAYMENT_SUBMISSIONS : selected
  PAYMENT_SUBMISSIONS ||--o{ PAYMENT_REVIEWS : reviewed
  PURCHASE_ITEMS ||--o{ ENTITLEMENTS : grants
  STUDENT_PROFILES ||--o{ ENTITLEMENTS : owns
  COURSE_PLANS ||--o{ SUBSCRIPTIONS : defines
  STUDENT_PROFILES ||--o{ SUBSCRIPTIONS : subscribes

  PURCHASE_ORDERS {
    uuid id PK
    uuid student_id FK
    string order_number UK
    bigint total_minor
    string currency_code
    string status
  }
  PURCHASE_ITEMS {
    uuid id PK
    uuid order_id FK
    uuid course_id FK
    uuid plan_id FK
    bigint unit_amount_minor
    string currency_code
  }
  PAYMENT_METHODS {
    uuid id PK
    string method_code UK
    boolean enabled
  }
  PAYMENT_SUBMISSIONS {
    uuid id PK
    uuid order_id FK
    uuid payment_method_id FK
    string proof_storage_key
    string review_status
  }
  PAYMENT_REVIEWS {
    uuid id PK
    uuid payment_submission_id FK
    uuid doctor_user_id FK
    string decision
  }
  ENTITLEMENTS {
    uuid id PK
    uuid student_id FK
    uuid purchase_item_id FK
    timestamptz starts_at
    timestamptz ends_at
    string status
  }
  SUBSCRIPTIONS {
    uuid id PK
    uuid student_id FK
    uuid plan_id FK
    timestamptz period_starts_at
    timestamptz period_ends_at
    string status
  }
```

### 3.4 Quizzes, attempts and homework

```mermaid
erDiagram
  COURSE_LESSONS ||--o{ QUIZZES : includes
  QUIZZES ||--o{ QUIZ_VERSIONS : versions
  QUIZ_VERSIONS ||--o{ QUIZ_VERSION_QUESTIONS : snapshots
  QUESTIONS ||--o{ QUIZ_VERSION_QUESTIONS : selected
  QUESTIONS ||--o{ QUESTION_OPTIONS : offers
  QUIZ_VERSIONS ||--o{ QUIZ_ATTEMPTS : attempted
  STUDENT_PROFILES ||--o{ QUIZ_ATTEMPTS : takes
  QUIZ_ATTEMPTS ||--o{ ATTEMPT_ANSWERS : records
  COURSE_LESSONS ||--o{ HOMEWORK : assigns
  HOMEWORK ||--o{ HOMEWORK_SUBMISSIONS : receives
  STUDENT_PROFILES ||--o{ HOMEWORK_SUBMISSIONS : submits
  HOMEWORK_SUBMISSIONS ||--o{ HOMEWORK_ATTACHMENTS : attaches
  HOMEWORK_SUBMISSIONS ||--o{ HOMEWORK_FEEDBACK : receives

  QUIZZES {
    uuid id PK
    uuid lesson_id FK
    string state
  }
  QUIZ_VERSIONS {
    uuid id PK
    uuid quiz_id FK
    int version_number
    jsonb settings
  }
  QUESTIONS {
    uuid id PK
    string question_type
    jsonb content
  }
  QUIZ_VERSION_QUESTIONS {
    uuid id PK
    uuid quiz_version_id FK
    uuid question_id FK
    int order_index
    bigint marks_minor
  }
  QUIZ_ATTEMPTS {
    uuid id PK
    uuid quiz_version_id FK
    uuid student_id FK
    int attempt_number
    string status
    bigint score_minor
  }
  ATTEMPT_ANSWERS {
    uuid id PK
    uuid attempt_id FK
    uuid question_id FK
    jsonb answer_payload
    bigint awarded_marks_minor
  }
  HOMEWORK {
    uuid id PK
    uuid lesson_id FK
    timestamptz due_at
    string late_policy
  }
  HOMEWORK_SUBMISSIONS {
    uuid id PK
    uuid homework_id FK
    uuid student_id FK
    int attempt_number
    string status
  }
  HOMEWORK_ATTACHMENTS {
    uuid id PK
    uuid submission_id FK
    string storage_key
  }
  HOMEWORK_FEEDBACK {
    uuid id PK
    uuid submission_id FK
    uuid grader_user_id FK
    bigint awarded_marks_minor
  }
```

### 3.5 Notifications, support, badges and public leaderboards

```mermaid
erDiagram
  ASP_NET_USERS ||--o{ NOTIFICATIONS : receives
  ASP_NET_USERS ||--o{ PUSH_SUBSCRIPTIONS : registers
  STUDENT_PROFILES ||--o{ SUPPORT_TICKETS : opens
  SUPPORT_TICKETS ||--o{ SUPPORT_REPLIES : contains
  SUPPORT_REPLIES ||--o{ SUPPORT_ATTACHMENTS : attaches
  BADGE_DEFINITIONS ||--o{ STUDENT_BADGES : awards
  STUDENT_PROFILES ||--o{ STUDENT_BADGES : earns
  LEADERBOARD_SNAPSHOTS ||--o{ LEADERBOARD_ENTRIES : contains
  STUDENT_PROFILES ||--o{ LEADERBOARD_ENTRIES : ranks

  NOTIFICATIONS {
    uuid id PK
    uuid recipient_user_id FK
    string category
    timestamptz read_at
  }
  PUSH_SUBSCRIPTIONS {
    uuid id PK
    uuid user_id FK
    string endpoint_hash
    timestamptz revoked_at
  }
  SUPPORT_TICKETS {
    uuid id PK
    uuid student_id FK
    string ticket_number UK
    string state
  }
  SUPPORT_REPLIES {
    uuid id PK
    uuid ticket_id FK
    uuid author_user_id FK
  }
  SUPPORT_ATTACHMENTS {
    uuid id PK
    uuid reply_id FK
    string storage_key
  }
  BADGE_DEFINITIONS {
    uuid id PK
    string badge_key UK
    int rule_version
  }
  STUDENT_BADGES {
    uuid id PK
    uuid student_id FK
    uuid badge_id FK
    timestamptz awarded_at
  }
  LEADERBOARD_SNAPSHOTS {
    uuid id PK
    string category
    string formula_version
    timestamptz generated_at
  }
  LEADERBOARD_ENTRIES {
    uuid id PK
    uuid snapshot_id FK
    uuid student_id FK
    int rank
  }
```

## 4. Detailed table catalogue

The table catalogue below identifies required columns and integrity rules. Identity framework tables are created by ASP.NET Core Identity migrations and should not be hand-maintained outside that framework.

### 4.1 Identity and student

| Table | Important columns | Keys and constraints |
|---|---|---|
| `asp_net_users` | id, email, normalized_email, password_hash, email_confirmed, lockout fields | PK id; unique normalized_email; Identity-managed |
| `student_profiles` | id, user_id, full_name, phone, birth_date, governorate, avatar_storage_key, public_slug, created_at, updated_at | PK; unique user_id; unique public_slug when not null; FK user |
| `student_grade_enrollments` | id, student_id, grade_id, started_at, ended_at, status | FK student/grade; ended_at >= started_at; index student/status |
| `student_consents` | id, student_id, consent_type, policy_version, granted_by_user_id, granted_at, withdrawn_at, allowed_fields jsonb | FK student; immutable grant/withdrawal history; index student/type/latest |
| `audit_events` | id, actor_user_id, action, entity_type, entity_id, occurred_at, correlation_id, metadata jsonb | FK actor nullable for system; append-only; indexes entity/time and actor/time |

Profile email is sourced from Identity, not duplicated in student_profiles. Changing email must use Identity's confirmation workflow. Public visibility is not inferred from account creation; it requires a valid consent record.

### 4.2 Grades, courses and lessons

| Table | Important columns | Keys and constraints |
|---|---|---|
| `grades` | id, code, name_ar, name_en, sort_order, is_active | unique code; unique sort_order |
| `courses` | id, grade_id, slug, title_ar, title_en, description_ar, description_en, cover_storage_key, status, published_at | FK grade; unique slug; index grade/status |
| `course_plans` | id, plan_code, name_ar, name_en, duration_months, is_active | unique plan_code; duration_months > 0 |
| `course_prices` | id, course_id nullable, plan_id nullable, amount_minor, currency_code, valid_from, valid_to | exactly one of course_id or plan_id; amount_minor >= 0; valid_to > valid_from; currency ISO code |
| `course_lessons` | id, course_id, title_ar, title_en, description_ar, description_en, order_index, status, available_from, published_at | FK course; unique (course_id, order_index); index course/status/order |
| `lesson_resources` | id, lesson_id, resource_type, title_ar, title_en, storage_key, external_url, status | FK lesson; check resource target matches type; index lesson/status |

Course purchase price and subscription plan price are distinct catalog concepts. A course can have a one-time price and/or be included in a subscription plan. The exact commercial rules must be finalized before migration.

### 4.3 Media

| Table | Important columns | Keys and constraints |
|---|---|---|
| `media_assets` | id, lesson_id, current_version_id nullable, state, created_at | FK lesson; current version must belong to same asset (enforce in service or deferred trigger) |
| `media_versions` | id, asset_id, version_number, source_filename, source_mime_type, source_bytes, source_sha256, duration_ms, processing_state, created_by_user_id, published_at, deleted_at | unique (asset_id, version_number); source_bytes >= 0; SHA-256 format validation |
| `media_renditions` | id, media_version_id, rendition_key, container, video_codec, audio_codec, width, height, bitrate, total_bytes, state | unique (media_version_id, rendition_key); rendition_key in source/360p/480p/720p/1080p |
| `media_upload_sessions` | id, media_version_id, uploader_user_id, expected_bytes, expected_sha256, chunk_size_bytes, state, expires_at, idempotency_key, completed_at | unique uploader/idempotency key; expected_bytes >= 0; index state/expiry |
| `media_upload_chunks` | id, upload_session_id, chunk_index, payload, byte_length, sha256, received_at | unique (upload_session_id, chunk_index); byte_length = octet_length(payload); payload non-empty |
| `media_objects` | id, media_version_id, rendition_id nullable, object_type, sequence_number, object_name, content_type, byte_length, sha256, payload, text_content nullable | unique version/rendition/type/sequence; exactly one of payload/text_content; byte_length matches binary payload |
| `playback_grants` | id, student_id, media_version_id, token_hash, issued_at, expires_at, revoked_at | unique token_hash; expires_at > issued_at; index student/expiry and version/expiry |
| `playback_progress_events` | id, student_id, lesson_id, media_version_id, position_ms, observed_duration_ms, event_key, occurred_at | unique student/event_key; non-negative positions; index student/lesson/time |

**Important media-model clarification:** the ERD intentionally distinguishes upload chunks from finalized HLS objects. The source is retained as approved; FFmpeg output renditions and HLS playlists/segments are stored as finalized media objects. Do not duplicate the full original video in every rendition record. Store source bytes as chunk/object rows and metadata in media_versions. The exact physical representation (one row per bounded chunk vs PostgreSQL large objects) must be selected after a benchmark; this design assumes bounded BYTEA rows.

Do not use a `bytea` source column on `media_versions` for a potentially very large full source. The column shown in the catalogue is metadata length only; the actual bytes are held in chunk/object rows. This supersedes the simplified illustrative diagram's source_metadata placeholder.

### 4.4 Commerce and manual payment

| Table | Important columns | Keys and constraints |
|---|---|---|
| `payment_methods` | id, method_code, display_name_ar, display_name_en, instructions_ar, instructions_en, enabled, sort_order | unique method_code |
| `purchase_orders` | id, student_id, order_number, currency_code, subtotal_minor, discount_minor, total_minor, status, created_at, expires_at | unique order_number; totals non-negative; total = subtotal - discount |
| `purchase_items` | id, order_id, item_type, course_id nullable, plan_id nullable, item_name_snapshot, quantity, unit_amount_minor, currency_code, line_total_minor | FK order; exactly one target; quantity > 0; immutable snapshot |
| `payment_submissions` | id, order_id, student_id, payment_method_id, transfer_reference, proof_storage_key, submitted_at, review_status | FKs; index status/submitted_at and student/submitted_at |
| `payment_reviews` | id, payment_submission_id, doctor_user_id, decision, reason, reviewed_at | FK submission/doctor; append-only review history |
| `entitlements` | id, student_id, purchase_item_id, course_id nullable, plan_id nullable, starts_at, ends_at, status, revoked_at | unique purchase_item_id where one grant per item; valid date range; student/status/ends index |
| `subscriptions` | id, student_id, plan_id, originating_order_item_id, period_starts_at, period_ends_at, status, cancelled_at | FK student/plan/order item; date check; student/status index |

One-time course purchases create course-specific entitlements. Subscription entitlements may be evaluated from an active subscription plan; if course inclusion needs explicit auditing, create subscription_entitlement_courses or materialized entitlement rows in a transactional service. The final strategy must be selected before implementation. No automatic renewal is assumed.

Payment submission and review are separate records so resubmission and review history can be retained. The proof itself remains in private object storage. Only the student owner and doctor can access it.

### 4.5 Quizzes and grading

| Table | Important columns | Keys and constraints |
|---|---|---|
| `quizzes` | id, course_id nullable, lesson_id nullable, title_ar, title_en, status, opens_at, closes_at | at least one course/lesson scope; scope consistency validation |
| `quiz_versions` | id, quiz_id, version_number, settings jsonb, published_at, created_by_user_id | unique (quiz_id, version_number); immutable once published |
| `questions` | id, question_type, content jsonb, explanation jsonb, created_by_user_id, status | constrained question_type; content schema validation |
| `question_options` | id, question_id, option_key, content jsonb, sort_order | unique question/option_key |
| `quiz_version_questions` | id, quiz_version_id, question_id, order_index, marks_minor, question_snapshot jsonb | unique version/order; marks >= 0; immutable snapshot |
| `quiz_attempts` | id, quiz_version_id, student_id, attempt_number, started_at, deadline_at, submitted_at, status, total_marks_minor, score_minor, released_at | unique student/version/attempt_number; score <= total marks |
| `attempt_questions` | id, attempt_id, quiz_version_question_id, order_index, snapshot jsonb | unique attempt/order |
| `attempt_answers` | id, attempt_question_id, answer_payload jsonb, saved_at, grading_state, awarded_marks_minor, grader_user_id | unique attempt_question; awarded marks >= 0 |
| `grade_adjustments` | id, attempt_answer_id, previous_marks_minor, new_marks_minor, reason, actor_user_id, created_at | append-only; non-negative marks |

Quiz versions and attempt snapshots preserve the exact question content and order used when the student started. Question bank edits must not change a previously published version or a submitted attempt.

### 4.6 Homework

| Table | Important columns | Keys and constraints |
|---|---|---|
| `homework` | id, course_id nullable, lesson_id nullable, title_ar, title_en, instructions_ar, instructions_en, opens_at, due_at, allow_late, max_attempts, status | date checks; max_attempts > 0 |
| `homework_submissions` | id, homework_id, student_id, attempt_number, answer_text, submitted_at, status, late_flag | unique homework/student/attempt_number |
| `homework_attachments` | id, submission_id, storage_key, original_filename, content_type, byte_length, sha256 | FK submission; size > 0 |
| `homework_feedback` | id, submission_id, grader_user_id, feedback, awarded_marks_minor, returned_at | FK submission/grader; append-only feedback history |

### 4.7 Notifications, support and announcements

| Table | Important columns | Keys and constraints |
|---|---|---|
| `notifications` | id, recipient_user_id, category, title_ar, title_en, body_ar, body_en, target_path, read_at, created_at, deduplication_key | unique recipient/deduplication_key where key not null; index recipient/created_at |
| `push_subscriptions` | id, user_id, endpoint_encrypted, endpoint_hash, p256dh_encrypted, auth_encrypted, created_at, last_used_at, revoked_at | unique endpoint_hash; never store unencrypted push secrets |
| `announcements` | id, title_ar, title_en, body_ar, body_en, audience_scope, starts_at, ends_at, status, created_by_user_id | index status/window |
| `support_tickets` | id, student_id, ticket_number, category, subject, initial_description, state, created_at, updated_at, closed_at | unique ticket_number; index student/created_at and state/updated_at |
| `support_replies` | id, ticket_id, author_user_id, body, created_at, is_internal | FK ticket/author; index ticket/created_at |
| `support_attachments` | id, ticket_id nullable, reply_id nullable, storage_key, filename, content_type, byte_length | exactly one parent; private storage |
| `outbox_messages` | id, event_type, aggregate_id, payload jsonb, created_at, processed_at, attempts, next_attempt_at, last_error | index pending delivery; idempotent consumers |

### 4.8 Achievements and leaderboard

| Table | Important columns | Keys and constraints |
|---|---|---|
| `badge_definitions` | id, badge_key, title_ar, title_en, description_ar, description_en, rule_version, active | unique badge_key/rule_version |
| `student_badges` | id, student_id, badge_definition_id, awarded_at, evidence jsonb | unique student/badge definition |
| `leaderboard_snapshots` | id, category, grade_id nullable, course_id nullable, period_start, period_end, formula_version, generated_at | index category/period/generated |
| `leaderboard_entries` | id, snapshot_id, student_id, rank, metric_value, public_name_snapshot, avatar_storage_key_snapshot | unique snapshot/rank; unique snapshot/student |
| `public_student_profiles` (optional projection) | student_id, public_slug, approved_name, avatar_key, consent_version, refreshed_at | unique student and slug; projection must be rebuilt/hidden on consent withdrawal |

Only consented eligible profiles may be included in public leaderboard snapshots. On consent withdrawal, hide the public profile immediately and invalidate/rebuild affected public snapshots. Avoid exposing birth date, phone, email, governorate, payments, private grades, or support activity.

## 5. Key indexes and query patterns

Create indexes based on actual query paths and verify with `EXPLAIN (ANALYZE, BUFFERS)` using representative data.

| Query path | Suggested index |
|---|---|
| Student profile by user | unique btree `student_profiles(user_id)` |
| Active grade enrollment | btree `student_grade_enrollments(student_id, status, started_at desc)` |
| Published courses by grade | partial btree `courses(grade_id, published_at desc) where status = 'published'` |
| Ordered lessons in course | unique btree `course_lessons(course_id, order_index)` |
| Current entitlements | btree `entitlements(student_id, status, ends_at)` |
| Payment review queue | btree `payment_submissions(review_status, submitted_at)` |
| Student payment history | btree `payment_submissions(student_id, submitted_at desc)` |
| Media upload recovery | btree `media_upload_sessions(uploader_user_id, state, expires_at)` |
| Chunk retrieval | unique btree `media_upload_chunks(upload_session_id, chunk_index)` |
| HLS object retrieval | unique btree `media_objects(media_version_id, rendition_id, object_type, sequence_number)` |
| Student quiz history | btree `quiz_attempts(student_id, submitted_at desc)` |
| Pending homework grading | btree `homework_submissions(status, submitted_at)` |
| Notification inbox | btree `notifications(recipient_user_id, created_at desc)` |
| Ticket queue | btree `support_tickets(state, updated_at desc)` |
| Student tickets | btree `support_tickets(student_id, created_at desc)` |
| Leaderboard page | unique btree `leaderboard_entries(snapshot_id, rank)` |

Do not add indexes to every column. Indexes increase write cost and storage. Confirm all foreign-key columns used in joins/deletes have supporting indexes where PostgreSQL does not automatically create them.

## 6. Critical constraints and transactional rules

### Payment approval
- Lock the payment submission row or use a conditional state transition.
- Reject repeated decisions unless the operation explicitly records a correction.
- Create the entitlement and update payment status in one transaction.
- Enforce one entitlement per purchase item using a unique constraint.
- Insert an outbox event in the same transaction.
- Record the doctor actor and reason in payment_reviews and audit_events.

### Video upload and publication
- Upload chunk index is unique within an upload session.
- Verify per-chunk and full-file checksums.
- Do not mark upload complete until expected byte count and whole-file checksum match.
- Processing output is not visible to students until all required renditions validate and a doctor publishes the version.
- The asset's current_version_id changes atomically.
- Previous published version remains recoverable until the doctor explicitly deletes it.
- A deletion workflow must revoke grants, hide manifests, remove dependent chunks/objects, and record an audit event.

### Quiz attempts
- Unique attempt number per student and quiz version.
- Server owns started_at, deadline_at, submitted_at, and score.
- Submission must be an atomic state transition.
- Published quiz version and attempt snapshots are immutable.
- Grade adjustment requires actor, reason, previous value, and new value.

### Consent and public visibility
- Consent records are versioned and time-stamped.
- Withdrawal takes effect immediately in all public read paths.
- Public endpoints use a narrow projection, never direct student profile entities.
- Leaderboard generation filters consent and eligibility before ranking/publication.

### Progress
- Client events are hints, not authoritative totals.
- Deduplicate playback events.
- Server derives progress from validated events and lesson duration.
- The proposed 90% completion threshold remains a configurable, unapproved rule until owner confirmation.

## 7. Video BYTEA physical-design decision gate

The chosen requirement remains PostgreSQL BYTEA storage. The physical implementation must be benchmarked before production:

1. Compare bounded BYTEA chunk rows with PostgreSQL large-object behavior for upload, sequential streaming, concurrent HLS segment reads, backup, and restore.
2. Measure database growth for source plus four renditions and HLS segment duplication.
3. Test resumable uploads with interrupted mobile connections and duplicate chunk retries.
4. Stream database reads with bounded memory; do not materialize entire videos in application memory.
5. Evaluate table partitioning by creation period or media version only if measured scale justifies it.
6. Define retention for abandoned upload sessions and failed processing output.
7. Verify backup/restore RPO and RTO with representative media volume.
8. Keep all media private; playback endpoints validate entitlement and short-lived playback grants.

**No application-level fixed maximum is introduced for the original video.** Operational safeguards must still reject files that cannot be stored or processed safely under available capacity and resource budgets.

## 8. Deletion, archival and retention

- Course/lesson archival hides content while preserving student history and financial records.
- Student account deletion must be a controlled workflow that evaluates legal/financial retention, anonymization, consent withdrawal, and learning-record retention.
- Payment and grading audit trails must not be silently overwritten.
- Media version deletion is a separate doctor action with confirmation and audit.
- Private attachment deletion must remove object-storage content and metadata according to retention policy.
- Push subscription revocation removes the endpoint and encrypted key material.
- Retention durations require owner/legal review before production.

## 9. Migration and seeding plan

### Initial migrations
1. Identity tables and role/policy seed.
2. Grades and catalog.
3. Student profiles, grade enrollment, consent.
4. Courses, plans, prices, lessons, resources.
5. Media assets, versions, upload sessions/chunks, renditions/objects.
6. Orders, payment methods, payment submissions/reviews, entitlements, subscriptions.
7. Quizzes, question bank, versions, attempts, grading.
8. Homework and submissions.
9. Notifications, push subscriptions, announcements, outbox.
10. Support, achievements, leaderboard, audit events.

### Seed data
- Three grades only: first, second, third secondary.
- One Doctor/Admin role and one initial doctor account provisioned securely outside source control.
- No real student accounts or payment credentials in seed scripts.
- Payment method names and instructions are configured by the doctor after deployment.
- Currency must not be seeded until the owner confirms it.
- No fake courses, fake payment approvals, or fabricated leaderboard entries.

## 10. Required tests before accepting migrations

- All FK and unique constraints behave as intended.
- Course price checks prevent ambiguous course/plan price rows.
- Payment approval is idempotent under concurrent requests.
- Entitlement expiration blocks protected API and media access.
- Quiz published snapshots remain unchanged after editing the question bank.
- A student cannot read another student's profile, payment proof, attempts, submissions, tickets, or notifications.
- Consent withdrawal hides public achiever pages and leaderboard entries immediately.
- Upload retries do not duplicate chunks; invalid checksums are rejected.
- Media publication cannot point to a partially processed version.
- Media stream reads stay within bounded memory under concurrent playback.
- Backup and restore include media BYTEA data and meet the agreed recovery objectives.

## 11. Owner decisions still required

The database structure deliberately leaves these values configurable or unresolved:
- Currency code and tax rules.
- Subscription course inclusion rules and whether plans grant all courses in a grade or a curated list.
- Refund/cancellation/partial payment policies.
- Final student grade progression and historical enrollment rules.
- Public display name policy and guardian consent workflow.
- Leaderboard formula, periods, tie-breaking, and eligibility.
- Video progress completion threshold.
- Non-video file size/type/retention limits.
- Media chunk size, partitioning, and BYTEA/large-object physical strategy after benchmarks.
- Retention and account-deletion legal requirements.

## 12. Review checklist

- [ ] Approve UUID key strategy for ASP.NET Core Identity and domain tables.
- [ ] Confirm course vs subscription entitlement model.
- [ ] Review all entity relationships and delete behaviors.
- [ ] Review payment and grading immutability/audit strategy.
- [ ] Confirm consent model and public profile projection.
- [ ] Approve media chunk/object representation for prototype benchmarking.
- [ ] Review indexes against expected dashboard and student query patterns.
- [ ] Confirm unresolved commercial/legal policies remain configurable.
- [ ] Approve conversion of this logical model into EF Core entities and migrations only after this review.

**No SQL migration or application code is included in this document.**


## 13. Resolved technical recommendations — review revision 0.2

This section resolves the three implementation ambiguities identified during the PR review. It is a recommended technical baseline for owner review; it does not override product or commercial decisions that were not supplied.

### 13.1 Identity key strategy: UUID / Guid

Adopt UUID keys consistently:
- Configure ASP.NET Core Identity with `IdentityUser<Guid>` (or a project-specific user type deriving from it) and `IdentityRole<Guid>`.
- Configure the Identity EF Core stores and database context with the same Guid key type.
- Use PostgreSQL `uuid` for Identity user/role IDs and every domain FK that references them.
- Use `Guid` in C# domain entities and DTOs for identifiers.
- Generate IDs in the application using `Guid.NewGuid()` initially; UUIDv7 may be evaluated later if ordered inserts become beneficial, but is not required for the first release.
- Do not mix string Identity IDs with UUID domain foreign keys. If the project has already generated migrations or persisted data using another key type, stop and create an explicit migration plan rather than changing the key type in place.

**Reason:** UUID/Guid provides one consistent identifier type across Identity and domain modules and matches the current logical model. The decision must be made before the first production migration.

### 13.2 Subscription scope and course entitlements

Use an explicit many-to-many plan-to-course mapping. Do not infer that a monthly or annual subscription automatically includes every course in a grade.

Add:
- `subscription_plan_courses`: `id`, `plan_id`, `course_id`, `created_at`; unique (`plan_id`, `course_id`); FKs to course_plans and courses.
- `entitlements`: retain one normalized course entitlement per student/course access grant. Add nullable `subscription_id` and nullable `purchase_item_id`; exactly one source must be populated. Add `source_type` constrained to `course_purchase` or `subscription`.
- For one-time purchases, create one entitlement for the purchased course.
- For a subscription, create one entitlement for each course currently mapped to the purchased plan, with starts/ends bounded by the subscription period.
- When the doctor changes a plan's course mapping, apply the change prospectively to new subscription periods by default. Do not silently revoke access already granted for a paid period. Any mid-period inclusion/removal policy requires an explicit business rule.
- On subscription expiry/cancellation, the associated subscription-sourced entitlements expire or are revoked according to the recorded period; course-purchase entitlements remain independent.
- Use a transaction and idempotency key when generating subscription entitlements. Enforce uniqueness for the same subscription/course/period so retries cannot duplicate access.

This design supports monthly/yearly plans covering a curated set of courses, without assuming "all courses in a grade". The doctor can manage plan membership in the admin interface. The exact commercial policy for plan changes and refunds remains an owner decision.

### 13.3 Video upload-to-HLS lifecycle and source-of-truth

Use `media_upload_chunks` as the durable chunk store for the original source file after a successful upload. Do not copy the full original into a second BYTEA column or duplicate it in `media_objects`.

Lifecycle:
1. Create `media_versions` and `media_upload_sessions` in a pending state.
2. Accept each upload chunk into `media_upload_chunks`, unique by (`upload_session_id`, `chunk_index`), validating byte length and SHA-256.
3. On completion, verify expected chunk count, total bytes, ordering/coverage, and whole-source checksum. Mark the upload session completed and the media version source-validated in one transaction.
4. Keep completed upload chunks immutable and associated with the media version as the canonical source bytes. Expiration cleanup may delete only abandoned/failed sessions, never a completed session referenced by a retained media version.
5. Queue FFmpeg processing. The worker reads source chunks sequentially using bounded buffers and writes temporary processing output outside the database only for the duration required by FFmpeg; temporary files are cleaned after success/failure according to retry policy.
6. Store generated 360p, 480p, 720p, and 1080p rendition metadata in `media_renditions`. Store HLS playlists/manifests as `media_objects` text content and HLS segments as `media_objects` BYTEA payloads. Use a stable rendition/object sequence and checksum.
7. Validate every playlist reference, segment count, checksum, codec/container, and required rendition before marking the version Ready.
8. The doctor previews and publishes the version. Update `media_assets.current_version_id` atomically. Keep the previous version and its source chunks/objects until explicit deletion.
9. For rollback, point the asset back to the previous Ready/Published version; do not rewrite media bytes.
10. For final deletion, revoke playback grants, make manifests unavailable, delete source chunks and generated objects, then mark the version deleted and write an audit event. Ensure the deletion transaction/workflow is retryable and idempotent.

**Required schema adjustments:**
- Add `media_upload_sessions.media_version_id` FK and a unique constraint ensuring one canonical completed source upload per media version (unless a deliberate replacement upload attempt is recorded separately).
- Add `media_upload_chunks.media_version_id` only if it simplifies direct streaming; otherwise resolve the version through the upload session. Do not duplicate payload bytes.
- Constrain `media_objects.object_type` to `hls_playlist` or `hls_segment` in the initial implementation. Source bytes remain in `media_upload_chunks`.
- Remove the illustrative `bytea source_metadata` field from the media_versions ER diagram; `media_versions` stores source metadata and checksum only.
- The cyclic `media_assets.current_version_id` relationship must ensure the selected version belongs to the same asset. Implement this using a deferred constraint trigger or enforce it in a transactionally scoped application service with integration tests. A simple FK alone does not enforce same-asset ownership.

### 13.4 Migration implementation order for these decisions

1. Configure Guid-based Identity before creating the initial migration.
2. Create course_plans and courses, then subscription_plan_courses.
3. Create orders, purchase items, subscriptions, and normalized entitlements with exactly-one-source constraints.
4. Create media assets/versions/upload sessions/chunks, then renditions and HLS media objects.
5. Add the same-asset current-version invariant and transactional service tests.
6. Add indexes and unique constraints only after checking the final FK and access paths.

### 13.5 Review revision checklist

- [x] Recommend one UUID/Guid key type for Identity and domain entities.
- [x] Define explicit plan-to-course membership rather than assuming all-grade access.
- [x] Define normalized course entitlements for both one-time purchases and subscriptions.
- [x] Define canonical source chunk retention and HLS output storage without duplicating the original video.
- [x] Clarify same-asset validation for the current published media version.
- [ ] Owner review and approval before generating EF Core migrations.

