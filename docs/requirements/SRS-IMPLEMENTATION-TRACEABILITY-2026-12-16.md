# SRS v0.1 implementation traceability — 2026-12-16

**Baseline:** `docs/requirements/SRS-v0.1.md` (Draft for review — not approved for implementation).  
**Implementation inspected:** `main` at `25083f40b3d3af6985f17fc6ca91926714fb37ac`, PR #53 branch `2eeb74c1d12e57f83609775861515c1191d676b8`, and this implementation branch.  
**Important:** status describes code present in reviewed branches, not production deployment. PR #53 and this implementation are not merged.

## Status definitions
- **Implemented:** complete, connected, authorized, and validated against acceptance criteria.
- **Partial:** some code exists, but one or more required flows, security controls, tests, or UI paths are missing.
- **Blocked:** requires an owner/provider/legal decision or credentials before safe implementation.
- **Not started:** no meaningful implementation found.

## Requirement-by-requirement comparison

| SRS section | Status | Evidence in repository / gap |
|---|---|---|
| 1. Purpose and scope | Partial | Next.js public site and ASP.NET Core API foundation exist. The platform is not yet an end-to-end learning product. |
| 2. Roles | Partial | Student and Doctor roles are seeded; student registration/login exists. No secure initial Doctor account provisioning workflow is present. |
| 3. Public website | Partial | Homepage, live public course discovery and public course detail pages exist. Grade-specific landing pages, pricing, FAQ/contact, public leaderboard and achiever pages are not complete. |
| 4. Identity and security | Partial | Identity cookies, registration, login, password reset, Google OAuth conditional configuration, CSRF, rate limiting and 30-day persistent sessions exist. Email-change verification and per-device session listing/revocation are missing. **Owner-directed deviation:** registration activates accounts immediately without email verification; this supersedes SRS §4.2's draft verification flow. |
| 5. Student profile | Partial | Full name and grade are persisted. Phone/date of birth/governorate/avatar upload, editing UI, image validation and safe processing are incomplete. |
| 6. Academic structure | Partial | Three grades, course entities, doctor course create/edit/publish/archive APIs, lesson creation/publication, public catalog/detail UI and APIs, and entitlement-scoped student course listing exist on the implementation branch. Course pricing/promotions/cover uploads, lesson editing/reordering/archive and complete authoring UI remain incomplete. |
| 7. Video | Partial | Added chunked/resumable uploads, chunk and whole-file SHA-256 checks, PostgreSQL BYTEA chunk storage for source and HLS segments, durable processing jobs, FFmpeg 360p/480p/720p/1080p HLS renditions, doctor publishing/version retention, student entitlement checks for manifests/segments, Hls.js player with manual quality selection, and server-calculated playback progress with configurable 80% default completion threshold. Still needs PostgreSQL migration integration/rollback tests, worker concurrency/lease hardening, real media end-to-end tests, range/streaming optimization, capacity/backup/restore benchmarks, upload expiry/cleanup and production deployment. |
| 8. PDF/resources | Partial | Added doctor lesson-resource metadata, PDF upload with MIME/signature validation, SHA-256 and chunked PostgreSQL BYTEA storage, publish/archive lifecycle, version retention, doctor UI, and student inline viewer protected by course entitlement. Production object-storage provider remains unselected; malware scanning, streaming optimization, retention/backup tests and capacity validation remain outstanding. |
| 9. Quizzes | Not started | No quiz authoring, question bank, version snapshots, attempts, grading or result UI/API. |
| 10. Homework | Not started | No assignment, submission, attachment, grading or feedback workflow. |
| 11. Purchases/payments/subscriptions | Partial | Added configurable course pricing and 1/12-month plans, doctor-configured InstaPay/Vodafone Cash, student orders and transfer references, private proof upload, doctor review/approve/reject, audit events, and automatic course/subscription entitlement creation only after approval. No defaults are seeded for price/currency/account details. Refunds, cancellations, grace periods, automatic renewal, notification delivery, reconciliation and full integration tests remain outstanding. |
| 12. Student dashboard/progress | Partial | PR #53 redesigns the dashboard. Implementation branch adds entitlement-backed course summaries, server-side video watch heartbeats and a configurable completion threshold. Quiz/homework/payment/notification/achievement panels and progress analytics are still missing. |
| 13. Notifications | Not started | No notification inbox, read state, announcements, push subscription or event delivery. |
| 14. Support tickets | Not started | No ticket/thread/attachment/status workflow. |
| 15. Achievements | Not started | No measurable badge rules, awards or student display. |
| 16. Public leaderboard | Blocked | No ranking engine or public profiles. Consent, guardian process, formulas, periods and tie handling require approval. |
| 17. Doctor dashboard | Partial | Connected course/lesson/video/PDF management, course pricing, subscription plan setup, payment method configuration, and pending payment evidence review exist. Student management, assessments, homework, support, notifications, reporting and complete audit browser remain incomplete. |
| 18. Reports | Not started | No academic or operational reporting endpoints/UI. |
| 19. Localization/visual identity | Partial | Arabic RTL branding and responsive layouts exist. English LTR localization and persisted language preference are missing. |
| 20. Technical architecture | Partial | Next.js/React/TypeScript, .NET 10, PostgreSQL, EF Core and Identity exist. Hangfire, SignalR, Web Push, FFmpeg and HLS are not integrated. |
| 21. Non-functional requirements | Partial | HTTPS deployment baseline, cookie auth, CSRF, rate limiting, role checks and some audit events exist. Automated integration/security tests, backup/restore verification, monitoring, malware scanning and performance targets are missing. |
| 22. Delivery phases | Partial | SRS, architecture docs, CI and staged PR workflow exist; most product phases remain outstanding. |
| 23. Acceptance/change control | Partial | Issues, branches, PRs, changelog and CI are used. No complete module acceptance suite or manual device/browser test evidence exists yet. |

