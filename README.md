# Retail Media Availability Engine

[![CI Status](https://github.com/MohanTn/git-github.com-MohanTn-RETAIL-MEDIA-INVENTORY/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/MohanTn/git-github.com-MohanTn-RETAIL-MEDIA-INVENTORY/actions/workflows/ci.yml)

Open-source inventory management engine for retail media platforms. Manages physical in-store placement availability, bookings, store hierarchies, and delivers planogram data and manager insights.

## Developer Setup

👉 **[Local Development & Debugging Guide →](./DEVELOPMENT.md)**

Quick reference: Press **F5** in VS Code to debug locally on **http://localhost:5222**, or run `docker compose up` for containerized setup.

## 5-Minute Quickstart

### Prerequisites
- Docker & Docker Compose
- `.env` file (copy from `.env.example` and fill in passwords)

### Start

```bash
cp .env.example .env
# Edit .env — set strong passwords for POSTGRES_APP_PASSWORD, REDIS_PASSWORD, SUPER_ADMIN_KEY

docker compose up -d
```

The API starts on `http://localhost:8080`. Swagger UI is available at `http://localhost:8080/swagger` in Development mode.

### Issue an API Key

```bash
# Create a tenant (requires SUPER_ADMIN_KEY from .env)
curl -X POST http://localhost:8080/api/v1/admin/tenants \
  -H "X-Api-Key: <your-super-admin-key>" \
  -H "Content-Type: application/json" \
  -d '{"name": "Acme Retail", "slug": "acme-retail"}'
# Returns: {"id": "<tenant-id>", ...}

# Issue an API key for the tenant
curl -X POST "http://localhost:8080/api/v1/admin/tenants/<tenant-id>/api-keys" \
  -H "X-Api-Key: <your-super-admin-key>" \
  -H "Content-Type: application/json" \
  -d '{"name": "My Integration Key", "scopes": ["read:availability", "write:bookings", "admin:inventory"]}'
# Returns: {"plainTextKey": "rmk_...", ...}
# SAVE THE PLAIN TEXT KEY — it is shown only once!
```

### Query Availability

```bash
curl "http://localhost:8080/api/v1/availability?placementId=<id>&startDate=2024-06-01&endDate=2024-06-30" \
  -H "X-Api-Key: rmk_..."
# Returns: {"status": "Available", "remainingCapacity": 1, ...}
```

### Create a Booking

```bash
curl -X POST http://localhost:8080/api/v1/bookings \
  -H "X-Api-Key: rmk_..." \
  -H "Content-Type: application/json" \
  -d '{
    "placementId": "<placement-id>",
    "startDate": "2024-06-01",
    "endDate": "2024-06-30",
    "campaignId": "SUMMER-2024",
    "advertiserName": "Acme Brand Co."
  }'
```

---

## Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                   RetailMedia.AvailabilityEngine.Api             │
│  Controllers: Availability, Bookings, Stores, Placements,        │
│              Planogram, Insights, Admin, Health                  │
├─────────────────────────────────────────────────────────────────┤
│             RetailMedia.AvailabilityEngine.EntityFramework        │
│  Services: AvailabilityEngine, BookingService, HierarchyService, │
│            PlacementTypeService, PlanogramService, InsightsService│
│  Strategies: PostgreSQL | SqlServer | SQLite availability query  │
│  Cache: IDistributedCache (Memory | Redis)                       │
├─────────────────────────────────────────────────────────────────┤
│               RetailMedia.AvailabilityEngine.Core                │
│  Entities: Tenant, ApiKey, Store, StoreHierarchyNode,            │
│            PlacementType, PlacementVariant, Placement, Booking   │
│  ValueObjects: DateRange, GridPosition                           │
│  Interfaces: IAvailabilityEngine, IBookingService, ...           │
└─────────────────────────────────────────────────────────────────┘
```

## Configuration

| Variable | Default | Description |
|----------|---------|-------------|
| `DB_PROVIDER` | `sqlite` | `postgresql` \| `sqlserver` \| `sqlite` |
| `CONNECTION_STRING` | SQLite file | Database connection string |
| `CACHE_PROVIDER` | `memory` | `memory` \| `redis` |
| `REDIS_CONNECTION_STRING` | — | Redis connection (required when CACHE_PROVIDER=redis) |
| `CACHE_TTL_SECONDS` | `300` | Availability cache TTL |
| `SUPER_ADMIN_KEY` | — | Master key for tenant provisioning |
| `AUTO_MIGRATE` | `false` | Auto-run migrations on startup (development only) |

## API Scopes

| Scope | Description |
|-------|-------------|
| `read:availability` | Query availability and read placements/stores |
| `write:bookings` | Create, cancel, and update bookings |
| `admin:inventory` | Manage stores, hierarchies, placements, placement types |
| `read:insights` | Access manager insights and analytics |
| `admin:keys` | Manage API keys |

## Salesforce Integration Example

```apex
// Apex — query availability from Salesforce
public class AvailabilityEngineClient {
    private static final String BASE_URL = 'https://your-engine-host/api/v1';
    private static final String API_KEY = 'rmk_your_api_key'; // Store in Custom Metadata or Named Credential

    public static Map<String, Object> queryAvailability(String placementId, Date startDate, Date endDate) {
        Http http = new Http();
        HttpRequest req = new HttpRequest();
        req.setEndpoint(BASE_URL + '/availability?placementId=' + placementId
            + '&startDate=' + String.valueOf(startDate)
            + '&endDate=' + String.valueOf(endDate));
        req.setMethod('GET');
        req.setHeader('X-Api-Key', API_KEY);
        req.setHeader('Content-Type', 'application/json');

        HttpResponse res = http.send(req);
        if (res.getStatusCode() == 200) {
            return (Map<String, Object>) JSON.deserializeUntyped(res.getBody());
        }
        throw new CalloutException('Availability query failed: ' + res.getStatus());
    }

    public static Id createBooking(String placementId, Date startDate, Date endDate, String campaignId, String advertiserName) {
        Http http = new Http();
        HttpRequest req = new HttpRequest();
        req.setEndpoint(BASE_URL + '/bookings');
        req.setMethod('POST');
        req.setHeader('X-Api-Key', API_KEY);
        req.setHeader('Content-Type', 'application/json');

        Map<String, Object> body = new Map<String, Object>{
            'placementId' => placementId,
            'startDate' => String.valueOf(startDate),
            'endDate' => String.valueOf(endDate),
            'campaignId' => campaignId,
            'advertiserName' => advertiserName
        };
        req.setBody(JSON.serialize(body));

        HttpResponse res = http.send(req);
        if (res.getStatusCode() == 201) {
            Map<String, Object> result = (Map<String, Object>) JSON.deserializeUntyped(res.getBody());
            return (Id) result.get('id');
        }
        if (res.getStatusCode() == 409) {
            throw new BookingConflictException('Placement is fully booked for the requested period.');
        }
        throw new CalloutException('Booking failed: ' + res.getStatus());
    }

    public class BookingConflictException extends Exception {}
}
```

> **Security note:** Store the API key in a Salesforce Named Credential or Custom Metadata Type — never hardcode it in Apex code.

## Running Tests

```bash
# Unit tests
dotnet test tests/RetailMedia.AvailabilityEngine.Tests.Unit

# Integration tests (SQLite — no external dependencies)
DB_PROVIDER=sqlite dotnet test tests/RetailMedia.AvailabilityEngine.Tests.Integration
```

## License

MIT — free for commercial and open-source use.
