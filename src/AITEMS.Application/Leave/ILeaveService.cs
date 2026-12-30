using AITEMS.Application.Masters;
using AITEMS.Domain.Enums;

namespace AITEMS.Application.Leave;

public interface ILeaveService
{
    Task<IReadOnlyList<LookupItem>> LeaveTypeLookupAsync(CancellationToken cancellationToken = default);

    /// <summary>The signed-in employee's own requests, newest dates first.</summary>
    Task<IReadOnlyList<LeaveItem>> MyRequestsAsync(CancellationToken cancellationToken = default);

    /// <summary>An employee's leave balance per type for the current year.</summary>
    Task<IReadOnlyList<LeaveBalance>> BalanceAsync(Guid employeeId, CancellationToken cancellationToken = default);

    /// <summary>Requests the signed-in person may decide: a manager's team, or everyone's for an admin.</summary>
    Task<IReadOnlyList<LeaveItem>> ForApprovalAsync(RequestStatus? status, CancellationToken cancellationToken = default);

    /// <summary>Every request in the company. Admins only.</summary>
    Task<IReadOnlyList<LeaveItem>> AllAsync(CancellationToken cancellationToken = default);

    /// <summary>One request, if the signed-in person may see it.</summary>
    Task<LeaveItem> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The signed-in employee applies for leave; it waits for approval.</summary>
    Task<Guid> ApplyAsync(LeaveInput input, CancellationToken cancellationToken = default);

    /// <summary>The signed-in employee changes their own pending request.</summary>
    Task EditAsync(Guid id, LeaveInput input, CancellationToken cancellationToken = default);

    /// <summary>An admin records a leave for an employee; it is approved straight away.</summary>
    Task<Guid> EnterForEmployeeAsync(Guid employeeId, LeaveInput input, CancellationToken cancellationToken = default);

    /// <summary>An admin corrects any pending or approved leave.</summary>
    Task CorrectAsync(Guid id, LeaveInput input, CancellationToken cancellationToken = default);

    Task ApproveAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeclineAsync(Guid id, string? reason, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid id, CancellationToken cancellationToken = default);
}
