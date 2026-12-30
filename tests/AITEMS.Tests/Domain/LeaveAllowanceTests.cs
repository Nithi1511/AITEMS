using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Domain.Services;

namespace AITEMS.Tests.Domain;

public class LeaveAllowanceTests
{
    private static readonly LeaveType Yearly = new("Casual Leave", 12, LeavePeriod.Yearly);
    private static readonly LeaveType Monthly = new("Sick Leave", 1, LeavePeriod.Monthly);

    [Fact]
    public void A_yearly_type_gives_the_full_days_to_someone_who_joined_in_an_earlier_year() =>
        Assert.Equal(12, LeaveAllowance.For(Yearly, new DateOnly(2025, 8, 1), new DateOnly(2027, 3, 10)));

    [Theory]
    [InlineData(1, 12)]
    [InlineData(7, 6)]
    [InlineData(12, 1)]
    public void A_yearly_type_is_prorated_from_the_month_of_joining(int joiningMonth, decimal expected) =>
        Assert.Equal(expected, LeaveAllowance.For(Yearly, new DateOnly(2027, joiningMonth, 15), new DateOnly(2027, 12, 1)));

    [Fact]
    public void Proration_rounds_down_to_a_half_day() =>
        Assert.Equal(7.5m, LeaveAllowance.For(new LeaveType("Casual Leave", 10, LeavePeriod.Yearly), new DateOnly(2027, 4, 1), new DateOnly(2027, 6, 1)));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(12, 12)]
    public void A_monthly_type_builds_up_month_by_month(int month, decimal expected) =>
        Assert.Equal(expected, LeaveAllowance.For(Monthly, new DateOnly(2025, 1, 1), new DateOnly(2027, month, 20)));

    [Fact]
    public void A_monthly_type_starts_counting_from_the_month_of_joining() =>
        Assert.Equal(2, LeaveAllowance.For(Monthly, new DateOnly(2027, 5, 10), new DateOnly(2027, 6, 1)));

    [Fact]
    public void Nothing_is_due_before_the_year_of_joining() =>
        Assert.Equal(0, LeaveAllowance.For(Yearly, new DateOnly(2028, 1, 1), new DateOnly(2027, 6, 1)));

    [Fact]
    public void A_type_with_zero_days_has_no_limit() =>
        Assert.Null(LeaveAllowance.For(new LeaveType("Loss of Pay", 0, LeavePeriod.Yearly), new DateOnly(2025, 1, 1), new DateOnly(2027, 6, 1)));
}
