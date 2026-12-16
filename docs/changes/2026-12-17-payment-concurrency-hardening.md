# Payment submission concurrency hardening

Date: 2026-12-17
Pull request: #61

## Changes

- Payment-submission creation now runs in a PostgreSQL SERIALIZABLE transaction.
- Serialization failures, deadlocks, and unique-constraint conflicts are returned as HTTP 409 instead of surfacing as unhandled server errors.
- A partial unique index enforces at most one active payment submission per order across `awaiting_evidence` and `pending_review`.
- EF Core model configuration matches migration `202612170009_ActivePaymentSubmissionPerOrder`.
- The migration performs a preflight duplicate check and aborts with an explicit error rather than silently deleting or rewriting existing payment records.
- Course-plan course membership replacement is now wrapped in a database transaction.

## Important behavior

A concurrent request that loses the serialization race receives HTTP 409 and should refresh the order state before retrying. The database index is the final invariant even if future code paths do not use the current endpoint transaction.

## Validation still required

- Run the full CI workflow against the updated PR head.
- Add payment-specific PostgreSQL integration tests for simultaneous submission creation, evidence upload, approval/rejection, and entitlement creation.
- Verify migration upgrade and rollback against a disposable PostgreSQL database, including the duplicate-active-submission preflight.
- Review evidence quarantine/content validation and transaction conflict handling in upload and review endpoints.

No production migration, merge, or deployment has been performed.
