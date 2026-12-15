# Dr Abdallah Platform — Architecture & Product Decision Recommendations

**Document ID:** DR-ABD-ADR  
**Version:** 0.2  
**Status:** Recommendations prepared for owner review  
**Related specification:** `docs/requirements/SRS-v0.1.md`  
**Branch:** `docs/architecture-decisions-v0.2`

## 1. Purpose and decision policy

This document resolves the technical design questions that can be answered without changing previously approved product requirements. It distinguishes:
- **Recommended baseline:** a concrete technical direction that follows the owner's existing requirements and can be used as the implementation baseline after this review.
- **Owner decision required:** a business, legal, privacy, commercial, or provider-specific choice that must not be guessed by the engineering team.

The existing SRS remains the source of approved product requirements. This document supplements it; it does not silently change approved requirements. No infrastructure, paid provider, credentials, or production resource is created by this document.

## 2. Decision summary

| ID | Topic | Recommendation | Disposition |
|---|---|---|---|
| OD-01 | Video persistence | Store source and HLS assets in PostgreSQL BYTEA using chunked records and streaming endpoints | Recommended baseline; capacity proof required |
| OD-02 | Video replacement | Keep the previous version until the replacement passes processing and playback validation; retain it for rollback until the doctor explicitly deletes it | Recommended baseline |
| OD-03 | Email | Use a provider-neutral email adapter with SMTP/API support; select the actual provider only after delivery tests and account setup | Provider selection requires owner |
| OD-04 | Google OAuth | Use Google Identity OAuth 2.0 / OpenID Connect authorization-code flow with PKCE where applicable; secrets only in deployment secret storage | Recommended baseline; Google project setup required |
| OD-05 | Hosting | Separate Next.js frontend, ASP.NET Core API/worker, and managed PostgreSQL; keep video bytes in PostgreSQL as selected | Topology recommended; vendors/regions require owner |
| OD-06 | PDF/images | Use private object storage for PDFs and uploaded images, with database metadata and signed/authorized delivery; video remains in PostgreSQL | Storage model recommended; provider requires owner |
| OD-07 | Leaderboard | Deterministic, time-bounded, eligibility-filtered rankings with documented category-specific metrics and tie-breakers | Formula baseline proposed; owner review before publication |
| OD-08 | Student privacy | Private by default; publish identifiable profile data only after recorded consent, with guardian consent for minors where legally required; withdrawal hides public profile promptly | Privacy policy/consent wording requires owner/legal review |
| OD-09 | Commerce | No currency, tax, refund, or invoice jurisdiction is assumed; manual payment remains; no automatic renewal charge | Business decisions require owner |
| OD-10 | Limits | Configurable limits, measured upload chunks, attachment caps, rate limits, and capacity-based safeguards; no arbitrary fixed maximum for original video | Technical safeguards recommended; final values after load testing |
| OD-11 | Progress | Count only published, entitled course lessons; completion uses a configurable watch threshold plus explicit completion state; calculate from server-side events | Recommended baseline; threshold value proposed |
| OD-12 | Assessment | Versioned quiz attempts, immutable submitted answers, server-side timing/scoring, deterministic objective grading, manual grading for subjective answers | Recommended baseline; policy defaults require owner review |

## 3. Detailed recommendations

### OD-01 — PostgreSQL video and HLS persistence

**Recommendation**
1. Preserve the selected PostgreSQL BYTEA direction for the original video and all four renditions (360p, 480p, 720p, 1080p).
2. Never put an entire large video in one application-memory buffer or one ordinary request. Receive resumable upload chunks and persist each chunk as an independently addressable BYTEA row.
3. Use a media asset/version model with metadata (asset ID, lesson ID, version, rendition, MIME type, byte length, checksum, processing state, timestamps) and ordered chunk rows (asset ID, chunk index, BYTEA payload, checksum, length).
4. Store HLS playlists/manifests as text metadata and persist each generated media segment as a chunked binary asset in the same PostgreSQL database. Keep segment sequence/order and rendition associations explicit.
5. Deliver playlists and segments through authenticated API endpoints that re-check entitlement. Use short-lived signed playback grants or equivalent server-validated tokens, prevent public database/object URLs, and support HTTP range/streaming where applicable.
6. Process FFmpeg jobs asynchronously. Mark an asset playable only after every required rendition, manifest, segment, checksum, and playback validation succeeds.
7. Use idempotent upload completion and processing jobs so retries cannot duplicate chunks or publish partial media.
8. Add database capacity monitoring, disk-growth alerts, backup/restore tests, and a production load test before accepting large uploads.

**Important limitation:** storing large media in PostgreSQL increases database size, backup/restore time, replication traffic, and operational coupling. This recommendation honors the selected BYTEA requirement but does not imply unlimited capacity or guarantee that PostgreSQL is the most economical media platform. Benchmark with representative video sizes before production.

