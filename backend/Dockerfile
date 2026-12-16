# Build and publish the ASP.NET Core API with the .NET 10 SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY DrAbdallah.Domain/DrAbdallah.Domain.csproj DrAbdallah.Domain/
COPY DrAbdallah.Infrastructure/DrAbdallah.Infrastructure.csproj DrAbdallah.Infrastructure/
COPY DrAbdallah.Api/DrAbdallah.Api.csproj DrAbdallah.Api/
RUN dotnet restore DrAbdallah.Api/DrAbdallah.Api.csproj

COPY . .
RUN dotnet publish DrAbdallah.Api/DrAbdallah.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# Runtime image.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 10000
COPY --from=build /app/publish .
# Render provides PORT at runtime; default to 10000 for local container runs.
ENTRYPOINT ["sh", "-c", "dotnet DrAbdallah.Api.dll --urls http://0.0.0.0:${PORT:-10000}"]
