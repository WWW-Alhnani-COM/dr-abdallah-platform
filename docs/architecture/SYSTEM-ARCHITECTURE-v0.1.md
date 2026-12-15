# Dr Abdallah Platform — System Architecture & Technical Blueprint

**Document ID:** DR-ARCH  
**Version:** 0.1  
**Status:** Draft for owner review  
**Related documents:**
- `docs/requirements/SRS-v0.1.md`
- `docs/requirements/ARCHITECTURE-DECISIONS-v0.2.md`

## 1. Purpose and scope

This blueprint translates the approved product requirements and the technical recommendations into a buildable system design. It defines the logical architecture, module boundaries, data model, API conventions, security boundaries, media pipeline, frontend route map, and implementation sequence.

This is a design document only. It does not claim that the application modules, database migrations, hosting resources, or media pipeline have been implemented.

## 2. Architecture decisions

| Concern | Baseline |
|---|---|
| Application style | Modular monolith |
| Web client | Next.js, React, TypeScript |
| API | ASP.NET Core Web API, C# / .NET 10 |
| Persistence | PostgreSQL |
| ORM | Entity Framework Core |
| Identity | ASP.NET Core Identity |
| Background jobs | Hangfire using PostgreSQL storage |
| Real-time | SignalR |
| Video processing | FFmpeg worker; source and HLS binary assets stored in PostgreSQL BYTEA chunks |
| Non-video files | Private object storage; metadata in PostgreSQL |
| API contract | REST + OpenAPI; SignalR for live updates |
| Localization | Arabic RTL default and English LTR |
| Administration | One Doctor/Admin role; no staff roles in current scope |

Use a modular monolith initially. Keep modules separated by domain contracts and application services, not by deploying a network of microservices prematurely. The API and background worker may run as separate processes from the same solution.

## 3. High-level component architecture

```mermaid
flowchart TB
  Browser[Student / Public / Doctor Browser]
  Web[Next.js Web App]
  API[ASP.NET Core API]
  Identity[Identity & Authorization]
  Modules[Application Modules]
  DB[(PostgreSQL)]
  Jobs[Hangfire Workers]
  FFmpeg[FFmpeg Media Processor]
  Storage[(Private Object Storage)]
  Push[Web Push Service]
  Email[Email Provider Adapter]

  Browser --> Web
  Web -->|HTTPS REST| API
  Web <-->|SignalR| API
  API --> Identity
  API --> Modules
  Modules --> DB
  API --> Jobs
  Jobs --> DB
  Jobs --> FFmpeg
  FFmpeg --> DB
  Modules --> Storage
  Jobs --> Push
  Jobs --> Email
```

**Trust boundaries**
- Browser code is untrusted. All authorization, pricing, grades, payment decisions, and progress calculations are enforced server-side.
- Public endpoints expose explicit public DTOs only.
- Private media and attachments require a fresh authorization check or short-lived access grant.
- Background jobs use least-privilege service identities and idempotent handlers.
- Secrets are supplied through deployment secret storage, never committed to Git.

## 4. Backend solution structure

Suggested solution layout:

```text
backend/
  DrAbdallah.sln
  src/
    DrAbdallah.Api/
      Controllers/
      Middleware/
      Filters/
      Hubs/
      OpenApi/
      Program.cs
    DrAbdallah.Application/
      Abstractions/
      Common/
      Modules/
        Accounts/
        Students/
        Catalog/
        Courses/
        Lessons/
        Media/
        Assessments/
        Homework/
        Commerce/
        Payments/
        Progress/
        Notifications/
        Support/
        Achievements/
        Reporting/
    DrAbdallah.Domain/
      Common/
      Accounts/
      Students/
      Catalog/
      Courses/
      Media/
      Assessments/
      Homework/
      Commerce/
      Payments/
      Progress/
      Notifications/
      Support/
      Achievements/
    DrAbdallah.Infrastructure/
      Persistence/
        Configurations/
        Migrations/
      Identity/
      Email/
      ObjectStorage/
      Media/
      Jobs/
      Push/
    DrAbdallah.Worker/
      Jobs/
      Media/
  tests/
    DrAbdallah.UnitTests/
    DrAbdallah.IntegrationTests/
    DrAbdallah.ArchitectureTests/
```

