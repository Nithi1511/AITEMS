using System.ComponentModel.DataAnnotations;
using AITEMS.Application.Employees;
using AITEMS.Application.Masters;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;

namespace AITEMS.Web.Models.Employees;

public class EmployeeFormModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Enter the employee code.")]
    [StringLength(Employee.CodeMaxLength, ErrorMessage = "Use at most {1} characters.")]
    [Display(Name = "Employee code")]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the first name.")]
    [StringLength(Employee.NameMaxLength, ErrorMessage = "Use at most {1} characters.")]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the last name.")]
    [StringLength(Employee.NameMaxLength, ErrorMessage = "Use at most {1} characters.")]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(Employee.EmailMaxLength, ErrorMessage = "Use at most {1} characters.")]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(@"^\d{10}$", ErrorMessage = "Enter a 10-digit phone number.")]
    [Display(Name = "Phone number")]
    public string? Phone { get; set; }

    [StringLength(Employee.AddressMaxLength, ErrorMessage = "Use at most {1} characters.")]
    public string? Address { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Choose the date of joining.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date of joining")]
    public DateOnly? DateOfJoining { get; set; }

    public Gender? Gender { get; set; }

    [Display(Name = "Marital status")]
    public MaritalStatus? MaritalStatus { get; set; }

    [Required(ErrorMessage = "Choose a department.")]
    [Display(Name = "Department")]
    public Guid? DepartmentId { get; set; }

    [Required(ErrorMessage = "Choose a designation.")]
    [Display(Name = "Designation")]
    public Guid? DesignationId { get; set; }

    [Display(Name = "Reporting manager")]
    public Guid? ManagerId { get; set; }

    [Display(Name = "Admin")]
    public bool IsAdmin { get; set; }

    [Display(Name = "Manager")]
    public bool IsManager { get; set; }

    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;

    // Choices for the dropdowns; filled by the controller, not posted back.
    public IReadOnlyList<LookupItem> Departments { get; set; } = [];
    public IReadOnlyList<LookupItem> Designations { get; set; } = [];
    public IReadOnlyList<LookupItem> Managers { get; set; } = [];

    public static EmployeeFormModel From(EmployeeProfile employee) => new()
    {
        Id = employee.Id,
        EmployeeCode = employee.EmployeeCode,
        FirstName = employee.FirstName,
        LastName = employee.LastName,
        Email = employee.Email,
        Phone = employee.Phone,
        Address = employee.Address,
        DateOfBirth = employee.DateOfBirth,
        DateOfJoining = employee.DateOfJoining,
        Gender = employee.Gender,
        MaritalStatus = employee.MaritalStatus,
        DepartmentId = employee.DepartmentId,
        DesignationId = employee.DesignationId,
        ManagerId = employee.ManagerId,
        IsAdmin = employee.IsAdmin,
        IsManager = employee.IsManager,
        Status = employee.Status,
    };

    public EmployeeDetails ToDetails() => new(
        EmployeeCode, FirstName, LastName, Email, Phone, Address, DateOfBirth, DateOfJoining!.Value, Gender, MaritalStatus,
        DepartmentId!.Value, DesignationId!.Value, ManagerId, IsAdmin, IsManager, Status);
}

public class ProfileViewModel
{
    public EmployeeProfile Employee { get; set; } = null!;
    public int? Age { get; set; }

    [RegularExpression(@"^\d{10}$", ErrorMessage = "Enter a 10-digit phone number.")]
    [Display(Name = "Phone number")]
    public string? Phone { get; set; }

    [StringLength(AITEMS.Domain.Entities.Employee.AddressMaxLength, ErrorMessage = "Use at most {1} characters.")]
    public string? Address { get; set; }
}
