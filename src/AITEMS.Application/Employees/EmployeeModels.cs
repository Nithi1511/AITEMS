using AITEMS.Domain.Enums;

namespace AITEMS.Application.Employees;

/// <summary>One row of the employee list.</summary>
public sealed record EmployeeListItem(
    Guid Id, string EmployeeCode, string FullName, string Email, string? Phone, string DepartmentName, string DesignationName,
    string? ManagerName, bool IsAdmin, bool IsManager, EmployeeStatus Status, string? PhotoPath);

/// <summary>Everything about one employee, for the view popup, the edit form and the profile page.</summary>
public sealed record EmployeeProfile(
    Guid Id, string EmployeeCode, string FirstName, string LastName, string Email, string? Phone, string? Address,
    DateOnly? DateOfBirth, DateOnly DateOfJoining, Gender? Gender, MaritalStatus? MaritalStatus,
    Guid DepartmentId, string DepartmentName, Guid DesignationId, string DesignationName,
    Guid? ManagerId, string? ManagerName, bool IsAdmin, bool IsManager, EmployeeStatus Status, string? PhotoPath)
{
    public string FullName => $"{FirstName} {LastName}".Trim();

    /// <summary>Age in whole years on the given day, when the date of birth is known.</summary>
    public int? AgeOn(DateOnly today) =>
        DateOfBirth is { } dob ? today.Year - dob.Year - (today < dob.AddYears(today.Year - dob.Year) ? 1 : 0) : null;
}
