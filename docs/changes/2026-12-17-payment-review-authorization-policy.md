# Payment review authorization policy

Date: 2026-12-17
Pull request: #61

## Approved platform decision

The Doctor role is the platform administrator for this deployment. There is no separate PlatformAdmin role in the current authorization model.

All authenticated users in the Doctor role may administer platform-wide commerce settings and review every student's payment submissions, regardless of course ownership.

This scope includes:
- Course purchase pricing.
- Subscription plan creation, pricing, and course membership.
- InstaPay and Vodafone Cash configuration.
- Global pending-payment queue and private payment-evidence access.
- Approving or rejecting payment submissions, with a required reason for rejection.
- Audit records for administrative changes and payment decisions.

Student endpoints remain restricted to the authenticated Student role and each student's own orders, subscriptions, and evidence uploads.

## Authorization boundary

The admin route group is protected by the Doctor role. Payment-review handlers intentionally do not apply the course-owner filter: the Doctor is the platform administrator, not merely a course author.

Do not introduce a separate PlatformAdmin role or scope payment review to OwnerDoctorId unless the product's authorization policy is explicitly changed.

## Security and acceptance requirements

- Every admin commerce endpoint must require Doctor authorization.
- Every student commerce endpoint must require Student authorization and enforce student ownership.
- Payment evidence must remain private and non-cacheable.
- Only successful payment approval may create purchase/subscription entitlements.
- Approval/rejection and entitlement creation must be atomic and concurrency-safe.
- Administrative decisions and settings changes must be audited.
- PostgreSQL integration tests must cover cross-course/global Doctor review access, student isolation, approval/rejection, entitlement creation, and concurrent duplicate submissions/reviews.

## Current validation status

The CI run associated with PR #61 head `b49755350c8e1d1b3471b4b60a7c47137c8c8afe` completed successfully for frontend validation, PostgreSQL integration tests, backend build, and production Docker image build.

That successful CI run does not by itself establish payment-specific integration coverage. The payment-specific concurrency and evidence-validation gaps remain open review items. No production migration, merge, or deployment is authorized by this document.