### Module ownership

| Module | Owns |
|---|---|
| Accounts | Registration, login, verification, password reset, Google identity linking, sessions |
| Students | Student profile, grade enrollment, profile visibility and consent |
| Catalog | Grade catalog, course catalog, public course details, pricing display |
| Courses | Course lifecycle, course access policy, lesson ordering/publication |
| Lessons | Lesson metadata, attached resources, lesson availability |
| Media | Upload sessions, media assets/versions/chunks, FFmpeg jobs, manifests, playback grants |
| Assessments | Quiz definitions/versions, question bank, attempts, answers, grading |
| Homework | Homework definitions, submissions, attachments, grading and feedback |
| Commerce | Products/plans, purchases, subscriptions, entitlements and expiry |
| Payments | Manual payment instructions, transfer proofs, review, approval/rejection, audit |
| Progress | Lesson progress, course progress, activity events and aggregates |
| Notifications | In-app notifications, push subscriptions, broadcast announcements |
| Support | Tickets, replies, attachments, state transitions |
| Achievements | Badge rules, earned badges, leaderboard snapshots and public achiever profiles |
| Reporting | Operational, academic, financial and engagement reports |

Modules must not directly modify another module's tables. Cross-module operations use application interfaces and explicit transactions where a business operation spans modules.

## 5. Core data model

The following is a logical model, not final EF Core migration code. Use UUID primary keys, UTC timestamps, explicit foreign keys, indexes, and concurrency tokens where appropriate. Use soft deletion only where recovery/audit requirements justify it; never use soft deletion as a substitute for access revocation.

### 5.1 Identity and student

- `AspNetUsers`: ASP.NET Identity user record; email normalized and unique.
- `StudentProfiles`: user ID, display/full name, phone, birth date, governorate, avatar storage key, profile completion fields.
- `StudentGradeEnrollments`: student ID, grade ID, active period/status.
- `ExternalLogins`: managed by ASP.NET Identity for Google provider links.
- `StudentConsents`: student ID, consent type, allowed public fields, policy version, granted by, granted at, withdrawn at.
- `UserSessions` (only if additional session inventory is required): device label, created/last-seen/revoked timestamps, refresh-token hash; never store raw refresh tokens.

### 5.2 Academic catalog and lessons

- `Grades`: first, second, third secondary; localized names and sort order.
- `Courses`: grade ID, title/description in Arabic and English, cover key, publication status, course type, access configuration.
- `CoursePrices`: course/plan ID, amount in integer minor units, ISO currency code, effective period.
- `CourseLessons`: course ID, title/description, order index, publication/availability state, optional duration.
- `LessonResources`: lesson ID, resource type (PDF/link/worksheet), title, private storage key or validated URL, publication state.
- `CoursePlans`: monthly/yearly subscription plan definitions and validity duration, if subscription pricing differs from one-off course purchase.

### 5.3 Media

- `MediaAssets`: lesson ID, media purpose, current published version ID, lifecycle state.
- `MediaVersions`: asset ID, monotonically increasing version, source filename metadata, MIME type, byte length, SHA-256 checksum, processing state, created/published timestamps.
- `MediaRenditions`: version ID, rendition key (source/360/480/720/1080), codec/container, dimensions, bitrate, duration, total bytes, processing state.
- `MediaObjects`: rendition/manifest association, object type (source/chunk/playlist/segment), sequence number, content type, byte length, checksum, BYTEA payload or text manifest.
- `MediaUploadSessions`: version ID, upload owner, expected length, chunk size, received bytes, expiry, state, idempotency key.
- `MediaUploadChunks`: upload session ID, chunk index, length, checksum, BYTEA payload, received timestamp.
- `PlaybackProgressEvents`: student ID, lesson/version ID, playback position, observed duration, event timestamp, deduplication key.
- `PlaybackGrants`: student ID, version ID, expiry, revocation state, token hash.

