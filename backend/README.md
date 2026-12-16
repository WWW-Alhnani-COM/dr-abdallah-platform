# Backend

ASP.NET Core Web API targeting .NET 10.

## Run locally

```bash
dotnet restore DrAbdallah.Api/DrAbdallah.Api.csproj
dotnet run --project DrAbdallah.Api/DrAbdallah.Api.csproj
```

The API requires `ConnectionStrings:DefaultConnection` to point to a PostgreSQL database.

Health check: `/health`.

## Container

Build from the `backend/` directory:

```bash
docker build -t dr-abdallah-api .
docker run --rm -p 10000:10000 -e PORT=10000 -e ConnectionStrings__DefaultConnection="<connection-string>" dr-abdallah-api
```

## Render

See [DEPLOYMENT.md](./DEPLOYMENT.md) for service settings, required environment variables, database isolation, and Google OAuth callback configuration.
