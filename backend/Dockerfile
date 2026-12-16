FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["DrAbdallah.Api/DrAbdallah.Api.csproj", "DrAbdallah.Api/"]
COPY ["DrAbdallah.Domain/DrAbdallah.Domain.csproj", "DrAbdallah.Domain/"]
COPY ["DrAbdallah.Infrastructure/DrAbdallah.Infrastructure.csproj", "DrAbdallah.Infrastructure/"]
RUN dotnet restore "DrAbdallah.Api/DrAbdallah.Api.csproj"

COPY . .
WORKDIR /src/DrAbdallah.Api
RUN dotnet publish "DrAbdallah.Api.csproj" --configuration Release --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
RUN set -eux; \\
    for attempt in 1 2 3 4 5; do \\
      if apt-get -o Acquire::Retries=3 update && apt-get -o Acquire::Retries=3 install -y --no-install-recommends ffmpeg; then \\
        rm -rf /var/lib/apt/lists/*; \\
        exit 0; \\
      fi; \\
      sleep 5; \\
    done; \\
    exit 1
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DrAbdallah.Api.dll"]
