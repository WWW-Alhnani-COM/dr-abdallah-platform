# Immutable subscription purchase snapshots

## Policy
A plan order records the exact commercial and access terms presented at checkout. Later edits or deactivation of the current plan do not rewrite an existing order.

## Snapshot contents
- Plan code and Arabic/English display names.
- Duration in months.
- Amount and currency (also retained in the purchase-order amount/currency columns and cross-checked during approval).
- A sorted, unique list of course IDs included at checkout.

## Transaction and approval behavior
- Plan details and course membership are read and persisted in a serializable PostgreSQL transaction.
- Payment approval validates the stored snapshot and creates the subscription and course entitlements from that snapshot.
- The current plan's active flag, duration, price, names, and course membership are not consulted when approving a newly snapshotted order.
- If a course referenced by the snapshot no longer exists, approval fails closed rather than silently substituting another course.
- Order and subscription history use the snapshot names.

## Legacy orders
The migration deliberately leaves `plan_snapshot_json` NULL for pre-existing plan orders. Their original duration and course membership cannot be proven from the current mutable plan record. Approval therefore rejects those orders with an actionable conflict response; a fresh checkout is required. No historical terms are fabricated or backfilled.

## Validation
A PostgreSQL integration test creates a plan order, changes its names, duration, price, currency, active state, and course membership, then approves the original order. It asserts that the original amount/currency, one-month duration, original course entitlement, and original display name are retained.

## Operational boundary
This change adds a database migration but does not apply it to production, deploy the application, or merge the pull request.
