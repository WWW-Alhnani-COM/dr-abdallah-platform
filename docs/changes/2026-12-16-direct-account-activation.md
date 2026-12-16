# Direct student account activation

## Decision
Student accounts are activated immediately at registration. Email ownership confirmation is not part of the standard signup or password-login flow.

## Implementation
- Set `EmailConfirmed = true` when creating a password-based student account.
- Remove confirmation-token generation and SMTP delivery from `POST /api/v1/auth/register`.
- Return a successful response that tells the student the account is active and can be used to sign in.
- Disable Identity's `RequireConfirmedEmail` sign-in gate.
- When a legacy pending student successfully signs in, normalize its `EmailConfirmed` flag.
- When a legacy pending student retries registration with the same email and password, activate the existing account and preserve its existing profile.
- Keep password policy, lockout, rate limiting, antiforgery validation, and Google OAuth behavior unchanged.
- Retain the old confirmation endpoint/page for compatibility with previously issued links; it is no longer required for new registrations.

## Email service impact
SMTP is no longer required to register or sign in. Email-based password reset remains dependent on SMTP configuration.

## Security trade-off
Without email verification, the platform does not prove that a registrant controls the supplied email address. A mistyped or someone else's address can be used at signup, subject to the platform's other account protections. Password reset continues to depend on email delivery.

## Verification
- [ ] Backend build
- [ ] Frontend lint/build
- [ ] Registration succeeds without SMTP configuration
- [ ] New account is stored with `EmailConfirmed = true`
- [ ] Existing pending account can sign in with the correct password
- [ ] Wrong password and lockout behavior remain enforced
- [ ] Google sign-in regression check
- [ ] Production deployment and live verification (only after approval)

Tracking: [Issue #48](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/48).