### OD-02 — Video replacement and rollback

Use immutable media versions. A replacement creates a new version linked to the same lesson; it does not overwrite the currently published version during upload or processing. After the new version passes integrity and playback checks, the doctor can publish it. Keep the previous version available for rollback. Permanent deletion is a separate, explicit doctor action with confirmation and an audit event. Do not automatically purge the previous version on successful replacement.

### OD-03 — Transactional email

Implement an internal email service interface so account verification, password reset, payment notices, and support notifications are not coupled to one vendor. Support provider configuration through deployment secrets and templates with Arabic/English variants. Before selecting a provider, test delivery to Gmail and common regional inboxes, SPF/DKIM/DMARC setup, bounce handling, rate limits, API availability, and service access from the deployment region. Provider, sender domain, and billing account remain owner decisions.

### OD-04 — Google sign-in

Use OpenID Connect with Google's supported authorization-code flow; validate issuer, audience, signature, nonce, state, and redirect URI on the server. Use PKCE where supported by the selected client flow. Never trust a client-supplied email as proof of identity. Link an existing account only through a verified identity/linking flow; do not silently merge accounts solely because text email values match. Store client secrets in deployment secret storage, rotate them when exposed, and configure authorized origins and redirect URIs per environment. The owner must create/approve the Google Cloud project and OAuth consent configuration.

### OD-05 — Hosting and deployment topology

Recommended logical topology:
- Next.js web frontend deployed independently.
- ASP.NET Core API and background worker deployed as separate processes/services from the same codebase where practical.
- Managed PostgreSQL with automated backups, point-in-time recovery if available, TLS, private networking where supported, and tested restore procedures.
- FFmpeg processing on a worker with sufficient CPU, memory, temporary disk, and job isolation.
- SignalR/Web Push services integrated through the API; background jobs use durable storage in PostgreSQL or a separately approved durable backend.
- Separate development/staging/production environments and secrets.

Keep video bytes in PostgreSQL as selected. Vendor, region, pricing tier, and deployment provider are not selected here; they require a cost, availability, data-residency, and FFmpeg-capacity comparison before provisioning.

### OD-06 — PDFs, images, and non-video files

Use private object storage for PDFs, profile images, course covers, and ticket attachments rather than storing all such files in PostgreSQL. Store metadata, ownership, access scope, content type, size, checksum, and storage key in PostgreSQL. Serve private files only after server-side authorization, using short-lived signed URLs or an authenticated streaming proxy. Validate MIME type from file content, normalize image uploads, enforce configurable file-size limits, and scan uploads where practical. Configure backup/retention and deletion behavior. This recommendation applies to non-video files only and does not replace the owner's PostgreSQL BYTEA decision for videos. Select the provider after evaluating cost, availability from the deployment region, private access, lifecycle rules, and exportability.

### OD-07 — Leaderboard formulas

Use server-calculated snapshots with a defined evaluation period, published eligibility rules, and reproducible tie-breakers. Do not rank students using raw scores from assessments with different maximum marks or incomparable difficulty.

Proposed category rules:
- **Per grade / per course:** average percentage across eligible, published, graded assessments in that grade/course, weighted by configured assessment weight; require a minimum number of eligible assessments.
- **Highest quiz results:** best eligible quiz percentage, with ties resolved by number of attempts only if the attempt policy explicitly makes that comparison fair; otherwise share rank.
- **Lesson/homework commitment:** completion ratio for lessons due in the period plus on-time homework submission ratio; publish the exact weighting before launch.
- **Overall platform:** normalized combination of course assessment performance and learning commitment, with minimum activity requirements so one isolated high score cannot dominate.

Exclude practice/unpublished tests, voided attempts, ungraded work, and students without the required consent. Use competition ranking (1, 2, 2, 4) for ties, and expose the ranking period/date. These formulas are a proposed fairness baseline, not an approved academic policy; the doctor must approve weights, minimums, and time windows before public rankings go live.

### OD-08 — Public student identity and consent

Default every student to private on public surfaces. Record consent separately from account terms, including the exact fields allowed (full name, profile image, grade, badges, selected results), consent timestamp, policy version, and who granted it. For minors, obtain guardian consent where required by applicable law and do not infer consent from account creation. Provide a simple withdrawal path; on withdrawal, remove the student from public leaderboard/profile pages promptly while retaining private academic records. Never publish email, phone, date of birth, payment evidence, support content, or private activity. Obtain local legal review of age thresholds, guardian authority, retention, and consent wording before launch.

### OD-09 — Currency, taxes, invoices, refunds, and renewal

Do not infer currency from the payment brands or location. Keep currency as an explicit course/plan configuration and store monetary amounts in integer minor units with an ISO currency code; never use floating-point arithmetic for money. Record the exchange rate and source only if multi-currency conversion is later enabled. Tax and invoice rules must be configurable only after the applicable business jurisdiction is confirmed.

