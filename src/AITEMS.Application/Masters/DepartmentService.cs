using AITEMS.Application.Abstractions;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Application.Masters;

public class DepartmentService(IAppDbContext db) : IDepartmentService
{
    public async Task<IReadOnlyList<DepartmentItem>> ListAsync(CancellationToken cancellationToken = default) =>
        await Project(db.Departments.OrderBy(d => d.Name)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupItem>> LookupAsync(CancellationToken cancellationToken = default) =>
        await db.Departments.AsNoTracking().OrderBy(d => d.Name).Select(d => new LookupItem(d.Id, d.Name)).ToListAsync(cancellationToken);

    public async Task<DepartmentItem> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        await Project(db.Departments.Where(d => d.Id == id)).FirstOrDefaultAsync(cancellationToken) ?? throw new NotFoundException("The department");

    public async Task<Guid> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        var department = new Department(name);
        await EnsureNameIsFreeAsync(department.Name, null, cancellationToken);
        db.Departments.Add(department);
        await db.SaveChangesAsync(cancellationToken);
        return department.Id;
    }

    public async Task UpdateAsync(Guid id, string name, CancellationToken cancellationToken = default)
    {
        var department = await FindAsync(id, cancellationToken);
        department.Rename(name);
        await EnsureNameIsFreeAsync(department.Name, id, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var department = await FindAsync(id, cancellationToken);
        if (await db.Designations.AnyAsync(d => d.DepartmentId == id, cancellationToken))
            throw new DomainException("This department still has designations. Delete or move them first.");
        if (await db.Employees.AnyAsync(e => e.DepartmentId == id, cancellationToken))
            throw new DomainException("This department still has employees. Move them to another department first.");

        department.MarkDeleted();
        await db.SaveChangesAsync(cancellationToken);
    }

    // Sorting and filtering are applied to the table before this, so they can run in the database.
    private IQueryable<DepartmentItem> Project(IQueryable<Department> departments) =>
        departments.AsNoTracking().Select(d => new DepartmentItem(
            d.Id,
            d.Name,
            db.Designations.Count(x => x.DepartmentId == d.Id),
            db.Employees.Count(e => e.DepartmentId == d.Id)));

    private async Task<Department> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken) ?? throw new NotFoundException("The department");

    private async Task EnsureNameIsFreeAsync(string name, Guid? exceptId, CancellationToken cancellationToken)
    {
        var lower = name.ToLower();
        if (await db.Departments.AnyAsync(d => d.Id != exceptId && d.Name.ToLower() == lower, cancellationToken))
            throw new DomainException($"A department named \"{name}\" already exists.");
    }
}
