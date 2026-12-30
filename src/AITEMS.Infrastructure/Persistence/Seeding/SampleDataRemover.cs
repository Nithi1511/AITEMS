using AITEMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AITEMS.Infrastructure.Persistence.Seeding;

/// <summary>
/// The "off" half of the "Seed:SampleData:Enabled" switch: removes the sample company created by
/// <see cref="SampleDataSeeder"/>. It only ever touches the sample people (matched by employee code AND email),
/// what belongs to them, and sample departments, designations and leave types that nothing else uses.
/// When there are no sample people it does nothing at all, so a real company's records are never at risk.
/// </summary>
public class SampleDataRemover(AppDbContext db, IOptions<SampleDataOptions> options, ILogger<SampleDataRemover> logger)
{
    /// <returns>How many sample employees were removed.</returns>
    public async Task<int> RemoveAsync(CancellationToken cancellationToken = default)
    {
        if (options.Value.Enabled) return 0;

        var ids = await SamplePeopleIdsAsync(cancellationToken);
        if (ids.Count == 0) return 0;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await RemoveRequestsAndNotificationsAsync(ids, cancellationToken);
        await RemovePeopleAsync(ids, cancellationToken);
        await RemoveUnusedMastersAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Seed:SampleData:Enabled is false, so the sample data was removed ({Employees} sample employees).", ids.Count);
        return ids.Count;
    }

    private async Task<List<Guid>> SamplePeopleIdsAsync(CancellationToken cancellationToken)
    {
        var codes = SampleData.People.Select(p => p.Code).ToList();
        var candidates = await db.Employees.IgnoreQueryFilters().AsNoTracking()
            .Where(e => codes.Contains(e.EmployeeCode))
            .Select(e => new { e.Id, e.EmployeeCode, e.Email })
            .ToListAsync(cancellationToken);

        // The email must match too, so a real employee who happens to have the code EMP101 is left alone.
        return candidates
            .Where(c => SampleData.People.Any(p => p.Code == c.EmployeeCode && string.Equals(p.Email, c.Email, StringComparison.OrdinalIgnoreCase)))
            .Select(c => c.Id)
            .ToList();
    }

    private async Task RemoveRequestsAndNotificationsAsync(List<Guid> ids, CancellationToken cancellationToken)
    {
        var leave = db.LeaveRequests.IgnoreQueryFilters().Where(r => ids.Contains(r.EmployeeId));
        var permissions = db.PermissionRequests.IgnoreQueryFilters().Where(r => ids.Contains(r.EmployeeId));
        var requestIds = await leave.Select(r => r.Id).Concat(permissions.Select(r => r.Id)).ToListAsync(cancellationToken);

        await db.Notifications.IgnoreQueryFilters()
            .Where(n => ids.Contains(n.RecipientId) || (n.SenderId != null && ids.Contains(n.SenderId.Value)) || requestIds.Contains(n.RequestId))
            .ExecuteDeleteAsync(cancellationToken);
        await leave.ExecuteDeleteAsync(cancellationToken);
        await permissions.ExecuteDeleteAsync(cancellationToken);
    }

    private async Task RemovePeopleAsync(List<Guid> ids, CancellationToken cancellationToken)
    {
        await db.UserAccounts.IgnoreQueryFilters().Where(a => ids.Contains(a.EmployeeId)).ExecuteDeleteAsync(cancellationToken);

        // Anyone reporting to a sample manager (including your own employees) is left without a manager, so the admins approve for them.
        await db.Employees.IgnoreQueryFilters().Where(e => e.ManagerId != null && ids.Contains(e.ManagerId.Value))
            .ExecuteUpdateAsync(update => update.SetProperty(e => e.ManagerId, (Guid?)null), cancellationToken);
        await db.Employees.IgnoreQueryFilters().Where(e => ids.Contains(e.Id)).ExecuteDeleteAsync(cancellationToken);
    }

    private async Task RemoveUnusedMastersAsync(CancellationToken cancellationToken)
    {
        var departmentNames = SampleData.Departments.Select(d => d.Name).ToList();
        var designationNames = SampleData.Departments.SelectMany(d => d.Designations).ToList();
        var leaveTypeNames = SampleData.LeaveTypes.Select(t => t.Name).ToList();
        IQueryable<Employee> employees = db.Employees.IgnoreQueryFilters();

        await db.Designations.IgnoreQueryFilters()
            .Where(d => designationNames.Contains(d.Name) && !employees.Any(e => e.DesignationId == d.Id))
            .Where(d => db.Departments.IgnoreQueryFilters().Any(dep => dep.Id == d.DepartmentId && departmentNames.Contains(dep.Name)))
            .ExecuteDeleteAsync(cancellationToken);
        await db.Departments.IgnoreQueryFilters()
            .Where(d => departmentNames.Contains(d.Name) && !employees.Any(e => e.DepartmentId == d.Id))
            .Where(d => !db.Designations.IgnoreQueryFilters().Any(des => des.DepartmentId == d.Id))
            .ExecuteDeleteAsync(cancellationToken);
        await db.LeaveTypes.IgnoreQueryFilters()
            .Where(t => leaveTypeNames.Contains(t.Name) && !db.LeaveRequests.IgnoreQueryFilters().Any(r => r.LeaveTypeId == t.Id))
            .ExecuteDeleteAsync(cancellationToken);
    }
}
