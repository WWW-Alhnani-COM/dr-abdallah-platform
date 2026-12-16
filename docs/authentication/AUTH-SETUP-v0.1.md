# Authentication setup (v0.1)

## Implemented API routes

All routes are under `/api/v1/auth`.

| Method | Route | Purpose |
|---|---|---|
| GET | `/csrf` | Issue an antiforgery request token and cookie |
| POST | `/register` | Create and activate a student account immediately; no email confirmation is sent |
| POST | `/confirm-email` | Legacy confirmation endpoint retained for previously issued confirmation links |
| POST | `/login` | Sign in using the application cookie |
| POST | `/logout` | End the application session |
| GET | `/me` | Return the authenticated student's safe profile |
| POST | `/forgot-password` | Send a password-reset email without disclosing account existence |
| POST | `/reset-password` | Reset the password using the emailed token |
| GET | `/google` | Start Google OAuth when credentials are configured |
| GET | `/google/callback` | Complete the external provider handshake |
| POST | `/google/complete` | Select a grade and create a new Google student account |

POST requests require the antiforgery token returned by `GET /csrf` in the `X-CSRF-TOKEN` header. The frontend API client obtains it automatically.

## Required server configuration

Use environment variables or the deployment platform's secret store. Do not commit credentials.

- `ConnectionStrings__DefaultConnection`: PostgreSQL connection string.
- `Frontend__BaseUrl`: public frontend origin, for example `https://your-frontend.example`; used by Google OAuth redirects and password-reset links, not by registration.
- `Cors__AllowedOrigins__0`: exact frontend origin, with scheme and no trailing slash.
- SMTP settings (`Email__Smtp__Host`, `Port`, `UserName`, `Password`, `FromAddress`, `FromName`, `EnableSsl`) are optional for registration/login and are used by email-based password reset.
- `Authentication__Google__ClientId` and `Authentication__Google__ClientSecret`: required only to enable Google sign-in.
- Frontend: `NEXT_PUBLIC_API_BASE_URL`: public API origin.

For Google OAuth, add the API callback URL `https://your-api.example/signin-google` to the authorized redirect URIs in Google Cloud Console. The API then redirects the browser to the frontend's Google-registration completion page when a new student needs to select a grade.

Production cookie settings require HTTPS. The API enables cross-origin credential cookies in production; configure the exact frontend origin in CORS.

## Database migration

The initial PostgreSQL migration creates the ASP.NET Core Identity tables, academic tables, student profiles, three seeded grades, and the Student/Doctor roles.

After configuring the API connection string, apply it from the repository root:

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update --project backend/DrAbdallah.Infrastructure/DrAbdallah.Infrastructure.csproj --startup-project backend/DrAbdallah.Api/DrAbdallah.Api.csproj
```

The migration has not been applied to a live database as part of this PR. Verify it against a disposable PostgreSQL database before production deployment.

## Security and deployment notes

- Passwords are managed by ASP.NET Core Identity; email confirmation is not required for student registration or password sign-in. New accounts are activated immediately.
- Failed password attempts are locked after five failures for fifteen minutes.
- Authentication endpoints are rate-limited by client IP.
- State-changing authentication requests validate antiforgery tokens.
- Session cookies are HttpOnly; production cookies are Secure and SameSite=None for cross-origin frontend/API deployments.
- Google accounts are not automatically linked to an existing password account with the same email.
- The standard registration flow does not generate or send email-confirmation tokens.
- Password-reset tokens are sent only by email and are not returned in API responses; configure SMTP if email-based password reset is required.
- Google sign-in still requires its OAuth credentials and continues to rely on Google's verified-email claim.
- Google sign-in and SMTP delivery still require live provider credentials and end-to-end verification.


## Persistent student sessions
- The application authentication cookie is configured for a 30-day lifetime.
- Sliding expiration renews an active session while the student continues using the platform.
- Password sign-in requests persistent authentication by default; Google sign-in also uses a persistent cookie.
- The cookie remains HttpOnly. Production cookies require HTTPS and use Secure with SameSite=None for the cross-origin frontend/API deployment.
- Multiple browser/device sign-ins are allowed by ASP.NET Core Identity. The current implementation does not yet expose a persisted per-device session registry or individual session-revocation interface; those require a dedicated session-management feature and must not be represented as available in the UI until implemented.
