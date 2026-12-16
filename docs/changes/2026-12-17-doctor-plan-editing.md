# Doctor subscription plan editing

## Scope
- Added a Doctor-only `PUT /api/v1/admin/plans/{planId}` endpoint.
- The endpoint validates Arabic/English names, supported monthly/yearly duration, positive price, three-letter uppercase currency, and a non-empty set of published courses.
- Plan metadata and course membership are updated atomically in a serializable PostgreSQL transaction and an audit event is recorded.
- Added an inline edit form to the Doctor subscription plans page. It preloads existing values and supports editing names, duration, price, currency, included courses, and sale availability.
- The plan code remains immutable to avoid breaking references.

## Snapshot guarantee
- Editing the plan does not update any existing purchase order or subscription snapshot.
- Payment approval continues to derive the duration and included course entitlements from the immutable snapshot on the purchase order.
- The student checkout and order history continue to show the originally purchased terms.

## Verification
- Automated API, PostgreSQL concurrency, and snapshot regression tests are deferred to the separately agreed comprehensive test phase.
- No production migration, deployment, or PR merge was performed.
