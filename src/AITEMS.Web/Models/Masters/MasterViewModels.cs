using System.ComponentModel.DataAnnotations;
using AITEMS.Application.Masters;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;

namespace AITEMS.Web.Models.Masters;

public class DepartmentFormModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Enter the department name.")]
    [StringLength(Department.NameMaxLength, ErrorMessage = "Use at most {1} characters.")]
    [Display(Name = "Department name")]
    public string Name { get; set; } = string.Empty;
}

public class DesignationFormModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Choose a department.")]
    [Display(Name = "Department")]
    public Guid? DepartmentId { get; set; }

    [Required(ErrorMessage = "Enter the designation name.")]
    [StringLength(Designation.NameMaxLength, ErrorMessage = "Use at most {1} characters.")]
    [Display(Name = "Designation name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Choices for the department dropdown; filled by the controller, not posted back.</summary>
    public IReadOnlyList<LookupItem> Departments { get; set; } = [];
}

public class LeaveTypeFormModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Enter the leave type name.")]
    [StringLength(LeaveType.NameMaxLength, ErrorMessage = "Use at most {1} characters.")]
    [Display(Name = "Leave type name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the number of days.")]
    [Range(0, 366, ErrorMessage = "Enter a number from {1} to {2}.")]
    [Display(Name = "Number of days")]
    public int? DaysAllowed { get; set; }

    [Required(ErrorMessage = "Choose how often the days renew.")]
    [Display(Name = "Effective period")]
    public LeavePeriod? Period { get; set; }
}
