# Assessment pagination and attachment cap — 2026-12-17

## Concurrent homework attachments

- Added a PostgreSQL-backed integration scenario that sends parallel valid PNG-signature uploads to one homework submission.
- The test retries bounded batches when serializable transactions return HTTP 409, then verifies that exactly five attachment links are persisted.
- A subsequent upload must return HTTP 400, proving that the configured five-file maximum is enforced at the boundary.
- The test accepts HTTP 409 for serializable conflicts and HTTP 400 after the cap is reached; it does not treat transient conflicts as successful uploads.

## Pagination

The following list endpoints now accept optional `page` and `pageSize` query parameters:

- Doctor course homework assignments.
- Student course homework assignments.
- Doctor homework submissions.
- Doctor course quizzes.
- Student course quizzes.
- Doctor quiz attempts.

Contract:
- Defaults: `page=1`, `pageSize=20`.
- Page is clamped to 1–100,000 to avoid invalid/overflowing offsets.
- Page size is clamped to 1–100.
- Lists use deterministic secondary ordering by primary key when timestamps can tie.
- Responses use an envelope: `items`, `totalCount`, `page`, `pageSize`, `totalPages`.

## Compatibility note

These list endpoints previously returned bare arrays. The response is now a paged envelope; frontend consumers must read `response.items` and use the paging metadata. The PR's student and doctor assessment interfaces are not yet fully integrated, so their API clients must adopt this contract when those screens are completed.

## Validation

The PostgreSQL integration suite now checks the concurrent five-attachment boundary and the pagination metadata/counts for all six endpoints. The exact-head CI run must pass before these changes are considered validated.

No production migration, merge, or deployment is performed by this change.
