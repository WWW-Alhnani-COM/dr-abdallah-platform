# Backend

ASP.NET Core Web API targeting .NET 10.

## Run locally

```bash
dotnet restore DrAbdallah.Api/DrAbdallah.Api.csproj
dotnet run --project DrAbdallah.Api/DrAbdallah.Api.csproj
```

Health check: `/health`.

## Render deployment

Create a Render Web Service from this repository with:

- Runtime: Docker
- Root Directory: `backend`
- Dockerfile path: `./Dockerfile` (relative to the `backend` root directory)
- Region: Frankfurt (to match the current frontend service)
- Health Check Path: `/health`

Configure these environment variables on the API service:

| Variable | Purpose |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ASPNETCORE_HTTP_PORTS` | `10000` |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string (use the provider's pooled/runtime connection string) |
| `Database__ApplyMigrationsOnStartup` | Set to `true` for the first deployment after verifying the migration against an empty database |
| `Frontend__BaseUrl` | `https://dr-abdallah-platform.onrender.com` |
| `Cors__AllowedOrigins__0` | `https://dr-abdallah-platform.onrender.com` |
| `Authentication__Google__ClientId` | Google OAuth client ID |
| `Authentication__Google__ClientSecret` | Google OAuth client secret |
| `Email__Smtp__...` | SMTP provider settings from the selected mail service |

Do not commit secrets or production connection strings. The Google OAuth authorized redirect URI must point to the API host at `/signin-google` (the ASP.NET Core Google handler callback path).

The API exposes `/health` for Render health checks. The Docker image listens on port 10000.
