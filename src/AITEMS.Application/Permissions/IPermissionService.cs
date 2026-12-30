using AITEMS.Domain.Enums;

namespace AITEMS.Application.Permissions;

public interface IPermissionService
{
    /// <summary>The signed-in employee's own requests, newest dates first.</summary>
    Task<IReadOnlyList<PermissionItem>> MyRequestsAsync(CancellationToken cancellationToken = default);

    /// <summary>An employee's permission time used in the current month.</summary>
    Task<PermissionUsage> UsageAsync(Guid employeeId, CancellationToken cancellationToken = default);

    /// <summary>Requests the signed-in person may decide: a manager's team, or everyone's for an admin.</summary>
    Task<IReadOnlyList<PermissionItem>> ForApprovalAsync(RequestStatus? status, CancellationToken cancellationToken = default);

    /// <summary>Every request in the company. Admins only.</summary>
    Task<IReadOnlyList<PermissionItem>> AllAsync(CancellationToken cancellationToken = default);

    /// <summary>One request, if the signed-in person may see it.</summary>
    Task<PermissionItem> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The signed-in employee asks for a permission; it waits for approval.</summary>
    Task<Guid> ApplyAsync(PermissionInput input, CancellationToken cancellationToken = default);

    /// <summary>The signed-in employee changes their own pending request.</summary>
    Task EditAsync(Guid id, PermissionInput input, CancellationToken cancellationToken = default);

    /// <summary>An admin records a permission for an employee; it is approved straight away.</summary>
    Task<Guid> EnterForEmployeeAsync(Guid employeeId, PermissionInput input, CancellationToken cancellationToken = default);

    /// <summary>An admin corrects any pending or approved permission.</summary>
    Task CorrectAsync(Guid id, PermissionInput input, CancellationToken cancellationToken = default);

    Task ApproveAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeclineAsync(Guid id, string? reason, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid id, CancellationToken cancellationToken = default);
}