## Open decisions register

| ID | Status | Current handling |
|---|---|---|
| OD-01 Video persistence | Blocked | PostgreSQL BYTEA chunking/HLS storage is a recommendation, not owner-approved implementation design; benchmark and backup proof are absent. |
| OD-02 Video replacement | Blocked | Version-retention/rollback recommendation needs owner approval and media workflow implementation. |
| OD-03 Email provider | Blocked | SMTP adapter exists for password reset, but transactional provider/sender deliverability is not confirmed. |
| OD-04 Google OAuth | Partial / owner setup | Conditional Google handler exists; production OAuth project, redirect configuration and secret provisioning must be verified. |
| OD-05 Hosting topology | Partial | Render frontend/API endpoints are documented in project context; managed DB, worker topology, region, capacity and recovery configuration need verification. |
| OD-06 Non-video file storage | Blocked | No selected/connected private object-storage provider. |
| OD-07 Leaderboard formula | Blocked | Formula, period, eligibility and tie rules require doctor approval. |
| OD-08 Student privacy/consent | Blocked | No consent capture/withdrawal flow; public student identities must remain unpublished until approved. |
| OD-09 Commerce | Blocked | Currency, tax, invoice, refund, cancellation, grace period and plan policy are unspecified. |
| OD-10 Limits | Partial | Authentication rate limiting exists; upload and attachment limits require capacity testing. |
| OD-11 Progress | Partial | Lesson completion is recorded server-side, but video watch telemetry and approved completion threshold are not implemented. |
| OD-12 Assessment | Not started | Quiz policy and detailed grading rules remain unresolved. |

## Security and data-integrity findings

1. The new student course endpoints derive the student identity from the authenticated server cookie and filter by that user's active, date-valid course entitlements.
2. Doctor course-management endpoints require the `Doctor` role; the UI does not grant this role.
3. No entitlement is created by course publication or by the lesson-completion endpoint. A separate verified payment/doctor approval flow is still required.
4. Public catalog endpoints return published course metadata only; private student profile/payment data is not included.
5. The new migration has been added but has not yet been applied to a live PostgreSQL database or tested with a migration/rollback integration test.
6. Lesson completion currently supports explicit completion for published lessons. Once video lessons exist, the API must enforce the approved video-progress policy rather than treating a client click as proof of watch completion.

## Current validation boundary

- PR #53 CI run `49893812588`: frontend lint/build succeeded; backend restore/build and Docker image build succeeded.
- Implementation code head `8827b20d905e0ed4af7ca643db4971f476dff46e` passed CI run `49895897681`: frontend install/lint/build succeeded; backend restore/build and production Docker image build succeeded. The later `c0beb69` commit changed documentation only.
- New video pipeline CI and PostgreSQL migration tests are pending. No browser/device smoke test, production database migration, real FFmpeg media processing, capacity benchmark, or production deployment is claimed.

## Conclusion

**The platform does not yet satisfy the complete SRS.** Current implementation is a foundation: authentication, public homepage, student dashboard design, grade/course/lesson catalog primitives, entitlement-scoped student course reads, lesson completion, and initial doctor course authoring. The remaining major systems—payments, subscriptions, video, resources, assessments, homework, notifications, support, achievements, leaderboard, reports, full admin, English localization, and operational readiness—must still be implemented and tested.

The SRS itself remains a draft. Production implementation of blocked items must wait for the listed owner decisions and provider configuration.
