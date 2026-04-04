namespace RetailMedia.AvailabilityEngine.Core.Domain.Exceptions;

public abstract class DomainException : Exception
{
    public string ErrorCode { get; }
    protected DomainException(string errorCode, string message) : base(message) => ErrorCode = errorCode;
}

public class BookingConflictException : DomainException
{
    public Guid[] ConflictingBookingIds { get; }
    public (DateOnly Start, DateOnly End) OverlapPeriod { get; }

    public BookingConflictException(Guid[] conflictingBookingIds, DateOnly overlapStart, DateOnly overlapEnd)
        : base("BookingConflict", $"Placement capacity exceeded. Conflicting bookings: {string.Join(", ", conflictingBookingIds)}")
    {
        ConflictingBookingIds = conflictingBookingIds;
        OverlapPeriod = (overlapStart, overlapEnd);
    }
}

public class HierarchyCycleException : DomainException
{
    public HierarchyCycleException(Guid nodeId, Guid targetParentId)
        : base("HierarchyCycle", $"Cannot move node {nodeId} under its own descendant {targetParentId}.") { }
}

public class HierarchyDepthException : DomainException
{
    public HierarchyDepthException(int maxDepth)
        : base("HierarchyDepthExceeded", $"Hierarchy depth cannot exceed {maxDepth} levels.") { }
}

public class ActivePlacementsExistException : DomainException
{
    public ActivePlacementsExistException(Guid variantId)
        : base("ActivePlacementsExist", $"Variant {variantId} has active placements and cannot be deprecated.") { }
}

public class TenantNotFoundException : DomainException
{
    public TenantNotFoundException() : base("TenantNotFound", "Tenant not found.") { }
}

public class PlacementArchivedExceptionDomain : DomainException
{
    public PlacementArchivedExceptionDomain(Guid placementId)
        : base("PlacementArchived", $"Placement {placementId} is archived and cannot be booked.") { }
}