**Media constraints**
- Unique (upload session, chunk index); unique (version, rendition, object type, sequence).
- Validate chunk length and checksum before accepting.
- Do not publish partial renditions.
- A playback grant is not a replacement for checking the student's current entitlement.
- Avoid loading a full media asset into application memory. Stream chunks from database in bounded buffers.
- HLS manifests must not expose database identifiers or unprotected URLs.
- Prototype PostgreSQL large-object/chunk throughput, backup size, restore time, and concurrent streaming before production.

### 5.4 Assessments and homework

- `Quizzes`: lesson/course association, configuration, availability window, status.
- `QuizVersions`: immutable published definition version and scoring configuration.
- `QuestionPools`, `Questions`, `QuestionOptions`: reusable questions and versioned content.
- `QuizVersionQuestions`: question snapshot/order/marks in a version.
- `QuizAttempts`: student ID, quiz version ID, start/submission timestamps, attempt number, status, score, max score, release state.
- `AttemptQuestions`: exact randomized question order and question snapshot references.
- `AttemptAnswers`: answer payload, autosave timestamp, awarded marks, grading state.
- `GradeAdjustments`: attempt/answer ID, previous/new marks, reason, actor, timestamp.
- `Homework`: course/lesson association, instructions, due date, late policy, attempts policy.
- `HomeworkSubmissions`: student ID, attempt number, text, submitted timestamp, status, awarded marks.
- `HomeworkAttachments`: submission ID, private storage key, content metadata.
- `HomeworkFeedback`: grader ID, feedback, grade, returned timestamp.

Published quiz versions are immutable. Editing a quiz creates a new version; existing attempts retain their original version and question order.

### 5.5 Commerce and payments

- `PurchaseOrders`: student ID, order reference, currency, subtotal/discount/total minor units, status, created timestamp.
- `PurchaseItems`: order ID, course/plan reference, item description snapshot, unit amount, quantity.
- `PaymentMethods`: enabled manual methods and public instructions; no payment secrets.
- `PaymentSubmissions`: order ID, student ID, method ID, transfer reference, proof storage key, submitted timestamp, review status.
- `PaymentReviews`: payment submission ID, doctor ID, decision, reason, timestamp.
- `Entitlements`: student ID, course/plan ID, source order item, starts/ends at, status, revoked timestamp.
- `Subscriptions`: student ID, plan ID, current period, status, next renewal eligibility date; renewal remains student-initiated/manual.
- `Discounts` (optional if offers are enabled): rule, validity window, eligible courses, amount/percentage.

Approval must be transactional and idempotent: a payment can grant access only once. Store monetary values as integer minor units with ISO currency codes. Do not assume a default currency until owner approval.

### 5.6 Notifications, support, achievements, reporting

- `Notifications`: recipient, category, localized title/body, target route, read timestamp, created timestamp.
- `PushSubscriptions`: user ID, endpoint, encrypted keys, created/last-used/revoked timestamps.
- `Announcements`: doctor-authored bilingual message, publication window, audience scope.
- `SupportTickets`: student ID, reference number, category, subject, description, state, timestamps.
- `SupportReplies`: ticket ID, author ID, body, created timestamp.
- `SupportAttachments`: ticket/reply ID, private storage key and metadata.
- `BadgeDefinitions`: key, localized title/description, rule version, active state.
- `StudentBadges`: student ID, badge ID, awarded timestamp, evidence reference.
- `LeaderboardSnapshots`: category, grade/course scope, period, formula version, generated timestamp.
- `LeaderboardEntries`: snapshot ID, student ID, rank, metric values; include only eligible consented public profiles.
- `AuditEvents`: actor, action, entity type/ID, timestamp, correlation ID, safe before/after metadata.

## 6. Data integrity and transaction boundaries

1. **Payment approval:** lock or concurrency-check the payment submission; create exactly one entitlement; mark approved; write audit event; enqueue notification in the same transaction/outbox.
2. **Media publication:** publish only after all required renditions and HLS objects validate; update current published version atomically.
3. **Quiz submission:** verify attempt state and server deadline; persist final answers and immutable submission time; enqueue grading/release work.
4. **Consent withdrawal:** update consent state immediately; public profile/leaderboard queries must filter it immediately; refresh cached snapshots.
5. **Entitlement expiry:** all protected lesson and media endpoints check current server-side entitlement, not stale client state.
6. **Notifications:** use an outbox table to avoid losing messages between database commit and background delivery.

