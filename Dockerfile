# Multi-stage production Dockerfile for SoundscapeStudio (.NET 10 + Kestrel on Cloud Run)
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copy build props and project files first to leverage Docker layer caching
COPY Directory.Build.props .editorconfig ./
COPY src/SoundscapeStudio.Web/SoundscapeStudio.Web.csproj src/SoundscapeStudio.Web/
RUN dotnet restore src/SoundscapeStudio.Web/SoundscapeStudio.Web.csproj

# Copy source and publish Release build
COPY src/SoundscapeStudio.Web/ src/SoundscapeStudio.Web/
RUN dotnet publish src/SoundscapeStudio.Web/SoundscapeStudio.Web.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# Minimal, non-root, chiseled ASP.NET Core 10 runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

# Cloud Run sets $PORT (default 8080); Program.cs honors $PORT when present.
# Default presets path uses /tmp (writable by non-root user) unless overridden by a mounted volume.
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    SoundscapeStorage__PresetsFilePath=/tmp/soundscape-data/presets.json

EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "SoundscapeStudio.Web.dll"]
