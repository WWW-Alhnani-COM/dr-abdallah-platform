# Assessment build repair

Date: 2026-12-16

## Changes
- Added the EF Core navigation from `QuizAttempt` to `Quiz` and mapped that relationship explicitly, resolving invalid `Include(x => x.Quiz)` usage in quiz grading and student attempt handlers.
- Renamed duplicate anonymous response members to `AttemptId` and `AnswerId`.
- Preserved each question's `IsRequired` value in the attempt snapshot, exposed it to the student attempt response, and rejected submission while required answers are missing.
- Added the matching `is_required` column to `quiz_attempt_questions` in the assessment migration.

## Validation
- GitHub Actions CI is expected to validate frontend lint/build, backend restore/build, and the production Docker image.
- PostgreSQL integration tests, concurrency guarantees for attempt limits, endpoint ownership authorization, and complete student/doctor UI flows remain separate review items.
- No production migration, merge, or deployment is performed by this change.
