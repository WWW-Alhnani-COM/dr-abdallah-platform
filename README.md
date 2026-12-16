# Dr Abdallah Platform

A bilingual (Arabic/English) English-learning platform for first-, second-, and third-year secondary-school students.

## Technology

- **Frontend:** Next.js, React, TypeScript
- **Backend:** ASP.NET Core Web API, C#
- **Database:** PostgreSQL with Entity Framework Core (planned)
- **Architecture:** Modular Monolith

## Repository layout

```text
frontend/       Next.js application
backend/        ASP.NET Core API
docs/           Architecture and product documentation
.github/        CI workflows
```

## Local development

### Frontend

```bash
cd frontend
npm install
npm run dev
```

### Backend

Install the .NET 10 SDK, then run:

```bash
cd backend/DrAbdallah.Api
dotnet restore
dotnet run
```

The API health endpoint is available at `/health`.

## Configuration

Copy `backend/DrAbdallah.Api/appsettings.Development.example.json` to `appsettings.Development.json` and provide local values. Never commit credentials, production connection strings, or API keys.

For Google OAuth on Render, configure ASP.NET Core to process Render's forwarded HTTPS scheme. See the [Render Google OAuth deployment guide](docs/deployment/render-google-oauth.md) for the required backend environment variable and security considerations.

## Product scope

The initial commit establishes runnable application scaffolding only. Student accounts, courses, subscriptions, manual payment review, lessons, quizzes, homework, notifications, and administration workflows will be implemented after their requirements are documented and approved.

Video architecture is not implemented in this scaffold. PostgreSQL BYTEA/chunked storage, FFmpeg processing, HLS delivery, and retention of original plus 360p/480p/720p/1080p renditions require capacity, streaming, backup, and performance validation in the SRS before implementation.

## Quality

Pull requests should pass the GitHub Actions workflow before review and merge.
