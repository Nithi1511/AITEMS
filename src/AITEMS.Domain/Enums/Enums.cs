namespace AITEMS.Domain.Enums;

public enum EmployeeStatus { Active = 1, Inactive = 2 }

public enum Gender { Male = 1, Female = 2, Other = 3 }

public enum MaritalStatus { Single = 1, Married = 2 }

/// <summary>Life cycle shared by leave and permission requests.</summary>
public enum RequestStatus { Pending = 1, Approved = 2, Declined = 3, Cancelled = 4 }

/// <summary>Which part of a day a leave covers on its first or last date.</summary>
public enum DayPortion { FullDay = 1, FirstHalf = 2, SecondHalf = 3 }

/// <summary>How often a leave type's allowance renews.</summary>
public enum LeavePeriod { Yearly = 1, Monthly = 2 }

public enum NotificationKind { LeaveRequest = 1, PermissionRequest = 2 }
