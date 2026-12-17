# Homework concurrency review fixes — 2026-12-17

## Scope

This change closes two concurrency gaps identified during the review of PR #70:

1. Concurrent homework submissions could both read the same attempt count and exceed the configured attempt limit or collide on the next attempt number.
2. Concurrent attachment uploads could both read a file count below the five-file cap and insert beyond the limit.

## Implementation

- Homework submission attempt allocation now reads the current count and inserts the submission in one PostgreSQL `SERIALIZABLE` transaction.
- The existing unique index on `(assignment_id, student_id, attempt_number)` remains the final database invariant.
- PostgreSQL serialization failures and unique-key conflicts are translated into a deterministic HTTP 409 response so a student can retry rather than receiving an unhandled server error.
- Attachment uploads still read the bounded request body before opening the database transaction. The handler then reloads the submission, rechecks that it is not graded, counts existing attachments, and inserts the private file metadata, chunks, link, and audit event in one `SERIALIZABLE` transaction.
- Concurrent attachment conflicts are also returned as HTTP 409. The five-file cap is checked inside the transaction, not before the upload body is read.

## PostgreSQL integration coverage

The PostgreSQL-backed integration test now seeds a published quiz, an active course entitlement, and a published homework assignment. It sends parallel student requests and asserts:

- Concurrent quiz-start requests create exactly one attempt for a quiz with an attempt limit of one.
- Concurrent homework submission requests cannot exceed the assignment's configured attempt limit.
- Responses are limited to the documented success/resume/conflict outcomes for these races.

## Validation status

The new commits trigger the existing CI workflow, including the PostgreSQL 17 integration-test job, frontend validation, backend build, and Docker image build. Results must be checked against the exact latest PR head before this work is treated as verified.

## Not addressed by this change

- Attachment upload concurrency tests at the five-file boundary.
- Pagination and bounded page sizes for doctor assessment/homework lists.
- Full student and doctor frontend workflows.
- Private file streaming/object-storage migration and malware scanning.
- Production migration, merge, or deployment.

No production migration, merge, or deployment is performed by this change.
