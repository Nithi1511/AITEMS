using AITEMS.Domain.Enums;

namespace AITEMS.Domain.Entities;

/// <summary>The editable facts about an employee, passed as one value when creating or updating.</summary>
public sealed record EmployeeDetails(
    string EmployeeCode,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? Address,
    DateOnly? DateOfBirth,
    DateOnly DateOfJoining,
    Gender? Gender,
    MaritalStatus? MaritalStatus,
    Guid DepartmentId,
    Guid DesignationId,
    Guid? ManagerId,
    bool IsAdmin,
    bool IsManager,
    EmployeeStatus Status);
