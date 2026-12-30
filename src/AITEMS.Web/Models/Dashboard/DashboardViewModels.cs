using System.Globalization;
using AITEMS.Application.Dashboard;

namespace AITEMS.Web.Models.Dashboard;

public class DashboardViewModel
{
    public DashboardData Data { get; init; } = null!;
    public string Greeting { get; init; } = string.Empty;
    public BarChartModel LeaveChart { get; init; } = null!;
    public BarChartModel PermissionChart { get; init; } = null!;

    public static DashboardViewModel From(DashboardData data, DateTime now, string firstName)
    {
        var whose = data.Scope switch
        {
            DashboardScope.Company => "Whole company",
            DashboardScope.MyTeam => "My team",
            _ => "Mine",
        };
        var year = data.Today.Year;

        return new DashboardViewModel
        {
            Data = data,
            Greeting = $"{(now.Hour < 12 ? "Good morning" : now.Hour < 17 ? "Good afternoon" : "Good evening")}, {firstName}",
            LeaveChart = BarChartModel.Monthly(
                $"Leave taken in {year}", $"{whose} · approved days, by the month the leave starts", $"No approved leave in {year} yet.",
                "Days", year, data.LeaveDaysByMonth, value => $"{value:0.#} {(value is > 0 and <= 1 ? "day" : "days")}", value => value.ToString("0.#", CultureInfo.InvariantCulture)),
            PermissionChart = BarChartModel.Monthly(
                $"Permission time in {year}", $"{whose} · approved hours", $"No approved permissions in {year} yet.",
                "Hours", year, data.PermissionMinutesByMonth.Select(minutes => minutes / 60m).ToList(), Hours, value => $"{value:0.#} h"),
        };
    }

    private static string Hours(decimal hours)
    {
        var minutes = (int)Math.Round(hours * 60);
        return minutes < 60 ? $"{minutes} min" : minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
    }
}

/// <summary>One bar of a chart.</summary>
/// <param name="Percent">Height as a share of the axis maximum, 0 to 100.</param>
public sealed record ChartBar(string Label, string FullLabel, string ValueText, decimal Percent);

/// <summary>A single-series bar chart with one value per month.</summary>
public class BarChartModel
{
    public string Title { get; init; } = string.Empty;
    public string Caption { get; init; } = string.Empty;
    public string EmptyText { get; init; } = string.Empty;
    public string ValueHeading { get; init; } = string.Empty;
    public IReadOnlyList<ChartBar> Bars { get; init; } = [];

    /// <summary>Axis labels from the top of the scale down to zero.</summary>
    public IReadOnlyList<string> Ticks { get; init; } = [];

    public bool IsEmpty { get; init; }

    public static BarChartModel Monthly(string title, string caption, string emptyText, string valueHeading, int year,
        IReadOnlyList<decimal> values, Func<decimal, string> describe, Func<decimal, string> tick)
    {
        // The scale ends on an even whole number so that its middle gridline is a whole number too.
        var top = Math.Max(2, Math.Ceiling(values.Max() / 2) * 2);
        var months = CultureInfo.InvariantCulture.DateTimeFormat;

        return new BarChartModel
        {
            Title = title,
            Caption = caption,
            EmptyText = emptyText,
            ValueHeading = valueHeading,
            IsEmpty = values.All(value => value == 0),
            Ticks = [tick(top), tick(top / 2), tick(0)],
            Bars = values.Select((value, index) => new ChartBar(
                months.GetAbbreviatedMonthName(index + 1), $"{months.GetMonthName(index + 1)} {year}", describe(value), value / top * 100)).ToList(),
        };
    }
}

/// <summary>Words a moment as how long ago it was.</summary>
public static class TimeText
{
    public static string Ago(DateTime at, DateTime now)
    {
        var age = now - at;
        if (age < TimeSpan.FromMinutes(1)) return "Just now";
        if (age < TimeSpan.FromHours(1)) return $"{(int)age.TotalMinutes} min ago";
        if (age < TimeSpan.FromHours(24) && at.Date == now.Date) return $"{(int)age.TotalHours} h ago";
        if (at.Date == now.Date.AddDays(-1)) return $"Yesterday, {at:hh\\:mm tt}";
        return at.ToString("dd MMM yyyy");
    }
}
