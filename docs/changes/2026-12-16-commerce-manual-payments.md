# Course purchases, manual payment review, and subscriptions — 2026-12-16

## Implemented workflows

### Pricing and plans
- Doctor can configure whether a published course is sold individually and set a positive amount plus an explicit three-letter uppercase currency code.
- Doctor can create monthly (1 month) and yearly (12 months) subscription plans, assign published courses, and configure price/currency.
- Prices and currencies are not seeded and no currency is assumed.
- Disabling a course or plan stops new purchases but preserves its saved price configuration.

### Manual payment methods
- Supports the SRS methods `instapay` and `vodafone_cash`.
- Each method is disabled until the doctor enters a real account identifier and display names, then explicitly enables it.
- Account name and transfer instructions are configurable. No account details or credentials are hard-coded.
- The platform does not initiate or automatically verify bank transfers.

### Student purchase flow
1. Student creates a course or plan purchase order. The amount/currency are snapshotted from doctor-configured pricing.
2. Student selects an enabled manual payment method and enters a transfer reference.
3. Student uploads PDF/JPG/PNG evidence (maximum 10 MiB).
4. Server validates content type and file signature, computes SHA-256, and stores private evidence in PostgreSQL BYTEA chunks.
5. Order becomes pending review. No entitlement is created at order creation or evidence upload.

### Doctor review
- Doctor sees pending payment requests, student/course/plan summary, transfer reference, and protected evidence preview.
- Doctor can approve or reject with a note; rejection requires a reason.
- Review action and evidence upload/configuration events are written to the audit log.
- Approval is transactional. For individual course orders it creates an active course entitlement. For plan orders it creates a subscription record and a separate entitlement for each course in the plan, with matching start/end dates.
- Each entitlement stores a source reference to the order or subscription.
- Expired subscription status is reported from the end date; entitlement queries already reject expired end dates.

## API routes
- Student: `GET /api/v1/student/payment-methods`, `GET /api/v1/student/plans`, `GET /api/v1/student/purchasable-courses`
- Student: `POST /api/v1/student/orders/course/{courseId}`, `POST /api/v1/student/orders/plan/{planId}`
- Student: `GET /api/v1/student/orders`, `GET /api/v1/student/subscriptions`
- Student: `POST /api/v1/student/orders/{orderId}/payment-submissions`
- Student: `PUT /api/v1/student/payment-submissions/{submissionId}/evidence`
- Doctor: `PUT /api/v1/admin/courses/{courseId}/pricing`, `GET/POST /api/v1/admin/plans`, `PUT /api/v1/admin/plans/{planId}/pricing`, `PUT /api/v1/admin/plans/{planId}/courses`
- Doctor: `GET/PUT /api/v1/admin/payment-methods`
- Doctor: `GET /api/v1/admin/payments/pending`, `GET /api/v1/admin/payments/submissions/{submissionId}/evidence`
- Doctor: `POST /api/v1/admin/payments/submissions/{submissionId}/approve`, `POST /api/v1/admin/payments/submissions/{submissionId}/reject`

## Database
Migration: `202612160006_CommerceAndManualPayments`.
Creates purchase orders, payment submissions, payment method settings, student subscriptions, private files, and private file chunks; adds course/plan pricing fields and entitlement source references.

## Frontend
- Student subscriptions section provides course/plan checkout, payment instructions, transfer reference and evidence upload, order history, and subscription history.
- Doctor admin has course price settings, subscription plan management, payment method configuration, and payment evidence review.

## Explicitly not implemented
- No payment gateway or automatic bank reconciliation.
- No refunds, order cancellation, grace periods, automatic renewal, proration, overlapping-plan policy, or subscription pause.
- No automatic email/in-app notification for approval/rejection yet.
- No scheduled status mutation for expired subscriptions; expiry is computed from end date and protected access uses entitlement end dates.
- Private evidence is stored in PostgreSQL BYTEA as a first implementation. Provider migration, malware scanning, retention, capacity and backup/restore validation are outstanding.
- No production database migration or deployment has been performed.

## Validation still required
- CI for latest PR head.
- PostgreSQL migration apply/rollback integration test.
- Test duplicate approvals, repeated evidence submission, rejected resubmission, expired entitlements, duplicate active course purchases, plan overlapping course entitlements, and transaction rollback.
- Test 10 MiB evidence limits, PDF/JPEG/PNG signatures, private evidence authorization, and no-store response headers.
- Verify course and plan pricing on responsive devices.
