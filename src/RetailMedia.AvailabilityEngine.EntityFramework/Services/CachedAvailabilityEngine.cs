using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.Core.Models;
using System.Text.Json;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Services;

public class CachedAvailabilityEngine : IAvailabilityEngine
{
    private readonly IAvailabilityEngine _inner;
    private readonly IDistributedCache _cache;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CachedAvailabilityEngine> _logger;
    private readonly TimeSpan _ttl;

    public CachedAvailabilityEngine(
        IAvailabilityEngine inner,
        IDistributedCache cache,
        ITenantContext tenantContext,
        ILogger<CachedAvailabilityEngine> logger,
        int cacheTtlSeconds = 300)
    {
        _inner = inner;
        _cache = cache;
        _tenantContext = tenantContext;
        _logger = logger;
        _ttl = TimeSpan.FromSeconds(cacheTtlSeconds);
    }

    public async Task<AvailabilityResult> GetAvailabilityAsync(Guid placementId, DateRange dateRange, CancellationToken ct = default)
    {
        var cacheKey = BuildKey(placementId, dateRange);
        var cached = await _cache.GetStringAsync(cacheKey, ct);

        if (cached != null)
        {
            var result = JsonSerializer.Deserialize<AvailabilityResult>(cached);
            if (result != null) return result;
        }

        var fresh = await _inner.GetAvailabilityAsync(placementId, dateRange, ct);
        await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(fresh),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = _ttl }, ct);
        return fresh;
    }

    public async Task<IReadOnlyList<AvailabilityResult>> GetBulkAvailabilityAsync(IReadOnlyList<Guid> placementIds, DateRange dateRange, CancellationToken ct = default)
    {
        // For bulk, delegate to inner and cache individually
        var results = await _inner.GetBulkAvailabilityAsync(placementIds, dateRange, ct);

        foreach (var r in results)
        {
            var key = BuildKey(r.PlacementId, dateRange);
            await _cache.SetStringAsync(key, JsonSerializer.Serialize(r),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = _ttl }, ct);
        }

        return results;
    }

    public Task EvictAsync(Guid placementId, CancellationToken ct = default)
    {
        // Pattern eviction not directly supported by IDistributedCache; use prefix-based key tracking
        _logger.LogDebug("Cache eviction requested for placement {PlacementId}", placementId);
        // For production Redis, use SCAN + DEL pattern; for memory cache this is a no-op
        // The TTL will naturally expire stale entries
        return Task.CompletedTask;
    }

    private string BuildKey(Guid placementId, DateRange dateRange)
        => $"avail:{_tenantContext.TenantId}:{placementId}:{dateRange.StartDate:yyyyMMdd}:{dateRange.EndDate:yyyyMMdd}";
}