## 7. API design

Base path: `/api/v1`. Use REST resources, DTO validation, pagination, consistent error envelopes (Problem Details), correlation IDs, and OpenAPI documentation.

### Accounts
- `POST /auth/register`
- `POST /auth/login`
- `POST /auth/logout`
- `POST /auth/email/verify`
- `POST /auth/email/resend`
- `POST /auth/password/forgot`
- `POST /auth/password/reset`
- `GET /auth/google/start` and provider callback
- `GET /me`, `PATCH /me`, `POST /me/avatar`

### Public catalog and student learning
- `GET /grades`
- `GET /courses`, `GET /courses/{courseId}`
- `GET /courses/{courseId}/lessons`
- `GET /me/dashboard`
- `GET /me/entitlements`
- `GET /lessons/{lessonId}`
- `POST /lessons/{lessonId}/progress`
- `GET /me/progress`

### Media (authenticated, entitlement-checked)
- `POST /doctor/lessons/{lessonId}/media/uploads`
- `PUT /doctor/media/uploads/{uploadId}/chunks/{index}`
- `GET /doctor/media/uploads/{uploadId}`
- `POST /doctor/media/uploads/{uploadId}/complete`
- `POST /doctor/media/versions/{versionId}/process`
- `POST /doctor/media/versions/{versionId}/publish`
- `POST /doctor/media/versions/{versionId}/rollback`
- `DELETE /doctor/media/versions/{versionId}`
- `GET /media/playback/{grantId}/master.m3u8`
- `GET /media/playback/{grantId}/{rendition}/{segment}`

The upload API must support idempotency, checksum verification, resume/status inspection, and bounded chunk sizes. Media delivery must stream data and must not return BYTEA payloads embedded in JSON.

### Assessments and homework
- `GET /quizzes/{quizId}`
- `POST /quizzes/{quizId}/attempts`
- `PUT /attempts/{attemptId}/answers/{questionId}`
- `POST /attempts/{attemptId}/submit`
- `GET /me/attempts`
- `POST /doctor/attempts/{attemptId}/grade`
- `GET /homework`
- `POST /homework/{homeworkId}/submissions`
- `POST /doctor/homework/submissions/{submissionId}/grade`

### Commerce, support, notifications, achievements
- `GET /payment-methods`
- `POST /orders`
- `POST /orders/{orderId}/payment-submissions`
- `GET /doctor/payment-submissions`
- `POST /doctor/payment-submissions/{id}/approve`
- `POST /doctor/payment-submissions/{id}/reject`
- `GET /me/notifications`, `POST /me/notifications/{id}/read`
- `POST /me/push-subscriptions`, `DELETE /me/push-subscriptions/{id}`
- `POST /support/tickets`, `GET /support/tickets`, `GET /support/tickets/{id}`, `POST /doctor/support/tickets/{id}/replies`
- `GET /leaderboards`, `GET /achievers/{publicSlug}`

Doctor endpoints require the single Doctor/Admin policy. Student endpoints require an authenticated student. Public endpoints return only published content and consent-filtered achiever data.

## 8. Authorization model

| Actor | Access |
|---|---|
| Anonymous visitor | Public pages, published catalog, consent-filtered public leaderboard |
| Verified student | Own profile, purchases, entitlements, lessons covered by active entitlement, own tests/homework/progress/tickets |
| Doctor/Admin | Full management of catalog, lessons, media, payments, assessments, students, announcements, support and reports |

Additional rules:
- Require verified email before protected learning or payment submission.
- Never accept student ID from the client when the authenticated user identity can determine it.
- Every student-owned resource query must include the current user scope.
- Payment proof is visible only to its student and doctor.
- Student private fields never appear in public DTOs.
- Doctor administrative actions require audit events.
- Apply rate limits to login, verification resend, password reset, upload initiation, and support creation.

