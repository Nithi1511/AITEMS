using AITEMS.Application.Masters;
using AITEMS.Domain.Entities;

namespace AITEMS.Application.Employees;

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeListItem>> ListAsync(CancellationToken cancellationToken = default);
    Task<EmployeeProfile> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Active employees who can be chosen as someone's manager.</summary>
    Task<IReadOnlyList<LookupItem>> ManagerLookupAsync(Guid? exceptEmployeeId, CancellationToken cancellationToken = default);

    /// <summary>Active employees, for choosing who a leave or permission is entered for.</summary>
    Task<IReadOnlyList<LookupItem>> ActiveLookupAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates the employee and their sign-in, and emails them a temporary password.</summary>
    Task<Guid> CreateAsync(EmployeeDetails details, string signInUrl, CancellationToken cancellationToken = default);

    Task UpdateAsync(Guid id, EmployeeDetails details, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>What an employee may change about themselves.</summary>
    Task UpdateOwnContactAsync(Guid id, string? phone, string? address, CancellationToken cancellationToken = default);

    /// <summary>Stores the new photo path and returns the previous one, so its file can be removed.</summary>
    Task<string?> SetPhotoAsync(Guid id, string? photoPath, CancellationToken cancellationToken = default);
}
