# Student sessions and authenticated experience — 2026-12-16

## Approved session policy
- Authentication cookie lifetime: 30 days.
- Sliding expiration renews the cookie while the authenticated student remains active.
- Persistent sign-in is requested by the existing password-login flow and Google sign-in flow.
- HTTPS-only secure cookies and HttpOnly remain enabled in production.

## Student navigation foundation
- The public header checks the authenticated-user endpoint and replaces the registration CTA with an initials avatar and account menu for authenticated students.
- The student area includes a protected dashboard entry point and route placeholders for courses, assessments, homework, subscriptions/payments, achievements, notifications, support, profile, and security.
- Student pages verify the current session through the API before showing their content.
- No profile-image upload API or session registry/device-revocation API exists in the current backend. The avatar therefore uses initials, and the security page is a documented route placeholder until those backend capabilities are implemented.
- Course entitlements and the remaining student workflows must be enforced by their server APIs when those modules are implemented; client navigation is not an authorization boundary.

## Verification
Record frontend lint/build and backend build results in the pull request before merge. Live session persistence and cross-device behavior require production-like browser testing after deployment.
