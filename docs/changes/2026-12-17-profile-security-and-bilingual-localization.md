# Account profile, device sessions, email changes and Arabic/English localization

Issue: #69
Branch: `feat/profile-security-i18n`
Base: `feat/doctor-dashboard-analytics`

## Profile and account settings

- Shared account profile APIs support authenticated Student and Doctor users.
- Full name, phone, birth date and governorate are validated and saved to the Identity user record. Student profile data is synchronized in the same database transaction when the user has a student profile.
- Changing a phone number clears the Identity phone-confirmed flag; no unimplemented phone verification is implied.
- Profile avatar upload accepts decodable JPEG, PNG and WebP images up to 3 MiB. Images are decoded with a one-frame limit, bounded to 16 megapixels, resized to a maximum 512 × 512 and re-encoded as JPEG, stripping source metadata.
- Avatar bytes are stored privately in PostgreSQL and served only to the authenticated owner with `private, no-store` and `nosniff` response headers.
- Shared account settings UI is available at `/student/account` and `/admin/account`.

## Email change

- The authenticated user requests a new address; the current email remains active until verification.
- The system checks uniqueness, generates an ASP.NET Identity change-email token, stores only its SHA-256 hash and sends a verification link to the new address.
- Pending verification expires after one hour and is single-use. A later request invalidates earlier pending requests.
- Verification is token-based and does not require the old browser/device to remain signed in. It rechecks uniqueness and uses Identity's `ChangeEmailAsync` before updating the login name, within a serializable database transaction.
- Delivery uses the existing `IAppEmailSender` abstraction. `Frontend:BaseUrl` and a working configured email provider are required. No SMTP credentials or provider settings are invented.

## Sessions and devices

- Cookie sign-in creates a server-side session record and adds its opaque session ID to the protected authentication cookie.
- Cookie validation checks that the matching session remains active and unexpired. Activity is refreshed at most every five minutes and extends the 30-day server-side expiry.
- Users can list active devices, revoke an individual session, or revoke every other session. Revocation is enforced on the next authenticated request.
- Device labels are best-effort browser/OS hints from the User-Agent. Raw IP addresses are not stored or exposed; session identifiers are used only for the owner's revoke controls.
- Existing cookies issued before this change do not contain the session claim and will require one fresh sign-in after rollout.

## Arabic and English

- Arabic remains the default. A global language switcher controls `ar` and `en`, updates the document language/direction and switches layout direction.
- Anonymous preference is retained locally; authenticated preference is loaded from and saved to `ApplicationUser.LanguageCode`. Student profile language is synchronized in the same transaction.
- Bilingual copy and LTR support are applied across the public landing/catalog/course/authentication pages, student dashboard/sections/support/notifications/achievements/account/security, and doctor management/dashboard/reporting/payment/support/notification pages.
- Notification and course content use the existing English fields when English is selected; Arabic remains the fallback where a source record lacks an English translation.

## Database and deployment

Migration: `202612170014_ProfileSecurityAndLanguage`

Adds account language and shared profile columns, plus `user_sessions`, `pending_email_changes` and `profile_avatars`.

- No production migration was applied.
- No deployment or merge was performed.
- Comprehensive test execution and technical review remain deferred until the feature implementation sequence is complete, as requested.
- CI must be checked after PR creation; this document does not claim build or test success.
