using RetailMedia.AvailabilityEngine.Core.Models;

namespace RetailMedia.AvailabilityEngine.Api.DTOs;

// Availability
public record AvailabilityQueryRequest(Guid PlacementId, DateOnly StartDate, DateOnly EndDate);
public record BulkAvailabilityRequest(List<Guid> PlacementIds, DateOnly StartDate, DateOnly EndDate);
public record AvailabilityResponse(Guid PlacementId, string Status, int MaxConcurrentBookings, int BookedCount, int RemainingCapacity, DateTimeOffset QueriedAt);

// Tenants and API keys
public record CreateTenantRequest(string Name, string Slug);
public record CreateApiKeyRequest(string Name, string[] Scopes, DateTimeOffset? ExpiresAt);
public record ApiKeyCreatedResponse(Guid Id, string PlainTextKey, string[] Scopes, DateTimeOffset? ExpiresAt);

// Stores
public record CreateStoreRequest(string Name, string ExternalId, int GridWidth, int GridHeight);
public record CreateHierarchyNodeRequest(Guid? ParentNodeId, string Name, int SortOrder = 0);
public record MoveNodeRequest(Guid? NewParentId);

// Placements
public record CreatePlacementTypeRequest(string MachineName, string DisplayName);
public record CreateVariantRequest(string MachineName, string DisplayName);
public record UpdateVariantRequest(string DisplayName);
public record CreatePlacementRequest(Guid StoreHierarchyNodeId, Guid PlacementVariantId, string Name, string ExternalId, int MaxConcurrentBookings = 1, int? GridX = null, int? GridY = null, int? GridWidth = null, int? GridHeight = null);

// Bookings
public record CreateBookingRequest(Guid PlacementId, DateOnly StartDate, DateOnly EndDate, string CampaignId, string AdvertiserName, string? IdempotencyKey = null, string? Metadata = null);
public record UpdateBookingDatesRequest(DateOnly StartDate, DateOnly EndDate);

// Pagination
public record PagedResponse<T>(List<T> Items, int TotalCount, int Page, int PageSize);
