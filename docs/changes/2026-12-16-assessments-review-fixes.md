# Assessment and homework review fixes

Date: 2026-12-16

## Changes
- Manual grading now persists the answer grade before counting completed manual questions. The operation runs in a serializable database transaction so the final manual grade can transition the attempt to `graded` using persisted state.
- Added a student resubmission endpoint for submissions in `revision_requested` state. It requires an existing text response or at least one attached file, clears the previous score/review metadata, preserves the original late flag, and returns the submission to the grading queue.
- The existing attachment upload endpoint remains available for the revision workflow.

## Validation scope and remaining blockers
- GitHub Actions validates compilation, linting, frontend production build, and Docker image construction.
- No PostgreSQL integration-test project currently exists. Tests are still required for serializable manual grading, attempt-limit races, submission resubmission, attachment limits/isolation, and deadline boundaries.
- Course ownership/doctor assignment authorization, pagination, and concurrency-safe upload limits remain review items.
- Student/doctor frontend workflows remain incomplete.
- No production migration, merge, or deployment is performed by these changes.