## 9. Frontend route map

### Public
- `/` — home
- `/about`
- `/grades`
- `/grades/[gradeSlug]`
- `/courses`
- `/courses/[courseSlug]`
- `/leaderboard`
- `/achievers/[publicSlug]`
- `/support`
- `/login`
- `/register`
- `/forgot-password`
- `/verify-email`

### Student (authenticated)
- `/student` — dashboard
- `/student/profile`
- `/student/courses`
- `/student/courses/[courseId]`
- `/student/lessons/[lessonId]`
- `/student/assessments`
- `/student/assessments/[quizId]`
- `/student/attempts/[attemptId]`
- `/student/homework`
- `/student/homework/[homeworkId]`
- `/student/payments`
- `/student/orders/[orderId]`
- `/student/notifications`
- `/student/support`
- `/student/support/[ticketId]`

### Doctor/Admin
- `/doctor` — dashboard
- `/doctor/grades`
- `/doctor/courses`
- `/doctor/courses/[courseId]`
- `/doctor/lessons/[lessonId]`
- `/doctor/media`
- `/doctor/assessments`
- `/doctor/assessments/[quizId]`
- `/doctor/homework`
- `/doctor/homework/submissions`
- `/doctor/payments`
- `/doctor/students`
- `/doctor/announcements`
- `/doctor/support`
- `/doctor/leaderboards`
- `/doctor/reports`
- `/doctor/settings`

Protect routes in the UI for navigation quality, but enforce all access in the API. Keep Arabic and English route labels localized; route slugs remain stable and language-neutral.

## 10. Media upload and processing lifecycle

```mermaid
stateDiagram-v2
  [*] --> Created
  Created --> Uploading
  Uploading --> Uploaded
  Uploading --> Failed
  Failed --> Uploading
  Uploaded --> Queued
  Queued --> Processing
  Processing --> Validating
  Validating --> Ready
  Processing --> Failed
  Validating --> Failed
  Ready --> Published
  Published --> Superseded
  Superseded --> Deleted
```

Operational sequence:
1. Doctor creates a media version and upload session.
2. Browser uploads chunks with index, checksum, and idempotency key.
3. API validates and stores each chunk; status endpoint reports received chunks.
4. Completion verifies expected size and whole-file checksum, then queues processing.
5. Worker assembles source in bounded temporary storage, probes media, and runs FFmpeg to generate 360p/480p/720p/1080p outputs and HLS segments.
6. Worker stores rendition objects and manifests in PostgreSQL, verifies checksums and playlist references, then marks version Ready.
7. Doctor previews and publishes. Publication swaps the lesson's current version atomically.
8. Previous version remains recoverable until explicit deletion.

Do not promise DRM or absolute prevention of screen recording. Use entitlement checks, short-lived grants, no public file URLs, and reasonable token/session controls.

## 11. Notifications and real-time events

- Persist notifications before delivery.
- SignalR provides live in-app updates when connected; notification history remains available when offline.
- Web Push is sent only when the user has granted browser permission and registered a valid subscription.
- Email is a separate delivery channel for verification and password reset, and optional operational messages.
- Use retry/backoff, dead-letter visibility, and deduplication keys.
- Events include lesson publication, quiz availability/results, homework deadlines/feedback, payment decisions, entitlement expiry, support replies, and doctor announcements.

## 12. Localization and UI foundation

- Default locale: Arabic; direction RTL.
- English locale: LTR.
- Store content in localized fields or translation records; avoid hard-coded UI strings.
- Identity palette: cyan `#55BFEF`, pale blue `#EAF6FC`, white `#FFFFFF`, black `#111111`.
- Use responsive layouts for phone, tablet, and desktop.
- Store UTC timestamps; display in user-selected locale/time zone.
- Ensure accessible labels, keyboard focus, readable contrast, and responsive media controls.

## 13. Security, privacy, and operational requirements

