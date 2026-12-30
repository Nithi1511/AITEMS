using AITEMS.Domain.Enums;

namespace AITEMS.Domain.Services;

/// <summary>Counts the working days a leave uses, skipping Sundays and off Saturdays.</summary>
public static class LeaveDayCalculator
{
    public static decimal CountDays(LeaveSpan span)
    {
        decimal total = 0;
        for (var day = span.From; day <= span.To; day = day.AddDays(1))
        {
            if (!WorkCalendar.IsWorkingDay(day)) continue;
            var isHalf = (day == span.From && span.FromPortion != DayPortion.FullDay)
                      || (day == span.To && span.ToPortion != DayPortion.FullDay);
            total += isHalf ? 0.5m : 1m;
        }
        return total;
    }
}
