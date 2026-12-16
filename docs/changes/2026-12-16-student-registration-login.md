# Student registration and login persistence

## Production diagnosis

The Render API log for POST /api/v1/auth/register showed:

- PostgreSQL SQLSTATE 42703.
- column "BirthDate" of relation "student_profiles" does not exist.
- The failure originated in AuthEndpoints.RegisterAsync while saving StudentProfile.

The initial migration creates the database column as birth_date. The EF Core model explicitly maps the other profile properties to snake_case names but omitted BirthDate, so EF used its default BirthDate column name.

## Changes

- Map StudentProfile.BirthDate to birth_date in AppDbContext.
- Persist the Identity user, Student role, and student profile inside one EF Core database transaction. A profile persistence failure now rolls back the new user and role rather than leaving a partial account.
- Recover an existing unconfirmed Student account only when the submitted password matches. If the earlier request created the Identity user but failed before creating the profile, the retry creates the missing profile and sends a fresh email confirmation.
- Keep an account pending if SMTP delivery fails, and explain how to retry. This avoids deleting a valid account after a temporary email-provider failure.
- Return a clear validation response for missing login fields and a clear 401 response for invalid credentials. Email confirmation and account lockout remain enforced.
- Redirect the browser to the platform home page after a successful password login; no student dashboard route exists yet.

## Database impact

No new migration is needed for the BirthDate mapping correction because the existing production schema already contains birth_date. No production database command or direct data mutation is part of this change.

## Verification

- GitHub Actions frontend lint and production build: pending.
- GitHub Actions backend Release build and Docker image validation: pending.
- Production registration, email confirmation, login, and Google OAuth regression checks: pending deployment and browser verification.

## Recovery for the affected signup

After this fix is deployed, retry registration using the same email address and password used in the failed attempt. The API will detect the unconfirmed Student account, repair a missing student profile if needed, and send a new confirmation email. After confirming the email, sign in normally.

If the original password is not available, use the password recovery flow only after the email address has been confirmed; do not create a second account with another address just to bypass the pending account.