- HTTPS everywhere; secure, HttpOnly, SameSite cookies for browser sessions where applicable; CSRF protection for cookie-authenticated mutations.
- Password hashing and account lifecycle handled by ASP.NET Core Identity.
- Validate Google OIDC tokens server-side.
- Store secrets only in managed deployment secrets.
- Use least privilege for database roles, workers, and storage credentials.
- Validate upload signatures/content, not just extensions; cap non-video files and rate-limit upload endpoints.
- Encrypt sensitive data in transit and use provider/database encryption at rest where available.
- Audit payment decisions, access grants, media lifecycle, grading changes, consent changes, and doctor actions.
- Avoid logging passwords, tokens, payment proof content, or private student data.
- Establish retention and deletion policies before production.
- Back up PostgreSQL and object storage; test restoration and disaster recovery.
- Monitor API errors, job failures, database capacity, video processing duration, storage growth, and delivery failures.

## 14. Test strategy

### Unit tests
- Pricing and amount calculations.
- Entitlement date/state transitions.
- Progress and leaderboard formula calculations.
- Quiz scoring and time-window rules.
- Consent visibility filtering.
- Upload chunk ordering/checksum validation.

### Integration tests
- Registration, email verification, password reset, Google account linking.
- Payment approval idempotency and entitlement grant.
- Entitlement expiry blocks lesson and media APIs.
- Upload resume after interrupted connection.
- Media version processing, publication, rollback, and deletion.
- Quiz version immutability and attempt submission.
- Student data isolation and doctor-only authorization.
- Consent withdrawal removes public profile visibility.
- Notification outbox retries.

### End-to-end tests
- Student registration through course purchase and lesson playback.
- Student completes quiz and submits homework.
- Doctor approves payment and reviews submissions.
- Doctor uploads/replaces a lesson video.
- Student opens support ticket and receives a reply.
- Arabic/English navigation and RTL/LTR layout.

## 15. Implementation sequence

| Phase | Deliverables | Exit criteria |
|---|---|---|
| 0. Foundation | Monorepo, CI, environment configuration, logging, OpenAPI, database connection | Clean build, migration pipeline, health checks |
| 1. Identity | Registration, verification, login, Google, profile, role policies | Auth integration tests pass |
| 2. Catalog | Grades, courses, lessons, public pages, doctor CRUD | Published catalog and access policies work |
| 3. Commerce | Orders, manual payment proof, review, entitlements | Approval idempotency and expiry tests pass |
| 4. Learning | Student dashboard, lesson view, PDF resources, progress | Entitled-only content and progress tests pass |
| 5. Media prototype | Chunked BYTEA upload, FFmpeg, HLS storage/streaming | Capacity, playback, interruption, restore tests pass |
| 6. Assessments | Quiz versions, attempts, grading, homework | Scoring, timeout, manual grading tests pass |
| 7. Engagement | Notifications, support, badges, leaderboard, public profiles | Consent and notification tests pass |
| 8. Reporting & hardening | Reports, security review, performance, backups, deployment | Production acceptance checklist passed |

Media prototype is a release gate before large-scale video ingestion. Do not upload the entire course library until database capacity and restore performance are demonstrated.

## 16. Decisions intentionally not fixed here

The following remain owner decisions from the ADR:
- Email provider and sender domain.
- Google Cloud project configuration.
- Hosting provider, deployment region, budget, and capacity target.
- Private object-storage provider.
- Leaderboard weights and evaluation windows.
- Consent wording and guardian workflow.
- Currency, tax jurisdiction, invoice/refund/cancellation rules.
- Final file limits and upload chunk tuning.
- Confirmation of the proposed 90% video progress threshold.
- Quiz attempts, retake, timeout, late work, result release, and appeal policy.

## 17. Review checklist

- [ ] Confirm logical architecture and module boundaries.
- [ ] Review database entity groups and media schema before ERD/migrations.
- [ ] Approve API resource boundaries and naming.
- [ ] Approve public/student/doctor route map.
- [ ] Review authorization matrix and consent enforcement.
- [ ] Confirm that video remains PostgreSQL BYTEA and non-video files use private object storage.
- [ ] Approve implementation sequence and media prototype release gate.

**No application code, migrations, or infrastructure are included in this change.**
