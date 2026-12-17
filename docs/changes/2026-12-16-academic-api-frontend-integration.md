# Academic API and frontend integration — 2026-12-16

## Scope
First connected academic slice for PR #55, stacked on student dashboard PR #53.

## Backend changes
- Added `CourseLesson`, `CourseEntitlement`, `StudentLessonProgress`, and `AuditEvent` domain entities.
- Added EF Core mappings and PostgreSQL migration `202612160002_AcademicLearningFoundation`.
- Added public grade/course catalog endpoints.
- Added student dashboard/course endpoints scoped to the authenticated Student identity and currently active, date-valid entitlements.
- Added explicit lesson-completion endpoint for published lessons.
- Added Doctor-role-protected course listing/create/update/publish/archive and lesson create/publish endpoints.
- Recorded course and lesson authoring lifecycle events in `audit_events`.

## Frontend changes
- Added public `/courses` discovery and `/courses/[slug]` details routes.
- Updated homepage grade-card actions to open the public catalog.
- Connected `/student` enrolled-course panel and `/student/courses` to entitlement-scoped API responses.
- Added lesson completion action and visible completion state.
- Added `/admin` course creation, listing and publishing UI.

## Data and security constraints
- No courses, prices, payment approvals, student records or entitlements are seeded.
- Student APIs require the Student role and always derive the student ID from the authenticated server principal.
- Doctor APIs require the Doctor role.
- Public catalog returns only published courses.
- Course access requires an active entitlement with a valid start/end window.
- No API in this change grants a paid entitlement. Payment approval and subscription workflows are separate future work.
- No file provider, currency, price, payment account, email provider or production secret is assumed.

## Migration and rollback
- Migration creates four tables and supporting constraints/indexes.
- It does not alter existing Identity/profile/course rows.
- Rollback drops only the four new tables in dependency-safe order.
- Migration has not been applied to the production database in this PR.
- Before production migration, run against a disposable PostgreSQL database, verify forward migration and rollback, then take and test a database backup.

## Validation
- Automated CI results are recorded on PR #55.
- CI compile/build is not a substitute for PostgreSQL migration integration tests or browser/device smoke testing.
- No production deployment has been performed.

## Remaining work
Payments/entitlements, subscription plans, media and PDF delivery, quizzes, homework, notifications, support, achievements, leaderboard/consent, reports, profile/security management, and full doctor administration remain outside this slice.