Keep the approved manual transfer workflow. Do not charge or renew automatically. A renewal is a new student-initiated payment request followed by doctor review unless the owner later approves a different model. Refund eligibility, cancellation effects, grace periods, partial refunds, and invoice/legal requirements require explicit owner decisions and jurisdictional review.

### OD-10 — Upload, attachment, and API limits

Use configurable limits per media type and endpoint. For video, retain the requirement of no fixed application-level maximum for the original file, but enforce operational safeguards based on free disk, database capacity, worker capacity, upload duration, and rate limits. Begin load testing with resumable chunks in the 8–16 MiB range and tune from measured mobile-network reliability and database performance; this is a test starting point, not a final user-visible cap. Set separate configurable caps for PDFs, profile images, and ticket attachments after testing. Enforce per-account upload concurrency, resumable session expiry, checksums, request throttling, and cleanup of abandoned chunks. Return clear errors and preserve resumability on transient failures.

### OD-11 — Lesson and course progress

Calculate progress on the server from published lessons included in the student's active entitlement. Recommended default:
- A lesson with no video is complete when the student explicitly marks it complete after required resources/activities are made available.
- A video lesson becomes eligible for completion after the student has watched at least 90% of the duration, measured from server-recorded playback progress rather than client claims alone; the doctor may configure a different threshold per course if needed.
- Seeking directly to the end must not count as watched time. Record progress periodically and deduplicate events.
- Course progress = completed eligible lessons / total published eligible lessons × 100, rounded consistently.
- Hidden, archived, unpublished, or not-yet-available lessons are excluded from the denominator. Recalculate when lesson publication state changes and preserve a dated progress history for reports.

The 90% threshold is a recommended default and should be confirmed during acceptance testing. Playback telemetry is a deterrent to inaccurate completion, not proof that a student paid attention.

### OD-12 — Quiz attempt and grading rules

Use versioned quiz definitions. Once a student starts an attempt, snapshot the quiz version, questions, options, correct-answer configuration, marks, and rules so later edits do not change an in-progress or completed attempt. Store server start/submission times, enforce time limits server-side, and accept one final submission per attempt. Autosave answers and handle network interruptions safely. Randomize from a defined question pool while recording the exact question order shown to each student.

Auto-grade multiple choice and true/false deterministically. For short answers, support exact match and carefully configured normalized matching (case/whitespace normalization); default ambiguous/free-text answers to manual grading rather than unreliable semantic grading. Preserve manual score changes with reason, actor, timestamp, previous value, and new value. Release scores/solutions only according to quiz settings. Define late submission, timeout, retake, and appeal rules in acceptance criteria before implementing the quiz engine.

## 4. Cross-cutting engineering controls

- Use UTC timestamps in storage and convert to the student's locale only for display.
- Use integer minor units plus ISO currency codes for money.
- Use database transactions for entitlement activation and payment approval to prevent duplicate grants.
- Make payment review, video publication/deletion, grading changes, consent changes, and admin announcements auditable.
- Use idempotency keys for upload completion, payment approval, and background job handlers.
- Apply authorization at every API endpoint; hiding a UI control is not access control.
- Separate public DTOs from internal student/account entities to prevent accidental disclosure.
- Add integration tests for entitlement expiry, consent withdrawal, resumable upload, media replacement rollback, quiz versioning, payment approval idempotency, and progress calculations.
- Define and test backup restoration before production launch.

## 5. Owner decisions still required

The following must remain unresolved until the owner supplies or approves the relevant business/provider details:

1. Email provider, sender domain, and billing account.
2. Google Cloud OAuth project and production consent-screen configuration.
3. Hosting vendors, deployment regions, expected traffic, and budget.
4. Private object-storage provider for PDFs/images/attachments.
5. Leaderboard weights, minimum eligible assessment count, and ranking periods.
6. Consent wording, age/guardian process, and local legal review.
7. Primary currency, tax jurisdiction, invoice requirements, refunds, cancellation, grace period, and renewal policy.
8. Final upload/attachment limits after load and mobile-network testing.
9. Approval of the proposed 90% lesson video completion threshold.
10. Quiz policy defaults: attempts, retakes, timeout behavior, late submissions, result release, and manual review/appeal rules.

## 6. Validation required before implementation

This document is a design recommendation, not proof of feasibility or implementation. Before production:
- Prototype PostgreSQL chunk upload, HLS persistence, authorized streaming, and backup/restore using representative media sizes.
- Benchmark concurrent playback and FFmpeg jobs on the selected hosting topology.
- Test resumable uploads over interrupted mobile connections.
- Verify email deliverability and Google OAuth configuration in staging.
- Test private file authorization and consent withdrawal.
- Write acceptance tests for leaderboard, progress, and assessment calculations.

No application build or runtime test is applicable to this documentation-only change.
