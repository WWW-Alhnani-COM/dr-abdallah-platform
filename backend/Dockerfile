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
RUN apt-get update && apt-get install -y --no-install-recommends ffmpeg && rm -rf /var/lib/apt/lists/*
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DrAbdallah.Api.dll"]
