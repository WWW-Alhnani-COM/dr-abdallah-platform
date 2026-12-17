# Doctor dashboard, student management and analytics

Issue: #68
Branch: `feat/doctor-dashboard-analytics`
Base: `feat/achievements-leaderboard`

## Delivered

- Doctor-only management API group at `/api/v1/admin/management`; authorization is enforced server-side with the existing `Doctor` role. It deliberately does not reuse the course-owner filter: Doctor is the platform administrator role.
- Overview aggregates for student totals and recent registrations/activity, active course entitlements, published courses/lessons, lesson completions, quiz attempts and average graded score, pending grading, pending payments, active subscriptions, open support tickets and awarded badges.
- Paginated student directory with name/email search, grade filter and active/inactive activity filter.
- Student detail with active course progress, recent lesson activity, quiz/homework summaries and badge count. Private profile fields not needed for academic administration (phone, birth date, avatar storage key) are not returned.
- Date-bounded learning report with optional grade/course filters and a one-year maximum window.
- Paginated audit search by action, entity type, actor and timestamp.
- Doctor dashboard, student directory/detail, learning reports and audit pages; navigation integrated into the existing doctor console.

## Data and security notes

- All aggregates are calculated from persisted platform records; no sample students or synthetic metrics are seeded.
- Every endpoint requires the `Doctor` role. Student detail is only reachable through the Doctor-only route group.
- Directory and audit responses are paginated with bounded page sizes.
- Learning report rejects reversed date ranges and windows longer than 366 days.
- Student details intentionally omit phone, date of birth and avatar keys. The directory exposes name/email and academic activity only.
- Existing dedicated operational screens remain the source of action workflows for payments, support, grading, course and subscription administration. This work adds overview counts and navigation rather than duplicating mutation workflows.
- No account suspension/deletion or entitlement mutation is exposed by this reporting feature.

## Validation and deployment boundary

- Comprehensive test execution and technical review remain deferred until the feature set is complete, as requested.
- CI will be triggered by the PR and its outcome must be checked later; no build/test success is claimed here.
- Migration is not required for this feature.
- No production database changes, merge or deployment are included.
