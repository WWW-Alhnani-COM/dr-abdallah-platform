# Payment concurrency review fixes

Date: 2026-12-16

## Changes
- Payment evidence uploads now re-read the submission state inside a serializable transaction and reject submissions that already have an evidence file.
- Approval and rejection now perform their state reads and writes inside serializable transactions, with the order and payment submission state checked together.
- Course entitlements now have a partial unique index on student, course, source type, and non-null source reference, preventing duplicate grants from the same purchase/subscription source.

## Remaining validation
- PostgreSQL concurrency tests are still required for simultaneous evidence uploads and approve/reject requests.
- The serializable transaction may abort under contention; the API should eventually translate serialization conflicts into a deterministic conflict response/retry policy.
- Doctor reviewer scope, evidence file cleanup, and private binary storage remain separate review items.
- No production migration, merge, or deployment has been performed.
