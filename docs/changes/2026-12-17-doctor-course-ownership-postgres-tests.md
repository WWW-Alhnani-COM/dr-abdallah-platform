# Doctor course ownership and PostgreSQL integration tests

Date: 2026-12-17

## Ownership model

- Added nullable `courses.owner_doctor_id` with a foreign key to `AspNetUsers`; deleting a doctor leaves the course unassigned rather than transferring it implicitly.
- Course creation assigns the authenticated Doctor as owner.
- Doctor course listings are scoped to the current owner.
- Course administration, quiz authoring/grading, and homework authoring/review/file-download routes use a fail-closed endpoint filter that resolves the target course from the route resource and verifies ownership.
- An unassigned course is inaccessible to Doctor endpoints until an explicit ownership decision is made.

## Existing data migration behavior

Migration `202612170008_CourseDoctorOwnership` backfills existing courses only when exactly one account has the `Doctor` role at migration time. If there are zero or multiple Doctor accounts, existing courses remain unassigned. This is intentional: assigning legacy courses arbitrarily among multiple doctors would grant unverified access. Those records require an explicit operational ownership assignment before doctors can manage them.

## PostgreSQL integration tests

The new `DrAbdallah.IntegrationTests` project runs against a real PostgreSQL 17 service in GitHub Actions, with a dedicated temporary schema per test fixture. It exercises:

- Owner can list and publish homework for an owned course.
- A different Doctor cannot access another Doctor's course, assignments, or student submissions.
- Unassigned courses fail closed.
- Migration 008 is applied by the API startup against PostgreSQL; the test verifies the applied migration and persisted owner IDs for owned, foreign-owned, and unassigned courses.

CI now includes a separate `PostgreSQL integration tests` job in addition to frontend lint/build and backend build/container validation.

## Validation and release boundary

- The integration test run must pass on the latest PR head before approval.
- Migration rollback testing and an end-to-end fixture for the single-Doctor legacy backfill remain additional coverage; the current PostgreSQL test validates migration application and the resulting schema/data.
- No production migration, merge, or deployment is performed by this change.
