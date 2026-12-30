using System.ComponentModel.DataAnnotations;
using AITEMS.Application.Masters;
using AITEMS.Application.Permissions;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;

namespace AITEMS.Web.Models.Permissions;

/// <summary>The permission form. Used by an employee for themselves and by an admin for anyone.</summary>
public class PermissionFormModel
{
    public Guid? Id { get; set; }

    /// <summary>True on the admin's Permission Entry screen, where the employee is chosen.</summary>
    public bool ForEmployee { get; set; }

    [Display(Name = "Employee")]
    public Guid? EmployeeId { get; set; }

    /// <summary>Shown instead of the dropdown when an existing permission is edited.</summary>
    public string? EmployeeName { get; set; }

    [Required(ErrorMessage = "Choose the date.")]
    [DataType(DataType.Date)]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Choose the start time.")]
    [DataType(DataType.Time)]
    [Display(Name = "From")]
    public TimeOnly? FromTime { get; set; }

    [Required(ErrorMessage = "Choose the end time.")]
    [DataType(DataType.Time)]
    [Display(Name = "To")]
    public TimeOnly? ToTime { get; set; }

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(RequestBase.ReasonMaxLength, ErrorMessage = "Use at most {1} characters.")]
    public string? Reason { get; set; }

    // Filled by the controller, not posted back.
    public IReadOnlyList<LookupItem> Employees { get; set; } = [];

    /// <summary>The earliest date the date picker offers; null when any date is allowed.</summary>
    public DateOnly? MinDate { get; set; }

    public static PermissionFormModel From(PermissionItem item) => new()
    {
        Id = item.Id,
        EmployeeId = item.EmployeeId,
        EmployeeName = $"{item.EmployeeName} ({item.EmployeeCode})",
        Date = item.Date,
        FromTime = item.From,
        ToTime = item.To,
        Reason = item.Reason,
    };

    public PermissionInput ToInput() => new(Date!.Value, FromTime!.Value, ToTime!.Value, Reason);
}

public class MyPermissionsViewModel
{
    public PermissionUsage Usage { get; init; } = null!;
    public IReadOnlyList<PermissionItem> Requests { get; init; } = [];
    public DateTime Now { get; init; }
}

public class PermissionApprovalsViewModel
{
    public IReadOnlyList<PermissionItem> Requests { get; init; } = [];
    public RequestStatus? Status { get; init; }
    public bool IsAdmin { get; init; }
}

/// <summary>How permission values are worded on screen.</summary>
public static class PermissionText
{
    public static string Duration(int minutes) =>
        minutes < 60 ? $"{minutes} min" : minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";

    public static string Time(PermissionItem item) => $"{item.From:hh\\:mm tt} – {item.To:hh\\:mm tt}";

    public static string When(PermissionItem item) => $"{item.Date:dd MMM yyyy}, {Time(item)}";
}
