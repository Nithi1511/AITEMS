using AITEMS.Application.Abstractions;
using AITEMS.Application.Leave;
using AITEMS.Application.Permissions;
using AITEMS.Application.Requests;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AITEMS.Infrastructure.Persistence.Seeding;

public class SampleDataOptions
{
    public const string SectionName = "Seed:SampleData";

    /// <summary>
    /// The sample data switch. True: the sample company is created at startup if it is not there yet.
    /// False: the sample company is removed at startup if it is there (see <see cref="SampleDataRemover"/>).
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>The password every sample employee signs in with. Required when <see cref="Enabled"/> is true.</summary>
    public string? Password { get; set; }
}

public sealed record SampleDataResult(int Employees, int LeaveRequests, int PermissionRequests, IReadOnlyList<string> Skipped);

/// <summary>
/// Creates a sample company (see <see cref="SampleData"/>) so every screen has something to show.
/// Runs only when "Seed:SampleData:Enabled" is true, only once (it looks for the first sample employee),
/// and never changes or deletes existing records; <see cref="SampleDataRemover"/> takes it away again. Leave and permissions go through the same services the
/// screens use, so the sample data obeys every rule and produces the usual notifications.
/// </summary>
public class SampleDataSeeder(AppDbContext db, IPasswordHasher hasher, IClock clock, IOptions<SampleDataOptions> options, ILogger<SampleDataSeeder> logger)
{
    private readonly ActingUser _actingUser = new();
    private readonly List<string> _skipped = [];

