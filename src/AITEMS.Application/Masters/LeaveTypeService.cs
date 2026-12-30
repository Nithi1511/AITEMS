using AITEMS.Application.Abstractions;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Application.Masters;

public class LeaveTypeService(IAppDbContext db) : ILeaveTypeService
{
    public async Task<IReadOnlyList<LeaveTypeItem>> ListAsync(CancellationToken cancellationToken = default) =>
        await Project(db.LeaveTypes.OrderBy(t => t.Name)).ToListAsync(cancellationToken);

    public async Task<LeaveTypeItem> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        await Project(db.LeaveTypes.Where(t => t.Id == id)).FirstOrDefaultAsync(cancellationToken) ?? throw new NotFoundException("The leave type");

    public async Task<Guid> CreateAsync(string name, int daysAllowed, LeavePeriod period, CancellationToken cancellationToken = default)
    {
        var leaveType = new LeaveType(name, daysAllowed, period);
        await EnsureNameIsFreeAsync(leaveType.Name, null, cancellationToken);
        db.LeaveTypes.Add(leaveType);
        await db.SaveChangesAsync(cancellationToken);
        return leaveType.Id;
    }

    public async Task UpdateAsync(Guid id, string name, int daysAllowed, LeavePeriod period, CancellationToken cancellationToken = default)
    {
        var leaveType = await FindAsync(id, cancellationToken);
        leaveType.Update(name, daysAllowed, period);
        await EnsureNameIsFreeAsync(leaveType.Name, id, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var leaveType = await FindAsync(id, cancellationToken);
        if (await db.LeaveRequests.AnyAsync(r => r.LeaveTypeId == id, cancellationToken))
            throw new DomainException("This leave type is used by leave requests, so it cannot be deleted.");

        leaveType.MarkDeleted();
        await db.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<LeaveTypeItem> Project(IQueryable<LeaveType> leaveTypes) =>
        leaveTypes.AsNoTracking().Select(t => new LeaveTypeItem(t.Id, t.Name, t.DaysAllowed, t.Period));

    private async Task<LeaveType> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.LeaveTypes.FirstOrDefaultAsync(t => t.Id == id, cancellationToken) ?? throw new NotFoundException("The leave type");

    private async Task EnsureNameIsFreeAsync(string name, Guid? exceptId, CancellationToken cancellationToken)
    {
        var lower = name.ToLower();
        if (await db.LeaveTypes.AnyAsync(t => t.Id != exceptId && t.Name.ToLower() == lower, cancellationToken))
            throw new DomainException($"A leave type named \"{name}\" already exists.");
    }
}
