namespace CTRMate.Domain.Common;

/// <summary>
/// Helpers for delivery months, which are stored as the first day of the month.
/// </summary>
public static class DeliveryMonth
{
    /// <summary>Returns the first day of the month that contains <paramref name="date"/>.</summary>
    public static DateOnly StartOf(DateOnly date) => new(date.Year, date.Month, 1);

    /// <summary>
    /// Returns the first day of every month from <paramref name="start"/> to <paramref name="end"/>, both inclusive.
    /// Any day inside a month stands for that month.
    /// </summary>
    public static IReadOnlyList<DateOnly> Range(DateOnly start, DateOnly end)
    {
        var first = StartOf(start);
        var last = StartOf(end);

        if (last < first)
        {
            throw new DomainException("Delivery end month must not be before the start month.");
        }

        var months = new List<DateOnly>();
        for (var month = first; month <= last; month = month.AddMonths(1))
        {
            months.Add(month);
        }

        return months;
    }
}
