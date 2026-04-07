using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using System.Security.Cryptography;
using System.Text;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Services;

public class ApiKeyService : IApiKeyService
{
    private const int Pbkdf2Iterations = 100_000;
    private const int SaltBytes = 32;
    private const int HashBytes = 32;
    private const string KeyPrefix = "rmk_";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    private readonly AvailabilityDbContext _db;
    private readonly IMemoryCache _cache;

    public ApiKeyService(AvailabilityDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<Tenant> CreateTenantAsync(string name, string slug, CancellationToken ct = default)
    {
        var tenant = new Tenant { Name = name, Slug = slug };
        // Set TenantId to the tenant's own Id (self-referential root entity).
        // This allows the Tenant to be created without a tenant context, while still
        // inheriting the multi-tenant AuditableEntity infrastructure.
        tenant.TenantId = tenant.Id;
        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync(ct);
        return tenant;
    }

    public async Task<(ApiKey Key, string PlainTextKey)> IssueApiKeyAsync(Guid tenantId, string name, string[] scopes, DateTimeOffset? expiresAt = null, CancellationToken ct = default)
    {
        var rawKey = $"{KeyPrefix}{GenerateSecureRandomString(32)}";
        var salt = GenerateRandomBytes(SaltBytes);
        var hash = ComputePbkdf2Hash(rawKey, salt);

        var apiKey = new ApiKey
        {
            TenantId = tenantId,
            KeyHash = Convert.ToBase64String(hash),
            KeySalt = Convert.ToBase64String(salt),
            KeyPrefix = rawKey[..8],
            Name = name,
            Scopes = scopes,
            ExpiresAt = expiresAt
        };

        _db.ApiKeys.Add(apiKey);
        await _db.SaveChangesAsync(ct);
        return (apiKey, rawKey);
    }

    public async Task<ApiKeyValidationResult> ValidateApiKeyAsync(string plainTextKey, CancellationToken ct = default)
    {
        var prefix = plainTextKey.Length >= 8 ? plainTextKey[..8] : plainTextKey;
        var cacheKey = $"apikey:{prefix}";

        if (_cache.TryGetValue(cacheKey, out ApiKeyValidationResult? cached))
        {
            if (cached != null && cached.IsValid)
                return ValidateAgainstHash(plainTextKey, cached);
            return new ApiKeyValidationResult { IsValid = false };
        }

        var keys = await _db.ApiKeys
            .IgnoreQueryFilters()
            .Where(k => k.KeyPrefix == prefix && k.IsActive && k.DeletedAt == null)
            .Select(k => new { k.Id, k.TenantId, k.KeyHash, k.KeySalt, k.Scopes, k.ExpiresAt })
            .ToListAsync(ct);

        foreach (var key in keys)
        {
            var salt = Convert.FromBase64String(key.KeySalt);
            var expectedHash = ComputePbkdf2Hash(plainTextKey, salt);
            var storedHash = Convert.FromBase64String(key.KeyHash);

            if (!CryptographicOperations.FixedTimeEquals(expectedHash, storedHash))
                continue;

            if (key.ExpiresAt.HasValue && key.ExpiresAt.Value < DateTimeOffset.UtcNow)
                continue;

            var result = new ApiKeyValidationResult
            {
                IsValid = true,
                TenantId = key.TenantId,
                Scopes = key.Scopes
            };

            _cache.Set(cacheKey, result, CacheTtl);
            return result;
        }

        _cache.Set(cacheKey, new ApiKeyValidationResult { IsValid = false }, TimeSpan.FromMinutes(1));
        return new ApiKeyValidationResult { IsValid = false };
    }

    public async Task RevokeApiKeyAsync(Guid keyId, CancellationToken ct = default)
    {
        var key = await _db.ApiKeys.FindAsync(new object[] { keyId }, ct)
            ?? throw new KeyNotFoundException($"API key {keyId} not found.");
        key.IsActive = false;
        key.DeletedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        _cache.Remove($"apikey:{key.KeyPrefix}");
    }

    public async Task<IReadOnlyList<ApiKey>> ListApiKeysAsync(Guid tenantId, CancellationToken ct = default)
        => await _db.ApiKeys.Where(k => k.TenantId == tenantId && k.DeletedAt == null).ToListAsync(ct);

    private static ApiKeyValidationResult ValidateAgainstHash(string plainTextKey, ApiKeyValidationResult cached)
        => cached;

    private static byte[] ComputePbkdf2Hash(string key, byte[] salt)
        => Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(key),
            salt,
            Pbkdf2Iterations,
            HashAlgorithmName.SHA256,
            HashBytes);

    private static byte[] GenerateRandomBytes(int length)
    {
        var bytes = new byte[length];
        RandomNumberGenerator.Fill(bytes);
        return bytes;
    }

    private static string GenerateSecureRandomString(int byteLength)
        => Convert.ToBase64String(GenerateRandomBytes(byteLength))
            .Replace("+", "A").Replace("/", "B").Replace("=", "C")[..byteLength];
}
