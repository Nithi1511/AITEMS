using AITEMS.Domain.Enums;

namespace AITEMS.Application.Masters;

public interface IDepartmentService
{
    Task<IReadOnlyList<DepartmentItem>> ListAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItem>> LookupAsync(CancellationToken cancellationToken = default);
    Task<DepartmentItem> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Guid> CreateAsync(string name, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, string name, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IDesignationService
{
    Task<IReadOnlyList<DesignationItem>> ListAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItem>> LookupByDepartmentAsync(Guid departmentId, CancellationToken cancellationToken = default);
    Task<DesignationItem> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Guid> CreateAsync(string name, Guid departmentId, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, string name, Guid departmentId, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ILeaveTypeService
{
    Task<IReadOnlyList<LeaveTypeItem>> ListAsync(CancellationToken cancellationToken = default);
    Task<LeaveTypeItem> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Guid> CreateAsync(string name, int daysAllowed, LeavePeriod period, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, string name, int daysAllowed, LeavePeriod period, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
