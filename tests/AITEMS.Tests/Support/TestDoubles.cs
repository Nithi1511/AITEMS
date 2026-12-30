using AITEMS.Application.Abstractions;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Tests.Support;

public class FakeClock(DateTime now) : IClock
{
    public DateTime Now { get; set; } = now;
    public DateOnly Today => DateOnly.FromDateTime(Now);
}

public class FakeCurrentUser : ICurrentUser
{
    public bool IsAuthenticated => EmployeeId is not null;
    public Guid? EmployeeId { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsManager { get; set; }
}

/// <summary>Stands in for the web address of the running application.</summary>
public partial class FixedAppLinks : IAppLinks
{
    public string? ApprovalsPage(AITEMS.Domain.Enums.NotificationKind kind) =>
        kind == AITEMS.Domain.Enums.NotificationKind.PermissionRequest ? "https://ems.test/PermissionApprovals" : "https://ems.test/LeaveApprovals";
}

public partial class FixedAppLinks
{
    public string? MyRequestsPage(AITEMS.Domain.Enums.NotificationKind kind) =>
        kind == AITEMS.Domain.Enums.NotificationKind.PermissionRequest ? "https://ems.test/Permission" : "https://ems.test/Leave";
}

public class RecordingEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    public Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        Sent.Add(message);
        return Task.FromResult(true);
    }
}

public class FixedSecretGenerator : ISecretGenerator
{
    public string Code { get; set; } = "123456";
    public string NumericCode(int digits) => Code;
    public string Password() => "Temp@12345x";
}

/// <summary>
/// A fresh database per test. It is a real SQL engine (SQLite, in memory), so queries are translated
/// to SQL and unique indexes are enforced, as they are on SQL Server.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly DbContextOptions<AppDbContext> _options;

    public TestDatabase()
    {
        _connection.Open(); // the database lives as long as this connection
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public FakeClock Clock { get; } = new(new DateTime(2027, 1, 4, 10, 0, 0));
    public FakeCurrentUser CurrentUser { get; } = new();

    public AppDbContext NewContext() => new(_options, CurrentUser, Clock);

    public void Dispose() => _connection.Dispose();

    public async Task<Employee> AddEmployeeAsync(string code, string email, bool isAdmin = false, bool isManager = false,
        Guid? managerId = null, EmployeeStatus status = EmployeeStatus.Active)
    {
        await using var db = NewContext();
        var department = await db.Departments.FirstOrDefaultAsync() ?? db.Departments.Add(new Department("Engineering")).Entity;
        var designation = await db.Designations.FirstOrDefaultAsync() ?? db.Designations.Add(new Designation("Developer", department.Id)).Entity;
        var employee = new Employee(new EmployeeDetails(code, "Test", code, email, null, null, null, new DateOnly(2025, 1, 1),
            null, null, department.Id, designation.Id, managerId, isAdmin, isManager, status));
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return employee;
    }
}
