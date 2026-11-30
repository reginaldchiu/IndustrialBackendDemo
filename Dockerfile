# ============================================
# Build stage
# ============================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy shared build configuration.
COPY global.json ./
COPY Directory.Build.props ./
COPY Directory.Packages.props ./

# Copy project files first to improve layer caching.
COPY src/IndustrialBackendDemo.Api/IndustrialBackendDemo.Api.csproj \
    src/IndustrialBackendDemo.Api/

COPY src/IndustrialBackendDemo.Application/IndustrialBackendDemo.Application.csproj \
    src/IndustrialBackendDemo.Application/

COPY src/IndustrialBackendDemo.Domain/IndustrialBackendDemo.Domain.csproj \
    src/IndustrialBackendDemo.Domain/

COPY src/IndustrialBackendDemo.Infrastructure/IndustrialBackendDemo.Infrastructure.csproj \
    src/IndustrialBackendDemo.Infrastructure/

# Restore API and its project dependencies.
RUN dotnet restore \
    src/IndustrialBackendDemo.Api/IndustrialBackendDemo.Api.csproj

# Copy the remaining source files.
COPY . .

# Publish the application.
RUN dotnet publish \
    src/IndustrialBackendDemo.Api/IndustrialBackendDemo.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false


# ============================================
# Runtime stage
# ============================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

# Install curl for Docker health checks.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# Copy published application.
COPY --from=build /app/publish .

# Configure ASP.NET Core.
ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

# Run as the non-root application user.
USER $APP_UID

# Container health check.
HEALTHCHECK \
    --interval=30s \
    --timeout=3s \
    --start-period=10s \
    --retries=3 \
    CMD curl --fail --silent http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "IndustrialBackendDemo.Api.dll"]
