using AITEMS.Application.Abstractions;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Application.Masters;

public class DesignationService(IAppDbContext db) : IDesignationService
{
    public async Task<IReadOnlyList<DesignationItem>> ListAsync(CancellationToken cancellationToken = default) =>
        await Project(db.Designations.OrderBy(d => d.Department!.Name).ThenBy(d => d.Name)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupItem>> LookupByDepartmentAsync(Guid departmentId, CancellationToken cancellationToken = default) =>
        await db.Designations.AsNoTracking().Where(d => d.DepartmentId == departmentId).OrderBy(d => d.Name)
            .Select(d => new LookupItem(d.Id, d.Name)).ToListAsync(cancellationToken);

    public async Task<DesignationItem> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        await Project(db.Designations.Where(d => d.Id == id)).FirstOrDefaultAsync(cancellationToken) ?? throw new NotFoundException("The designation");

    public async Task<Guid> CreateAsync(string name, Guid departmentId, CancellationToken cancellationToken = default)
    {
        var designation = new Designation(name, departmentId);
        await EnsureValidAsync(designation, cancellationToken);
        db.Designations.Add(designation);
        await db.SaveChangesAsync(cancellationToken);
        return designation.Id;
    }

    public async Task UpdateAsync(Guid id, string name, Guid departmentId, CancellationToken cancellationToken = default)
    {
        var designation = await FindAsync(id, cancellationToken);
        if (designation.DepartmentId != departmentId && await db.Employees.AnyAsync(e => e.DesignationId == id, cancellationToken))
            throw new DomainException("This designation has employees, so it cannot be moved to another department.");

        designation.Update(name, departmentId);
        await EnsureValidAsync(designation, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var designation = await FindAsync(id, cancellationToken);
        if (await db.Employees.AnyAsync(e => e.DesignationId == id, cancellationToken))
            throw new DomainException("This designation still has employees. Give them another designation first.");

        designation.MarkDeleted();
        await db.SaveChangesAsync(cancellationToken);
    }

    // Sorting and filtering are applied to the table before this, so they can run in the database.
    private IQueryable<DesignationItem> Project(IQueryable<Designation> designations) =>
        designations.AsNoTracking().Select(d => new DesignationItem(
            d.Id,
            d.Name,
            d.DepartmentId,
            d.Department!.Name,
            db.Employees.Count(e => e.DesignationId == d.Id)));

    private async Task<Designation> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Designations.FirstOrDefaultAsync(d => d.Id == id, cancellationToken) ?? throw new NotFoundException("The designation");

    private async Task EnsureValidAsync(Designation designation, CancellationToken cancellationToken)
    {
        if (!await db.Departments.AnyAsync(d => d.Id == designation.DepartmentId, cancellationToken))
            throw new DomainException("The selected department does not exist.");

        var lower = designation.Name.ToLower();
        var taken = await db.Designations.AnyAsync(
            d => d.Id != designation.Id && d.DepartmentId == designation.DepartmentId && d.Name.ToLower() == lower, cancellationToken);
        if (taken) throw new DomainException($"This department already has a designation named \"{designation.Name}\".");
    }
}
