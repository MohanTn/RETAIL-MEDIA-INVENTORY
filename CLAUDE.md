# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

### Build & Run

```bash
# Build
dotnet build src/RetailMedia.AvailabilityEngine.Api/RetailMedia.AvailabilityEngine.Api.csproj

# Run (local, SQLite, no external deps)
dotnet run --project src/RetailMedia.AvailabilityEngine.Api/RetailMedia.AvailabilityEngine.Api.csproj

# Run with file watcher (auto-restart on changes)
dotnet watch run --project src/RetailMedia.AvailabilityEngine.Api/RetailMedia.AvailabilityEngine.Api.csproj

# Docker (full stack: API + PostgreSQL + Redis)
cp .env.example .env   # then edit .env with passwords
docker compose up -d
```

Local API runs on `http://localhost:5222`, Swagger at `/swagger`. Docker uses port `8080`.

### Testing

```bash
# Unit tests
dotnet test tests/RetailMedia.AvailabilityEngine.Tests.Unit

# Integration tests (SQLite in-process, no external deps required)
DB_PROVIDER=sqlite dotnet test tests/RetailMedia.AvailabilityEngine.Tests.Integration

# Single test by name
dotnet test tests/RetailMedia.AvailabilityEngine.Tests.Unit --filter "FullyQualifiedName~TestClassName.MethodName"

# Performance tests
dotnet test tests/RetailMedia.AvailabilityEngine.Tests.Performance
```

### Database Migrations

```bash
# Add migration
dotnet ef migrations add <MigrationName> \
  --project src/RetailMedia.AvailabilityEngine.EntityFramework \
  --startup-project src/RetailMedia.AvailabilityEngine.Api

# Apply migrations manually
dotnet ef database update \
  --project src/RetailMedia.AvailabilityEngine.EntityFramework \
  --startup-project src/RetailMedia.AvailabilityEngine.Api
```

Auto-migration on startup is controlled by `AUTO_MIGRATE=true` env var (dev only).

## Architecture

Clean layered architecture with 4 projects:

```
RetailMedia.AvailabilityEngine.Core            ← Domain: entities, interfaces, value objects
RetailMedia.AvailabilityEngine.EntityFramework ← Data: EF Core repos, services, DB strategies
RetailMedia.AvailabilityEngine.Api             ← Presentation: controllers, DTOs, middleware
RetailMedia.AvailabilityEngine.Client          ← SDK for external consumers
```

**Dependency direction:** Api → EntityFramework → Core. The `Core` project has no dependencies on EF or infrastructure.

### Domain Model

10 core entities in `Core/Domain/Entities/`: `Tenant`, `Store`, `Placement`, `Booking`, `ApiKey`, `StoreHierarchyNode`, `PlacementType`, `PlacementVariant`, `BookingConflict`, and `AuditableEntity` (base class). Value objects: `DateRange`, `GridPosition`.

### Multi-tenancy

All data is tenant-scoped. Authentication uses API keys (`rmk_*` prefix) in the `X-Api-Key` header. Tenant provisioning requires a `SUPER_ADMIN_KEY`. API key scopes: `read:availability`, `write:bookings`, `admin:inventory`, `read:insights`, `admin:keys`.

### Database Strategy Pattern

`EntityFramework/Strategies/` contains provider-specific implementations for PostgreSQL, SQL Server, and SQLite. The active provider is selected via `DB_PROVIDER` env var. SQLite is the default and is used for all local dev and integration tests.

### Caching

Two cache providers: in-memory (default) or Redis. Controlled via `CACHE_PROVIDER` and `REDIS_CONNECTION_STRING` env vars. Availability query results are cached with TTL from `CACHE_TTL_SECONDS` (default 300s).

### API Structure

Base path: `/api/v1/`. Eight controllers: `Admin`, `Availability`, `Bookings`, `Stores`, `Placements`, `Health`, `Insights`, `Planogram`.

## Key Configuration

All runtime configuration via environment variables (see `.env.example`):
- `DB_PROVIDER` — `sqlite` | `postgresql` | `sqlserver`
- `CONNECTION_STRING` — DB connection (defaults to SQLite file)
- `CACHE_PROVIDER` — `memory` | `redis`
- `SUPER_ADMIN_KEY` — required for admin tenant provisioning
- `ASPNETCORE_ENVIRONMENT` — `Development` enables Swagger UI
