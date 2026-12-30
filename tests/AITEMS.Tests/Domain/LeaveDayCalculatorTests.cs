using AITEMS.Domain.Common;
using AITEMS.Domain.Enums;
using AITEMS.Domain.Services;

namespace AITEMS.Tests.Domain;

public class LeaveDayCalculatorTests
{
    private static DateOnly D(int month, int day) => new(2027, month, day);

    [Fact]
    public void Monday_to_Friday_is_five_days() =>
        Assert.Equal(5m, LeaveDayCalculator.CountDays(new LeaveSpan(D(1, 11), DayPortion.FullDay, D(1, 15), DayPortion.FullDay)));

    [Fact]
    public void A_week_ending_on_an_off_Saturday_skips_the_weekend() =>
        // Mon 11 Jan to Mon 18 Jan: Sat 16 is off, Sun 17 is off.
        Assert.Equal(6m, LeaveDayCalculator.CountDays(new LeaveSpan(D(1, 11), DayPortion.FullDay, D(1, 18), DayPortion.FullDay)));

    [Fact]
    public void A_working_Saturday_is_counted() =>
        // Fri 8 Jan to Mon 11 Jan: Sat 9 is working, Sun 10 is off.
        Assert.Equal(3m, LeaveDayCalculator.CountDays(new LeaveSpan(D(1, 8), DayPortion.FullDay, D(1, 11), DayPortion.FullDay)));

    [Fact]
    public void A_half_day_counts_as_half() =>
        Assert.Equal(0.5m, LeaveDayCalculator.CountDays(LeaveSpan.SingleDay(D(1, 12), DayPortion.FirstHalf)));

    [Fact]
    public void Half_days_at_both_ends_take_off_one_day() =>
        Assert.Equal(2m, LeaveDayCalculator.CountDays(new LeaveSpan(D(1, 12), DayPortion.SecondHalf, D(1, 14), DayPortion.FirstHalf)));

    [Fact]
    public void An_off_day_alone_counts_as_zero()
    {
        Assert.Equal(0m, LeaveDayCalculator.CountDays(LeaveSpan.SingleDay(D(1, 16))));
        Assert.Equal(0m, LeaveDayCalculator.CountDays(LeaveSpan.SingleDay(D(1, 17))));
    }

    [Fact]
    public void To_date_before_from_date_is_rejected() =>
        Assert.Throws<DomainException>(() => new LeaveSpan(D(1, 14), DayPortion.FullDay, D(1, 12), DayPortion.FullDay));

    [Fact]
    public void Spans_overlap_only_when_they_share_a_half_day()
    {
        var morning = LeaveSpan.SingleDay(D(1, 12), DayPortion.FirstHalf);
        var afternoon = LeaveSpan.SingleDay(D(1, 12), DayPortion.SecondHalf);
        var fullDay = LeaveSpan.SingleDay(D(1, 12));
        var nextDay = LeaveSpan.SingleDay(D(1, 13));

        Assert.False(morning.Overlaps(afternoon));
        Assert.True(morning.Overlaps(fullDay));
        Assert.True(afternoon.Overlaps(fullDay));
        Assert.False(fullDay.Overlaps(nextDay));
    }
}
