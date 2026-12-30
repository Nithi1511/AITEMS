using AITEMS.Domain.Enums;

namespace AITEMS.Application.Masters;

public sealed record DepartmentItem(Guid Id, string Name, int DesignationCount, int EmployeeCount);

public sealed record DesignationItem(Guid Id, string Name, Guid DepartmentId, string DepartmentName, int EmployeeCount);

public sealed record LeaveTypeItem(Guid Id, string Name, int DaysAllowed, LeavePeriod Period);

/// <summary>An id and name pair for filling dropdowns.</summary>
public sealed record LookupItem(Guid Id, string Name);
