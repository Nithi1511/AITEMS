using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;

namespace AITEMS.Domain.Services;

/// <summary>How many days of a leave type an employee is entitled to in a calendar year.</summary>
public static class LeaveAllowance
{
    /// <summary>
    /// The entitlement in the year of <paramref name="on"/>, or null when the type has no limit (zero days allowed).
    /// Yearly types are prorated from the month of joining; monthly types build up month by month until <paramref name="on"/>.
    /// </summary>
    public static decimal? For(LeaveType type, DateOnly dateOfJoining, DateOnly on)
    {
        if (type.DaysAllowed == 0) return null;
        if (dateOfJoining.Year > on.Year) return 0;

        var firstMonth = dateOfJoining.Year == on.Year ? dateOfJoining.Month : 1;
        return type.Period switch
        {
            LeavePeriod.Monthly => type.DaysAllowed * Math.Max(0, on.Month - firstMonth + 1),
            _ => RoundDownToHalfDay(type.DaysAllowed * (13 - firstMonth) / 12m),
        };
    }

    private static decimal RoundDownToHalfDay(decimal days) => Math.Floor(days * 2) / 2;
}
