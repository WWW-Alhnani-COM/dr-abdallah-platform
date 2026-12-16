# Manual purchases, payment evidence review, and subscriptions — 2026-12-16

## Implemented
- Doctor-configurable individual course pricing and monthly/yearly plans. Amount and currency are explicit; the platform does not seed prices or assume a currency.
- InstaPay and Vodafone Cash settings are created/configured by the doctor and disabled until real account details are supplied and the method is enabled.
- Student can create an order for an individually priced course or an active subscription plan.
- Student enters the transfer reference and uploads PDF/JPEG/PNG evidence. Evidence is capped at 10 MiB, signature-validated, SHA-256 hashed, and stored in private PostgreSQL BYTEA chunks.
- Student sees order history, review status, doctor note, and subscription periods.
- Doctor sees the pending queue and protected evidence preview, then approves or rejects with a note.
- Approval is transactional. Individual course approval creates a course entitlement. Plan approval creates a subscription and per-course entitlements with the subscription period.
- The API does not create any entitlement on order creation or evidence upload.
- Audit events record pricing, plan setup, payment method configuration, order/submission/evidence, and review decisions.

## API
- Student: `GET /api/v1/student/payment-methods`, `GET /api/v1/student/plans`, `GET /api/v1/student/purchasable-courses`
- Student: `POST /api/v1/student/orders/course/{courseId}`, `POST /api/v1/student/orders/plan/{planId}`
- Student: `GET /api/v1/student/orders`, `GET /api/v1/student/subscriptions`
- Student: `POST /api/v1/student/orders/{orderId}/payment-submissions`
- Student: `PUT /api/v1/student/payment-submissions/{submissionId}/evidence`
- Doctor: `PUT /api/v1/admin/courses/{courseId}/pricing`
- Doctor: `GET/POST /api/v1/admin/plans`, `PUT /api/v1/admin/plans/{planId}/pricing`, `PUT /api/v1/admin/plans/{planId}/courses`
- Doctor: `GET/PUT /api/v1/admin/payment-methods`
- Doctor: `GET /api/v1/admin/payments/pending`, `GET /api/v1/admin/payments/submissions/{submissionId}/evidence`
- Doctor: `POST /api/v1/admin/payments/submissions/{submissionId}/approve`, `POST /api/v1/admin/payments/submissions/{submissionId}/reject`

## Database
Migration: `202612160006_CommerceAndManualPayments`.
Creates purchase orders, payment submissions, payment method settings, subscriptions, private file metadata/chunks; adds course/plan price fields and entitlement source references.

## Explicit boundaries
- No gateway integration or automatic transfer verification.
- No refunds, order cancellation, grace periods, automatic renewals, proration, plan pause, or subscription overlap policy.
- No email/in-app notification delivery yet.
- Expiry is enforced using entitlement end dates and reported from subscription end date; no scheduled expiry worker mutates rows.
- Private evidence uses PostgreSQL BYTEA for this first version. Malware scanning, object-storage provider migration, retention policy, capacity and backup/restore tests remain.
- The admin UI supports plan creation and activation/deactivation; editing an existing plan's name/period and editing its included courses needs a follow-up UI.
- No production migration or deployment.

## Validation
- CI on the latest PR head is pending.
- Apply/rollback the migration against PostgreSQL and test transaction rollback, duplicate approvals, rejected resubmission, interrupted evidence upload, expired entitlements, plan overlaps, and private evidence access.
