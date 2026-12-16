# Backend deployment (Render)

The API is deployed as a separate Render Web Service using the Docker runtime and this directory as its root directory.

## Render service settings

- Repository: `https://github.com/WWW-Alhnani-COM/dr-abdallah-platform`
- Branch: `main` after the deployment PR is reviewed and merged
- Root Directory: `backend`
- Runtime: Docker
- Dockerfile Path: `./Dockerfile`
- Health Check Path: `/health`
- Region: Frankfurt (same region as the frontend)

The container listens on Render's injected `PORT` (defaulting to 10000 for local runs).

## Required environment variables

Set these in the Render API service's Environment page. Never commit their values.

| Variable | Purpose |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string for this platform only |
| `Frontend__BaseUrl` | `https://dr-abdallah-platform.onrender.com` |
| `Cors__AllowedOrigins__0` | `https://dr-abdallah-platform.onrender.com` |
| `Email__Smtp__Host` | SMTP host |
| `Email__Smtp__Port` | SMTP port |
| `Email__Smtp__UserName` | SMTP username |
| `Email__Smtp__Password` | SMTP password |
| `Email__Smtp__FromAddress` | Verified sender address |
| `Email__Smtp__FromName` | Sender display name |
| `Email__Smtp__EnableSsl` | Whether SMTP uses SSL/TLS (default: `true`) |
| `Authentication__Google__ClientId` | Google OAuth client ID |
| `Authentication__Google__ClientSecret` | Google OAuth client secret |

These names match the current `EmailOptions` properties in `DrAbdallah.Infrastructure/Identity/EmailOptions.cs`.

## Google OAuth callback

The ASP.NET Core Google authentication handler uses its default callback path, `/signin-google`. Register this exact redirect URI in Google Cloud Console after the API receives its final public URL:

`https://<api-service-host>/signin-google`

The application's own post-Google callback route is `/api/v1/auth/google/callback`; this is not the Google Console redirect URI.

## Frontend environment

After the API service is deployed and its public URL is verified, set this variable on the frontend Render service and redeploy it:

`NEXT_PUBLIC_API_BASE_URL=https://<api-service-host>`

Next.js embeds `NEXT_PUBLIC_*` values during the build, so a new frontend build is required.

## Database and migrations

Use a dedicated PostgreSQL database for this platform. Do not reuse the WEBORA database or any other project's database.

Apply reviewed EF Core migrations as a controlled release step after confirming the database connection and migration contents. Do not run destructive or automatic schema changes at application startup.

## Verification

1. Confirm `GET /health` returns HTTP 200.
2. Confirm `GET /` returns the API status payload.
3. Confirm CORS preflight from the frontend origin.
4. Confirm the frontend calls the deployed API, not `localhost`.
5. Test Google OAuth end-to-end only after the Google redirect URI, client credentials, cookies, and database are configured.
