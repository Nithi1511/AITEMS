using AITEMS.Application.Abstractions;
using AITEMS.Application.Emails;
using AITEMS.Application.Masters;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Application.Employees;

public class EmployeeService(
    IAppDbContext db,
    ICurrentUser currentUser,
    IPasswordHasher hasher,
    ISecretGenerator secrets,
    IEmailSender emailSender) : IEmployeeService
{
    public async Task<IReadOnlyList<EmployeeListItem>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Employees.AsNoTracking()
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
            .Select(e => new EmployeeListItem(
                e.Id, e.EmployeeCode, e.FirstName + " " + e.LastName, e.Email, e.Phone,
                e.Department!.Name, e.Designation!.Name,
                e.Manager != null ? e.Manager.FirstName + " " + e.Manager.LastName : null,
                e.IsAdmin, e.IsManager, e.Status, e.PhotoPath))
            .ToListAsync(cancellationToken);

    public async Task<EmployeeProfile> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.Employees.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EmployeeProfile(
                e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone, e.Address,
                e.DateOfBirth, e.DateOfJoining, e.Gender, e.MaritalStatus,
                e.DepartmentId, e.Department!.Name, e.DesignationId, e.Designation!.Name,
                e.ManagerId, e.Manager != null ? e.Manager.FirstName + " " + e.Manager.LastName : null,
                e.IsAdmin, e.IsManager, e.Status, e.PhotoPath))
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("The employee");

    public async Task<IReadOnlyList<LookupItem>> ManagerLookupAsync(Guid? exceptEmployeeId, CancellationToken cancellationToken = default) =>
        await db.Employees.AsNoTracking()
            .Where(e => e.IsManager && e.Status == EmployeeStatus.Active && e.Id != exceptEmployeeId)
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
            .Select(e => new LookupItem(e.Id, e.FirstName + " " + e.LastName + " (" + e.EmployeeCode + ")"))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupItem>> ActiveLookupAsync(CancellationToken cancellationToken = default) =>
        await db.Employees.AsNoTracking()
            .Where(e => e.Status == EmployeeStatus.Active)
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
            .Select(e => new LookupItem(e.Id, e.FirstName + " " + e.LastName + " (" + e.EmployeeCode + ")"))
            .ToListAsync(cancellationToken);

    public async Task<Guid> CreateAsync(EmployeeDetails details, string signInUrl, CancellationToken cancellationToken = default)
    {
        var employee = new Employee(details);
        await EnsureValidAsync(employee, cancellationToken);

        var temporaryPassword = secrets.Password();
        var account = new UserAccount(employee.Id, employee.Email, hasher.Hash(temporaryPassword));
        db.Employees.Add(employee);
        db.UserAccounts.Add(account);
        await db.SaveChangesAsync(cancellationToken);

        // Sent after the save; a mail problem is logged by the sender and does not undo the employee.
        await emailSender.SendAsync(
            PasswordEmails.Welcome(employee.Email, employee.FirstName, account.UserName, temporaryPassword, signInUrl),
            cancellationToken);
        return employee.Id;
    }

    public async Task UpdateAsync(Guid id, EmployeeDetails details, CancellationToken cancellationToken = default)
    {
        var employee = await FindAsync(id, cancellationToken);
        if (id == currentUser.EmployeeId)
        {
            if (!details.IsAdmin) throw new DomainException("You cannot remove your own admin access.");
            if (details.Status != EmployeeStatus.Active) throw new DomainException("You cannot make your own account inactive.");
        }

        employee.Update(details);
        await EnsureValidAsync(employee, cancellationToken);

        // The user name is the email address, so the two stay in step.
        var account = await db.UserAccounts.FirstOrDefaultAsync(a => a.EmployeeId == id, cancellationToken);
        if (account is not null && account.UserName != employee.Email) account.ChangeUserName(employee.Email);

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var employee = await FindAsync(id, cancellationToken);
        if (id == currentUser.EmployeeId) throw new DomainException("You cannot delete your own account.");
        if (await db.Employees.AnyAsync(e => e.ManagerId == id, cancellationToken))
            throw new DomainException("This employee manages other employees. Give them another manager first.");

        employee.MarkDeleted();
        var account = await db.UserAccounts.FirstOrDefaultAsync(a => a.EmployeeId == id, cancellationToken);
        account?.MarkDeleted();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateOwnContactAsync(Guid id, string? phone, string? address, CancellationToken cancellationToken = default)
    {
        var employee = await FindAsync(id, cancellationToken);
        employee.UpdateContact(phone, address);
        await EnsurePhoneIsFreeAsync(employee, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> SetPhotoAsync(Guid id, string? photoPath, CancellationToken cancellationToken = default)
    {
        var employee = await FindAsync(id, cancellationToken);
        var previous = employee.PhotoPath;
        employee.SetPhoto(photoPath);
        await db.SaveChangesAsync(cancellationToken);
        return previous;
    }

    private async Task<Employee> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw new NotFoundException("The employee");

    private async Task EnsureValidAsync(Employee employee, CancellationToken cancellationToken)
    {
        var designation = await db.Designations.AsNoTracking().FirstOrDefaultAsync(d => d.Id == employee.DesignationId, cancellationToken);
        if (!await db.Departments.AnyAsync(d => d.Id == employee.DepartmentId, cancellationToken))
            throw new DomainException("The selected department does not exist.");
        if (designation is null || designation.DepartmentId != employee.DepartmentId)
            throw new DomainException("The selected designation does not belong to the selected department.");

        await EnsureManagerIsValidAsync(employee, cancellationToken);

        var code = employee.EmployeeCode.ToLower();
        if (await db.Employees.AnyAsync(e => e.Id != employee.Id && e.EmployeeCode.ToLower() == code, cancellationToken))
            throw new DomainException($"Employee code \"{employee.EmployeeCode}\" is already used by another employee.");
        if (await db.Employees.AnyAsync(e => e.Id != employee.Id && e.Email == employee.Email, cancellationToken))
            throw new DomainException($"The email \"{employee.Email}\" is already used by another employee.");
        await EnsurePhoneIsFreeAsync(employee, cancellationToken);
    }

    private async Task EnsurePhoneIsFreeAsync(Employee employee, CancellationToken cancellationToken)
    {
        if (employee.Phone is null) return;
        if (await db.Employees.AnyAsync(e => e.Id != employee.Id && e.Phone == employee.Phone, cancellationToken))
            throw new DomainException($"The phone number \"{employee.Phone}\" is already used by another employee.");
    }

    private async Task EnsureManagerIsValidAsync(Employee employee, CancellationToken cancellationToken)
    {
        if (employee.ManagerId is not { } managerId) return;

        var manager = await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == managerId, cancellationToken);
        if (manager is null || !manager.IsManager || manager.Status != EmployeeStatus.Active)
            throw new DomainException("The selected manager is not an active manager.");

        // Walk up the reporting line: the employee must not appear above their own manager.
        var seen = new HashSet<Guid> { employee.Id };
        for (var next = manager.ManagerId; next is { } current; )
        {
            if (!seen.Add(current)) throw new DomainException("That manager reports to this employee, so they cannot also be this employee's manager.");
            next = await db.Employees.AsNoTracking().Where(e => e.Id == current).Select(e => e.ManagerId).FirstOrDefaultAsync(cancellationToken);
        }
    }
}
