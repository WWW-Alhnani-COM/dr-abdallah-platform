# Authentication setup (v0.1)

## Implemented API routes

All routes are under `/api/v1/auth`.

| Method | Route | Purpose |
|---|---|---|
| GET | `/csrf` | Issue an antiforgery request token and cookie |
| POST | `/register` | Create a student account and send email verification |
| POST | `/confirm-email` | Confirm the email using the one-time Identity token |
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
- `Frontend__BaseUrl`: public frontend origin, for example `https://your-frontend.example`.
- `Cors__AllowedOrigins__0`: exact frontend origin, with scheme and no trailing slash.
- `Email__Smtp__Host`, `Email__Smtp__Port`, `Email__Smtp__UserName`, `Email__Smtp__Password`, `Email__Smtp__FromAddress`, `Email__Smtp__FromName`, `Email__Smtp__EnableSsl`.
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

- Passwords are managed by ASP.NET Core Identity; email confirmation is required before password sign-in.
- Failed password attempts are locked after five failures for fifteen minutes.
- Authentication endpoints are rate-limited by client IP.
- State-changing authentication requests validate antiforgery tokens.
- Session cookies are HttpOnly; production cookies are Secure and SameSite=None for cross-origin frontend/API deployments.
- Google accounts are not automatically linked to an existing password account with the same email.
- Email confirmation and password-reset tokens are sent only by email and are not returned in API responses.
- Configure SMTP and Google credentials before enabling those flows in production.
- Google sign-in and SMTP delivery still require live provider credentials and end-to-end verification.
