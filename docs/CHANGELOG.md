# Change Log

## 2026-12-17 — Immutable subscription purchase snapshots
- Freeze plan code, Arabic/English names, duration, amount, currency, and the exact course ID set on each newly created plan purchase order.
- Create the snapshot and order in one serializable PostgreSQL transaction so plan edits cannot produce a mixed-version order.
- Payment approval now grants subscription duration and course entitlements from the immutable order snapshot, even if the doctor later edits or deactivates the current plan.
- Student order and subscription history display the purchased plan names from the snapshot rather than mutable current plan metadata.
- Historical plan orders created before this migration are intentionally not backfilled because their original terms cannot be reliably reconstructed. Such legacy orders fail closed during approval and require a fresh order.
- PostgreSQL integration coverage verifies plan edits after checkout do not change the approved duration, price, name, or course entitlements.
- No production migration, deployment, or merge is performed by this change.

This file records user-visible and operationally significant repository changes. Each entry links to a detailed change record or pull request where available. Commit history and pull request checks remain the source of truth for individual code changes and CI events.

## 2026-12-16

### Student dashboard and course-path carousel
- Rebuilt the authenticated `/student` page to align with the public homepage's branding, header, navigation, and footer.
- Added a responsive 16:9 coverflow-style carousel for the three documented secondary-school grade tracks, with previous/next controls, slide indicators, keyboard navigation, and pointer swipe.
- Added student navigation cards for courses, assessments, homework, subscriptions/payments, achievements, notifications, support, profile, and account security.
- Kept course records and enrollment status truthful: actual course data is not yet connected to a verified API, so the carousel represents grade tracks and the enrolled-course area explains the limitation.
- Tracking: [Issue #52](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/52).
- Detailed record: [Student dashboard redesign](changes/2026-12-16-student-dashboard-redesign.md).
- Validation: pending PR CI and review; no merge or production deployment in this change.


### Student accounts no longer require email confirmation
- Removed email delivery and confirmation-token generation from the standard student registration flow.
- Newly registered student accounts are marked as active immediately; students can sign in after registration.
- Existing pending student accounts can be activated by retrying registration with the same email/password, or are normalized after a successful password login.
- Disabled Identity's mandatory confirmed-email sign-in requirement while retaining password validation, lockout, antiforgery, and rate limiting.
- SMTP is no longer required for registration or sign-in; email-based password reset remains dependent on SMTP configuration.
- Tracking: [Issue #48](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/48).
- Detailed record: [Direct account activation](changes/2026-12-16-direct-account-activation.md).
- Validation: pending PR CI and review; production deployment and live account tests are not yet performed.

### Student registration and login persistence fix
- Traced the production registration failure to PostgreSQL SQLSTATE 42703 while inserting student_profiles: EF Core was targeting BirthDate while the existing schema column is birth_date.
- Explicitly mapped StudentProfile.BirthDate to the existing birth_date column; no production schema migration is required for this naming correction.
- Wrapped new Identity user, Student role, and student-profile persistence in one database transaction.
- Added a safe retry path for unconfirmed Student accounts left pending by interrupted registration; the original password is required and confirmation is re-sent to the account email.
- Kept pending accounts if SMTP delivery fails so the student can retry rather than becoming locked out by a duplicate-email error.
- Improved login validation and the invalid-credentials response while preserving email-confirmation and lockout rules; successful password login now returns the student to the platform home page.
- Tracking: [Issue #46](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/46).
- Detailed record: [Student registration and login persistence](changes/2026-12-16-student-registration-login.md).
- Validation: pending PR CI and live end-to-end verification.


### Meet Your Teacher section redesign
- Replaced the compact doctor introduction strip with a full profile-style section and responsive visual identity panel.
- Added three learning principles tied to the platform's existing secondary-school learning paths and course experience.
- Used the approved AE mark instead of an unverified portrait; no unsupported qualifications, statistics, or biography claims were introduced.
- Added an in-section link to the course catalogue and responsive desktop/tablet/mobile layouts.
- Tracking: [Issue #40](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/40).
- Detailed record: [Meet Your Teacher section redesign](changes/2026-12-16-meet-your-teacher-section.md).
- Validation status: pending automated CI and review.


### Hero signature layout and separator
- Moved the Arabic and English brand signature directly below the hero action buttons.
- Added a separator and spacing, with responsive RTL-aware placement opposite the main copy.
- Preserved the AE brand stamp and all signature text.
- Removed obsolete hero-index CSS styling that had no matching element in the current markup.
- Tracking: [Issue #30](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/30).
- Detailed record: [Hero signature layout update](changes/2026-12-16-hero-signature-layout.md).
- Pull request: [#31](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/pull/31) (merged; CI run #52 passed).
- Validation status: source diff inspected; automated CI and browser/device verification remain pending.


### Site-wide AE mark system and expanded Hero spacing
- Introduced a shared `AeBrandMark` component backed by the four approved public SVG assets.
- Applied the light mark on the dark Hero, dark mark as a low-opacity watermark on the dark CTA, monochrome mark in the light footer, and the default light-surface mark on authentication pages.
- Updated the browser favicon to the approved default AE mark.
- Retained the horizontal wordmark in the site header because that location needs the full brand name, not an isolated symbol.
- Doubled the desktop Hero signature top margin and separator padding; added a proportionate mobile override.
- Tracking: [Issue #34](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/34).
- Detailed record: [Site-wide AE mark system](changes/2026-12-16-site-wide-ae-mark-system.md).
- Pull request: [#35](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/pull/35) (open; validation pending).


### Responsive landing page and unified header navigation
- Reorganized the public landing page around the doctor/platform introduction, grade-based courses, benefits, learning path, honor roll, next-step CTA, and footer.
- Added responsive header navigation with a compact hamburger menu on mobile and tablet.
- A follow-up refinement removes the duplicate standalone section bar and consolidates section links in the header/menu.
- Preserved the approved brand identity and avoided fabricated student rankings or unverified teacher credentials.
- Tracking: [Issue #36](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/36) and [Issue #38](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/38).
- Detailed record: [Responsive landing page redesign](changes/2026-12-16-responsive-landing-page.md) and [Unified header navigation](changes/2026-12-16-unified-header-navigation.md).
- Validation status: follow-up frontend CI and deployed device verification pending.


## 2026-12-16 — Student session and navigation foundation
- Extended the sliding authentication cookie lifetime from 14 to 30 days.
- Added authenticated header state: the public registration CTA is replaced by a student initials avatar and account menu after the current-user endpoint confirms a session.
- Added a student dashboard entry point and route scaffolding for the student-facing areas described in the SRS.
- Added responsive styling and implementation notes.
- Device-session listing/revocation, profile-image upload, and the underlying academic/commerce/support workflows remain unimplemented and are not claimed as complete.

## 2026-12-16 — Academic API foundation and frontend integration
- Added published course/grade discovery endpoints, doctor-only course and lesson authoring endpoints, student entitlement-scoped course listing, dashboard summary, and lesson completion endpoint.
- Added PostgreSQL migration and EF Core mappings for lessons, course entitlements, student lesson progress, and administrative audit events.
- Connected the student course list and dashboard enrolled-course panel to live API data; added a doctor course creation/publication screen.
- No course, price, payment, entitlement, or student data was fabricated. No entitlement is granted by this change.
- Video, PDF/object storage, payment review, quizzes, homework, notifications, support, achievements, leaderboard, and reporting remain outstanding.

## 2026-12-16 — Resumable video and HLS pipeline foundation
- Added resumable video upload sessions with chunk indexing, per-chunk SHA-256 validation, server-side whole-file digest verification, missing-chunk status, and idempotent repeated chunk upload.
- Added PostgreSQL BYTEA chunk storage for original video assets, generated HLS segments, rendition metadata, manifests, and durable processing jobs.
- Added FFmpeg background processing for 360p, 480p, 720p, and 1080p HLS renditions.
- Added doctor-only upload/status/publish/rollback routes and student-only entitlement-checked master playlist, rendition playlist, and segment routes.
- Added doctor course/lesson management UI with resumable upload controls and student HLS.js playback with manual quality selection.
- Added FFmpeg to the runtime Docker image.
- Previous published media versions remain stored when a new version is published.
- Production migration, capacity benchmark, large-file load test, real FFmpeg end-to-end test, and Render deployment remain pending.

- Added server-calculated lesson watch progress using authenticated playback heartbeats, entitlement checks, bounded playback advancement, configurable completion threshold, and a migration for last progress timestamp. Manual completion is rejected for lessons with an active video.

## 2026-12-16 — Private PDF lesson resources
- Added lesson resource metadata and lifecycle (draft, publish, archive).
- Added PDF upload with MIME and PDF signature validation, chunked PostgreSQL BYTEA storage, SHA-256 integrity metadata, and version retention when replacing content.
- Added doctor resource management UI and student in-page PDF viewer.
- Student resource listing and file delivery require an active entitlement to the parent course; no public file URL is exposed.
- Current implementation uses PostgreSQL as an interim private storage adapter with a configurable 50 MiB per-file default. The production object-storage provider, malware scanning, capacity, backup/restore and streaming behavior still require validation/selection.

## 2026-12-16 — Course purchases, manual payment review, and subscriptions
- Added doctor-configured course pricing and monthly/yearly subscription plans with explicit currency codes; no prices or currency defaults are seeded.
- Added configurable InstaPay and Vodafone Cash account instructions, disabled until the doctor enters real account details and enables them.
- Added student purchase orders, payment references, private PDF/JPG/PNG evidence upload, order history, and subscription history.
- Added doctor pending-payment queue, private evidence viewer, approval/rejection notes, and audit events.
- Only doctor approval grants course entitlements or creates subscription entitlements; purchase creation and proof upload do not grant access.
- Added 1-month/12-month plan lifecycle and entitlement end dates.
- Added private file BYTEA storage for payment evidence, reusable for future homework/support/avatar attachments.
- Refunds, cancellations, auto-renewal, grace periods, payment notifications, and object-storage migration remain outstanding.

## 2026-12-16 — Manual course payments and subscription entitlements
- Added configurable course and plan prices with explicit ISO-style three-letter currency codes; no prices/currency are seeded.
- Added doctor-configured InstaPay and Vodafone Cash methods, student purchase orders, transfer references and private payment proof uploads.
- Added doctor payment review queue with evidence viewer, approve/reject notes and audit events.
- Approval atomically creates course entitlements or a subscription and per-course entitlements; no access is granted before approval.
- Added 1-month and 12-month plan authoring and student order/subscription history.
- Private payment evidence uses chunked PostgreSQL BYTEA storage; object storage, malware scanning, retention and restore validation remain open.
