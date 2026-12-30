using AITEMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Application.Abstractions;

/// <summary>The data store as the application layer sees it. Implemented by the infrastructure layer.</summary>
public interface IAppDbContext
{
    DbSet<Department> Departments { get; }
    DbSet<Designation> Designations { get; }
    DbSet<LeaveType> LeaveTypes { get; }
    DbSet<Employee> Employees { get; }
    DbSet<UserAccount> UserAccounts { get; }
    DbSet<PasswordResetCode> PasswordResetCodes { get; }
    DbSet<LeaveRequest> LeaveRequests { get; }
    DbSet<PermissionRequest> PermissionRequests { get; }
    DbSet<Notification> Notifications { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
