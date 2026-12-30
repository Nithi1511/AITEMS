using AITEMS.Domain.Common;
using AITEMS.Domain.Enums;

namespace AITEMS.Domain.Services;

/// <summary>The dates a leave covers, including whether its first and last days are half days.</summary>
public readonly record struct LeaveSpan
{
    public LeaveSpan(DateOnly from, DayPortion fromPortion, DateOnly to, DayPortion toPortion)
    {
        if (to < from) throw new DomainException("The to date cannot be before the from date.");
        if (!Enum.IsDefined(fromPortion) || !Enum.IsDefined(toPortion)) throw new DomainException("Day type is not valid.");
        if (from == to && fromPortion != toPortion)
            throw new DomainException("A single-day leave must use the same day type for from and to.");
        if (from != to && fromPortion == DayPortion.FirstHalf)
            throw new DomainException("A leave over several days cannot start with a first-half day.");
        if (from != to && toPortion == DayPortion.SecondHalf)
            throw new DomainException("A leave over several days cannot end with a second-half day.");

        From = from;
        FromPortion = fromPortion;
        To = to;
        ToPortion = toPortion;
    }

    public DateOnly From { get; }
    public DayPortion FromPortion { get; }
    public DateOnly To { get; }
    public DayPortion ToPortion { get; }

    public static LeaveSpan SingleDay(DateOnly date, DayPortion portion = DayPortion.FullDay) => new(date, portion, date, portion);

    /// <summary>Two spans overlap when they share any half day.</summary>
    public bool Overlaps(LeaveSpan other) => StartSlot < other.EndSlot && other.StartSlot < EndSlot;

    // Each day is two half-day slots; a span is the half-open slot range [StartSlot, EndSlot).
    private int StartSlot => From.DayNumber * 2 + (FromPortion == DayPortion.SecondHalf ? 1 : 0);
    private int EndSlot => To.DayNumber * 2 + (ToPortion == DayPortion.FirstHalf ? 1 : 2);
}
