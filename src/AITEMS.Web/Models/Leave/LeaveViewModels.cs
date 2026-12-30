using System.ComponentModel.DataAnnotations;
using AITEMS.Application.Leave;
using AITEMS.Application.Masters;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;

namespace AITEMS.Web.Models.Leave;

/// <summary>The apply / edit leave form. Used by an employee for themselves and by an admin for anyone.</summary>
public class LeaveFormModel : IValidatableObject
{
    public Guid? Id { get; set; }

    /// <summary>True on the admin's Leave Entry screen, where the employee is chosen.</summary>
    public bool ForEmployee { get; set; }

    [Display(Name = "Employee")]
    public Guid? EmployeeId { get; set; }

    /// <summary>Shown instead of the dropdown when an existing leave is edited.</summary>
    public string? EmployeeName { get; set; }

    [Required(ErrorMessage = "Choose a leave type.")]
    [Display(Name = "Leave type")]
    public Guid? LeaveTypeId { get; set; }

    [Required(ErrorMessage = "Choose the from date.")]
    [DataType(DataType.Date)]
    [Display(Name = "From date")]
    public DateOnly? FromDate { get; set; }

    [Display(Name = "From day")]
    public DayPortion FromPortion { get; set; } = DayPortion.FullDay;

    /// <summary>False for a single day, where the form shows no "to" fields; true for a range of days.</summary>
    public bool MultipleDays { get; set; }

    /// <summary>Only used when <see cref="MultipleDays"/> is on.</summary>
    [DataType(DataType.Date)]
    [Display(Name = "To date")]
    public DateOnly? ToDate { get; set; }

    [Display(Name = "To day")]
    public DayPortion ToPortion { get; set; } = DayPortion.FullDay;

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(RequestBase.ReasonMaxLength, ErrorMessage = "Use at most {1} characters.")]
    public string? Reason { get; set; }

    // Filled by the controller, not posted back.
    public IReadOnlyList<LookupItem> LeaveTypes { get; set; } = [];
    public IReadOnlyList<LookupItem> Employees { get; set; } = [];

    /// <summary>The earliest date the date pickers offer; null when any date is allowed.</summary>
    public DateOnly? MinDate { get; set; }

    public static LeaveFormModel From(LeaveItem item) => new()
    {
        Id = item.Id,
        EmployeeId = item.EmployeeId,
        EmployeeName = $"{item.EmployeeName} ({item.EmployeeCode})",
        LeaveTypeId = item.LeaveTypeId,
        FromDate = item.From,
        FromPortion = item.FromPortion,
        MultipleDays = item.From != item.To,
        ToDate = item.To,
        ToPortion = item.ToPortion,
        Reason = item.Reason,
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MultipleDays && ToDate is null) yield return new ValidationResult("Choose the to date.", [nameof(ToDate)]);
    }

    /// <summary>A single day ends on the day, and with the day type, it starts with.</summary>
    public LeaveInput ToInput() => MultipleDays
        ? new(LeaveTypeId!.Value, FromDate!.Value, FromPortion, ToDate!.Value, ToPortion, Reason)
        : new(LeaveTypeId!.Value, FromDate!.Value, FromPortion, FromDate.Value, FromPortion, Reason);
}

public class MyLeaveViewModel
{
    public IReadOnlyList<LeaveBalance> Balances { get; init; } = [];
    public IReadOnlyList<LeaveItem> Requests { get; init; } = [];
    public DateOnly Today { get; init; }
}

public class LeaveApprovalsViewModel
{
    public IReadOnlyList<LeaveItem> Requests { get; init; } = [];
    public RequestStatus? Status { get; init; }
    public bool IsAdmin { get; init; }
}

/// <summary>How leave values are worded on screen.</summary>
public static class LeaveText
{
    public static string Days(decimal days) => $"{days:0.#} {(days <= 1 ? "day" : "days")}";

    public static string Portion(DayPortion portion) => portion switch
    {
        DayPortion.FirstHalf => "First half",
        DayPortion.SecondHalf => "Second half",
        _ => "Full day",
    };

    public static string Dates(LeaveItem item)
    {
        static string Day(DateOnly date, DayPortion portion) =>
            portion == DayPortion.FullDay ? $"{date:dd MMM yyyy}" : $"{date:dd MMM yyyy} ({Portion(portion).ToLowerInvariant()})";

        return item.From == item.To ? Day(item.From, item.FromPortion) : $"{Day(item.From, item.FromPortion)} – {Day(item.To, item.ToPortion)}";
    }
}
