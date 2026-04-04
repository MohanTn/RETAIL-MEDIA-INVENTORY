using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.Exceptions;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using System.Text.RegularExpressions;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Services;

public partial class PlacementTypeService : IPlacementTypeService
{
    [GeneratedRegex(@"^[a-zA-Z][a-zA-Z0-9_\-]{0,99}$")]
    private static partial Regex MachineNameRegex();

    private readonly AvailabilityDbContext _db;
    private readonly ITenantContext _tenantContext;

    public PlacementTypeService(AvailabilityDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<PlacementType> CreatePlacementTypeAsync(string machineName, string displayName, CancellationToken ct = default)
    {
        ValidateMachineName(machineName);
        var type = new PlacementType
        {
            TenantId = _tenantContext.TenantId,
            MachineName = machineName,
            DisplayName = displayName[..Math.Min(displayName.Length, 200)]
        };
        _db.PlacementTypes.Add(type);
        await _db.SaveChangesAsync(ct);
        return type;
    }

    public async Task<PlacementVariant> CreateVariantAsync(Guid placementTypeId, string machineName, string displayName, CancellationToken ct = default)
    {
        ValidateMachineName(machineName);
        var variant = new PlacementVariant
        {
            TenantId = _tenantContext.TenantId,
            PlacementTypeId = placementTypeId,
            MachineName = machineName,
            DisplayName = displayName[..Math.Min(displayName.Length, 200)]
        };
        _db.PlacementVariants.Add(variant);
        await _db.SaveChangesAsync(ct);
        return variant;
    }

    public async Task<PlacementVariant> UpdateVariantAsync(Guid variantId, string displayName, CancellationToken ct = default)
    {
        var variant = await _db.PlacementVariants
            .FirstOrDefaultAsync(v => v.Id == variantId && v.TenantId == _tenantContext.TenantId, ct)
            ?? throw new KeyNotFoundException($"Variant {variantId} not found.");
        variant.DisplayName = displayName[..Math.Min(displayName.Length, 200)];
        await _db.SaveChangesAsync(ct);
        return variant;
    }

    public async Task DeprecateVariantAsync(Guid variantId, CancellationToken ct = default)
    {
        var variant = await _db.PlacementVariants
            .FirstOrDefaultAsync(v => v.Id == variantId && v.TenantId == _tenantContext.TenantId, ct)
            ?? throw new KeyNotFoundException($"Variant {variantId} not found.");

        var hasActive = await _db.Placements
            .AnyAsync(p => p.PlacementVariantId == variantId && !p.IsArchived && p.TenantId == _tenantContext.TenantId, ct);

        if (hasActive)
            throw new ActivePlacementsExistException(variantId);

        variant.IsDeprecated = true;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PlacementType>> GetAllTypesAsync(CancellationToken ct = default)
        => await _db.PlacementTypes
            .Include(t => t.Variants)
            .Where(t => t.TenantId == _tenantContext.TenantId)
            .ToListAsync(ct);

    private static void ValidateMachineName(string name)
    {
        if (!MachineNameRegex().IsMatch(name))
            throw new ArgumentException($"machineName '{name}' must match ^[a-zA-Z][a-zA-Z0-9_-]{{0,99}}$");
    }
}
