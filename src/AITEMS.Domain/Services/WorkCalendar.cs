namespace AITEMS.Domain.Services;

/// <summary>
/// The company working week: every Sunday is off, and Saturdays alternate between working and off.
/// Saturday 9 January 2027 is a working Saturday; the pattern alternates from that date in both directions.
/// </summary>
public static class WorkCalendar
{
    public static readonly DateOnly WorkingSaturdayAnchor = new(2027, 1, 9);

    public static bool IsWorkingDay(DateOnly date) => date.DayOfWeek switch
    {
        DayOfWeek.Sunday => false,
        DayOfWeek.Saturday => IsWorkingSaturday(date),
        _ => true,
    };

    public static bool IsWorkingSaturday(DateOnly saturday)
    {
        if (saturday.DayOfWeek != DayOfWeek.Saturday) return false;
        var weeksFromAnchor = (saturday.DayNumber - WorkingSaturdayAnchor.DayNumber) / 7;
        return weeksFromAnchor % 2 == 0;
    }
}
