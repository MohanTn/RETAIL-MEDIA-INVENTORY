namespace RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

public sealed record DateRange
{
    public DateOnly StartDate { get; }
    public DateOnly EndDate { get; }

    public DateRange(DateOnly startDate, DateOnly endDate)
    {
        if (startDate > endDate)
            throw new ArgumentException($"StartDate ({startDate}) must be <= EndDate ({endDate}).");
        StartDate = startDate;
        EndDate = endDate;
    }

    public int DurationDays => EndDate.DayNumber - StartDate.DayNumber + 1;

    public bool Overlaps(DateRange other)
        => StartDate <= other.EndDate && EndDate >= other.StartDate;

    public static DateRange CurrentWeek()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
        return new DateRange(startOfWeek, startOfWeek.AddDays(6));
    }
}