    public async Task<SampleDataResult?> SeedAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.Enabled) return null;

        var marker = SampleData.People[0].Code;
        if (await db.Employees.IgnoreQueryFilters().AnyAsync(e => e.EmployeeCode == marker, cancellationToken)) return null;

        if (string.IsNullOrWhiteSpace(settings.Password))
        {
            logger.LogWarning("Seed:SampleData:Enabled is true but Seed:SampleData:Password is empty, so no sample data was created.");
            return null;
        }

        var admin = await db.Employees.Where(e => e.IsAdmin && e.Status == EmployeeStatus.Active)
            .OrderBy(e => e.EmployeeCode).FirstOrDefaultAsync(cancellationToken);
        if (admin is null)
        {
            logger.LogWarning("Sample data needs an administrator to exist first (see Seed:Admin), so none was created.");
            return null;
        }

        Dictionary<string, Employee> people;
        Dictionary<string, LeaveType> leaveTypes;
        try
        {
            leaveTypes = await AddLeaveTypesAsync(cancellationToken);
            people = await AddPeopleAsync(hasher.Hash(settings.Password), cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is DbUpdateException or DomainException)
        {
            logger.LogError(ex, "Sample data was not created because it clashes with records that already exist.");
            return null;
        }

        var notifier = new RequestNotifier(db, _actingUser);
        var leave = new LeaveService(db, _actingUser, clock, notifier);
        var permission = new PermissionService(db, _actingUser, clock, notifier);
        Employee ApproverOf(Employee person) => person.ManagerId is { } managerId ? people.Values.First(p => p.Id == managerId) : admin;

        var leaveCount = 0;
        foreach (var sample in SampleData.Leaves)
        {
            var person = people[sample.EmployeeCode];
            var from = WorkingDayAt(sample.DayOffset);
            var input = new LeaveInput(leaveTypes[sample.LeaveType].Id, from, DayPortion.FullDay, LastOfWorkingDays(from, sample.WorkingDays), DayPortion.FullDay, sample.Reason);
            if (await TryAsync($"{person.FullName}'s {sample.LeaveType} from {from:dd MMM yyyy}", () => AddRequestAsync(
                    sample.Outcome, sample.DeclineReason, person, admin, ApproverOf(person),
                    () => leave.EnterForEmployeeAsync(person.Id, input, cancellationToken), () => leave.ApplyAsync(input, cancellationToken),
                    id => leave.ApproveAsync(id, cancellationToken), (id, reason) => leave.DeclineAsync(id, reason, cancellationToken), id => leave.CancelAsync(id, cancellationToken))))
                leaveCount++;
        }

        var permissionCount = 0;
        foreach (var sample in SampleData.Permissions)
        {
            var person = people[sample.EmployeeCode];
            var input = new PermissionInput(WorkingDayAt(sample.DayOffset), TimeOnly.Parse(sample.From), TimeOnly.Parse(sample.To), sample.Reason);
            if (await TryAsync($"{person.FullName}'s permission on {input.Date:dd MMM yyyy}", () => AddRequestAsync(
                    sample.Outcome, sample.DeclineReason, person, admin, ApproverOf(person),
                    () => permission.EnterForEmployeeAsync(person.Id, input, cancellationToken), () => permission.ApplyAsync(input, cancellationToken),
                    id => permission.ApproveAsync(id, cancellationToken), (id, reason) => permission.DeclineAsync(id, reason, cancellationToken), id => permission.CancelAsync(id, cancellationToken))))
                permissionCount++;
        }

        logger.LogInformation("Created sample data: {Employees} employees, {Leaves} leave requests, {Permissions} permission requests ({Skipped} skipped).",
            people.Count, leaveCount, permissionCount, _skipped.Count);
        return new SampleDataResult(people.Count, leaveCount, permissionCount, _skipped);
    }

    private async Task<Dictionary<string, LeaveType>> AddLeaveTypesAsync(CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, LeaveType>();
        foreach (var sample in SampleData.LeaveTypes)
            result[sample.Name] = await db.LeaveTypes.FirstOrDefaultAsync(t => t.Name == sample.Name, cancellationToken)
                ?? db.LeaveTypes.Add(new LeaveType(sample.Name, sample.DaysAllowed, sample.Period)).Entity;
        return result;
    }

    private async Task<Dictionary<string, Employee>> AddPeopleAsync(string passwordHash, CancellationToken cancellationToken)
    {
        // Departments and designations that already exist (by name) are reused rather than duplicated.
        var designations = new Dictionary<(string Department, string Designation), Designation>();
        foreach (var sample in SampleData.Departments)
        {
            var department = await db.Departments.FirstOrDefaultAsync(d => d.Name == sample.Name, cancellationToken)
                ?? db.Departments.Add(new Department(sample.Name)).Entity;
            foreach (var name in sample.Designations)
                designations[(sample.Name, name)] =
                    await db.Designations.FirstOrDefaultAsync(d => d.DepartmentId == department.Id && d.Name == name, cancellationToken)
                    ?? db.Designations.Add(new Designation(name, department.Id)).Entity;
        }

        var people = new Dictionary<string, Employee>();
        foreach (var sample in SampleData.People)
        {
            var designation = designations[(sample.Department, sample.Designation)];
            var employee = new Employee(new EmployeeDetails(
                sample.Code, sample.FirstName, sample.LastName, sample.Email, sample.Phone, Address: null,
                sample.DateOfBirth, clock.Today.AddDays(-sample.JoinedDaysAgo), sample.Gender, MaritalStatus: null,
                designation.DepartmentId, designation.Id, sample.ManagerCode is null ? null : people[sample.ManagerCode].Id,
                IsAdmin: false, sample.IsManager, EmployeeStatus.Active));
            db.AddRange(employee, new UserAccount(employee.Id, sample.Email, passwordHash));
            people[sample.Code] = employee;
        }
        return people;
    }

    /// <summary>Creates one request as the right person, then moves it to its sample outcome as the right approver.</summary>
    private async Task AddRequestAsync(
        SampleOutcome outcome, string? declineReason, Employee person, Employee admin, Employee approver,
        Func<Task<Guid>> enterAsAdmin, Func<Task<Guid>> apply, Func<Guid, Task> approve, Func<Guid, string?, Task> decline, Func<Guid, Task> cancel)
    {
        if (outcome == SampleOutcome.EnteredByAdmin)
        {
            _actingUser.Become(admin);
            await enterAsAdmin();
            return;
        }

        _actingUser.Become(person);
        var id = await apply();
        switch (outcome)
        {
            case SampleOutcome.Approved: _actingUser.Become(approver); await approve(id); break;
            case SampleOutcome.Declined: _actingUser.Become(approver); await decline(id, declineReason); break;
            case SampleOutcome.Cancelled: await cancel(id); break;
        }
    }

    /// <summary>A sample record that breaks a rule on the day it is created is skipped, never allowed to stop the app starting.</summary>
    private async Task<bool> TryAsync(string what, Func<Task> action)
    {
        try
        {
            await action();
            return true;
        }
        catch (DomainException ex)
        {
            db.ChangeTracker.Clear();
            _skipped.Add($"{what}: {ex.Message}");
            logger.LogWarning("Sample data skipped {What}: {Reason}", what, ex.Message);
            return false;
        }
    }

    private DateOnly WorkingDayAt(int dayOffset)
    {
        var date = clock.Today.AddDays(dayOffset);
        while (!WorkCalendar.IsWorkingDay(date)) date = date.AddDays(1);
        return date;
    }

    private static DateOnly LastOfWorkingDays(DateOnly from, int workingDays)
    {
        var date = from;
        for (var counted = 1; counted < workingDays; )
        {
            date = date.AddDays(1);
            if (WorkCalendar.IsWorkingDay(date)) counted++;
        }
        return date;
    }

    /// <summary>Stands in for the signed-in user while the seeder acts as the admin, an employee or a manager.</summary>
    private sealed class ActingUser : ICurrentUser
    {
        private Employee? _employee;

        public void Become(Employee employee) => _employee = employee;

        public bool IsAuthenticated => _employee is not null;
        public Guid? EmployeeId => _employee?.Id;
        public bool IsAdmin => _employee?.IsAdmin ?? false;
        public bool IsManager => _employee?.IsManager ?? false;
    }
}
