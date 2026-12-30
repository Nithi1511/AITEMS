using AITEMS.Domain.Services;

namespace AITEMS.Tests.Domain;

public class WorkCalendarTests
{
    [Theory]
    [InlineData(2027, 1, 9, true)]   // the anchor: a working Saturday
    [InlineData(2027, 1, 16, false)]
    [InlineData(2027, 1, 23, true)]
    [InlineData(2027, 1, 30, false)]
    [InlineData(2027, 2, 6, true)]
    [InlineData(2027, 1, 2, false)]  // the pattern also runs backwards from the anchor
    [InlineData(2026, 12, 26, true)]
    public void Saturdays_alternate_from_9_January_2027(int y, int m, int d, bool working) =>
        Assert.Equal(working, WorkCalendar.IsWorkingDay(new DateOnly(y, m, d)));

    [Fact]
    public void Sundays_are_never_working_days() =>
        Assert.All(Enumerable.Range(0, 60).Select(i => new DateOnly(2027, 1, 3).AddDays(i * 7)),
            sunday => Assert.False(WorkCalendar.IsWorkingDay(sunday)));

    [Fact]
    public void Weekdays_are_working_days() =>
        Assert.All(Enumerable.Range(0, 5).Select(i => new DateOnly(2027, 1, 11).AddDays(i)),
            day => Assert.True(WorkCalendar.IsWorkingDay(day)));
}
