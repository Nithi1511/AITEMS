using AITEMS.Application.Leave;
using AITEMS.Application.Permissions;
using AITEMS.Web.Models.Leave;
using AITEMS.Web.Models.Permissions;

namespace AITEMS.Web.Services.Export;

/// <summary>Turns leave and permission lists into tables for export. They carry more columns than the screen has room for.</summary>
public static class RequestExports
{
    /// <param name="withEmployee">False for "my own" lists, where every row is the same person.</param>
    public static ExportTable Leave(string title, string subtitle, IEnumerable<LeaveItem> items, bool withEmployee = true)
    {
        var columns = new List<ExportColumn>();
        if (withEmployee) columns.AddRange([new("Code", 0.8), new("Employee", 1.5)]);
        columns.AddRange([new("Leave type", 1.1), new("From", 1.3), new("To", 1.3), new("Days", 0.6, AlignRight: true),
            new("Reason", 2.2), new("Status", 0.9), new("Decided by", 1.3), new("Decline reason", 1.8), new("Applied on", 1)]);

        var rows = items.Select(item =>
        {
            var cells = new List<object?>();
            if (withEmployee) cells.AddRange([item.EmployeeCode, item.EmployeeName]);
            cells.AddRange([item.LeaveTypeName, Day(item.From, item.FromPortion), Day(item.To, item.ToPortion), item.NumberOfDays,
                item.Reason, item.Status.ToString(), DecidedBy(item.DecidedByName, item.EnteredByAdmin), item.DeclineReason,
                item.AppliedAt.ToString("dd MMM yyyy")]);
            return cells.ToArray();
        }).ToList();

        return new ExportTable(title, subtitle, columns, rows);

        static string Day(DateOnly date, Domain.Enums.DayPortion portion) =>
            portion == Domain.Enums.DayPortion.FullDay ? $"{date:dd MMM yyyy}" : $"{date:dd MMM yyyy} ({LeaveText.Portion(portion).ToLowerInvariant()})";
    }

    /// <summary>The leave that has at least one day inside the dates; a missing date leaves that side open.</summary>
    public static IEnumerable<LeaveItem> Between(this IEnumerable<LeaveItem> items, DateOnly? from, DateOnly? to) =>
        items.Where(item => (from is null || item.To >= from) && (to is null || item.From <= to));

    /// <summary>The permissions on a day inside the dates; a missing date leaves that side open.</summary>
    public static IEnumerable<PermissionItem> Between(this IEnumerable<PermissionItem> items, DateOnly? from, DateOnly? to) =>
        items.Where(item => (from is null || item.Date >= from) && (to is null || item.Date <= to));

    /// <summary>The chosen dates in words, to add to what the file says it holds; empty when no date was chosen.</summary>
    public static string DatesText(DateOnly? from, DateOnly? to) => (from, to) switch
    {
        (null, null) => string.Empty,
        ({ } first, null) => $" · from {first:dd MMM yyyy}",
        (null, { } last) => $" · up to {last:dd MMM yyyy}",
        ({ } first, { } last) => $" · {first:dd MMM yyyy} to {last:dd MMM yyyy}",
    };

    /// <summary>Who decided the request, noting when an admin entered it for the employee instead of the employee applying.</summary>
    private static string? DecidedBy(string? name, bool enteredByAdmin) =>
        !enteredByAdmin ? name : string.IsNullOrEmpty(name) ? "Entered by admin" : $"{name} (entered by admin)";

    /// <param name="withEmployee">False for "my own" lists, where every row is the same person.</param>
    public static ExportTable Permissions(string title, string subtitle, IEnumerable<PermissionItem> items, bool withEmployee = true)
    {
        var columns = new List<ExportColumn>();
        if (withEmployee) columns.AddRange([new("Code", 0.8), new("Employee", 1.5)]);
        columns.AddRange([new("Date", 1), new("From", 0.8), new("To", 0.8), new("Duration", 0.9),
            new("Reason", 2.2), new("Status", 0.9), new("Decided by", 1.3), new("Decline reason", 1.8), new("Asked on", 1)]);

        var rows = items.Select(item =>
        {
            var cells = new List<object?>();
            if (withEmployee) cells.AddRange([item.EmployeeCode, item.EmployeeName]);
            cells.AddRange([item.Date.ToString("dd MMM yyyy"), item.From.ToString("hh\\:mm tt"), item.To.ToString("hh\\:mm tt"),
                PermissionText.Duration(item.DurationMinutes), item.Reason, item.Status.ToString(),
                DecidedBy(item.DecidedByName, item.EnteredByAdmin), item.DeclineReason, item.AppliedAt.ToString("dd MMM yyyy")]);
            return cells.ToArray();
        }).ToList();

        return new ExportTable(title, subtitle, columns, rows);
    }
}
