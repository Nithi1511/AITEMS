using AITEMS.Domain.Enums;
using AITEMS.Infrastructure.Persistence.Seeding;
using AITEMS.Infrastructure.Security;
using AITEMS.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AITEMS.Tests.Application;

/// <summary>"Today" in these tests is Monday 4 January 2027.</summary>
public sealed class SampleDataSeederTests : IAsyncLifetime, IDisposable
{
    private readonly TestDatabase _database = new();

    public Task InitializeAsync() => _database.AddEmployeeAsync("A001", "admin@example.com", isAdmin: true);
    public Task DisposeAsync() => Task.CompletedTask;
    public void Dispose() => _database.Dispose();

    private async Task<SampleDataResult?> SeedAsync(bool enabled = true, string? password = "Sample@12345")
    {
        await using var db = _database.NewContext();
        var options = Options.Create(new SampleDataOptions { Enabled = enabled, Password = password });
        return await new SampleDataSeeder(db, new PasswordHasher(), _database.Clock, options, NullLogger<SampleDataSeeder>.Instance).SeedAsync();
    }

    [Fact]
    public async Task Creates_the_whole_sample_company_without_breaking_any_rule()
    {
        var result = await SeedAsync();

        Assert.NotNull(result);
        Assert.Empty(result.Skipped);
        Assert.Equal(SampleData.People.Length, result.Employees);
        Assert.Equal(SampleData.Leaves.Length, result.LeaveRequests);
        Assert.Equal(SampleData.Permissions.Length, result.PermissionRequests);

        await using var db = _database.NewContext();
        Assert.Equal(SampleData.People.Length + 1, await db.Employees.CountAsync());
        Assert.Equal(SampleData.People.Length, await db.UserAccounts.CountAsync());
        Assert.Equal(SampleData.LeaveTypes.Length, await db.LeaveTypes.CountAsync());
        foreach (var status in Enum.GetValues<RequestStatus>())
            Assert.True(await db.LeaveRequests.AnyAsync(r => r.Status == status), $"no {status} leave");
        Assert.True(await db.PermissionRequests.AnyAsync(r => r.Status == RequestStatus.Pending));
        Assert.True(await db.Notifications.AnyAsync());
    }

    [Fact]
    public async Task Sample_people_report_to_the_sample_managers()
    {
        await SeedAsync();

        await using var db = _database.NewContext();
        var meena = await db.Employees.SingleAsync(e => e.EmployeeCode == "EMP101");
        var karthik = await db.Employees.SingleAsync(e => e.EmployeeCode == "EMP103");
        Assert.True(meena.IsManager);
        Assert.Equal(meena.Id, karthik.ManagerId);
        Assert.Equal("karthik.raja@aitems.local", (await db.UserAccounts.SingleAsync(a => a.EmployeeId == karthik.Id)).UserName);
    }

    [Fact]
    public async Task Running_twice_adds_nothing_the_second_time()
    {
        await SeedAsync();
        Assert.Null(await SeedAsync());

        await using var db = _database.NewContext();
        Assert.Equal(SampleData.People.Length + 1, await db.Employees.CountAsync());
        Assert.Equal(SampleData.Leaves.Length, await db.LeaveRequests.CountAsync());
    }

    [Theory]
    [InlineData(false, "Sample@12345")]
    [InlineData(true, "")]
    [InlineData(true, null)]
    public async Task Does_nothing_when_switched_off_or_without_a_password(bool enabled, string? password)
    {
        Assert.Null(await SeedAsync(enabled, password));

        await using var db = _database.NewContext();
        Assert.Equal(1, await db.Employees.CountAsync());
        Assert.False(await db.LeaveTypes.AnyAsync());
    }

    [Fact]
    public async Task Reuses_a_department_and_leave_type_that_already_exist()
    {
        await using (var db = _database.NewContext())
        {
            db.Departments.Add(new AITEMS.Domain.Entities.Department("Sales"));
            db.LeaveTypes.Add(new AITEMS.Domain.Entities.LeaveType("Casual Leave", 12, LeavePeriod.Yearly));
            await db.SaveChangesAsync();
        }

        var result = await SeedAsync();

        Assert.NotNull(result);
        await using var check = _database.NewContext();
        Assert.Equal(1, await check.Departments.CountAsync(d => d.Name == "Sales"));
        Assert.Equal(1, await check.LeaveTypes.CountAsync(t => t.Name == "Casual Leave"));
    }
}

/// <summary>Switching "Seed:SampleData:Enabled" off removes the sample company and nothing else.</summary>
public sealed class SampleDataRemoverTests : IAsyncLifetime, IDisposable
{
    private readonly TestDatabase _database = new();

    public Task InitializeAsync() => _database.AddEmployeeAsync("A001", "admin@example.com", isAdmin: true);
    public Task DisposeAsync() => Task.CompletedTask;
    public void Dispose() => _database.Dispose();

    private async Task SeedAsync()
    {
        await using var db = _database.NewContext();
        var options = Options.Create(new SampleDataOptions { Enabled = true, Password = "Sample@12345" });
        Assert.NotNull(await new SampleDataSeeder(db, new PasswordHasher(), _database.Clock, options, NullLogger<SampleDataSeeder>.Instance).SeedAsync());
    }

    private async Task<int> RemoveAsync(bool enabled = false)
    {
        await using var db = _database.NewContext();
        return await new SampleDataRemover(db, Options.Create(new SampleDataOptions { Enabled = enabled }), NullLogger<SampleDataRemover>.Instance).RemoveAsync();
    }

    [Fact]
    public async Task Switching_off_removes_the_whole_sample_company()
    {
        await SeedAsync();

        Assert.Equal(SampleData.People.Length, await RemoveAsync());

        await using var db = _database.NewContext();
        Assert.Equal("A001", (await db.Employees.IgnoreQueryFilters().SingleAsync()).EmployeeCode);
        Assert.False(await db.UserAccounts.IgnoreQueryFilters().AnyAsync());
        Assert.False(await db.LeaveRequests.IgnoreQueryFilters().AnyAsync());
        Assert.False(await db.PermissionRequests.IgnoreQueryFilters().AnyAsync());
        Assert.False(await db.Notifications.IgnoreQueryFilters().AnyAsync());
        Assert.False(await db.LeaveTypes.IgnoreQueryFilters().AnyAsync());
        Assert.Equal(1, await db.Departments.IgnoreQueryFilters().CountAsync());   // the admin's own department stays
        Assert.Equal(1, await db.Designations.IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public async Task Stays_untouched_while_the_switch_is_on()
    {
        await SeedAsync();

        Assert.Equal(0, await RemoveAsync(enabled: true));

        await using var db = _database.NewContext();
        Assert.Equal(SampleData.People.Length + 1, await db.Employees.CountAsync());
    }

    [Fact]
    public async Task Keeps_your_own_records_that_use_sample_departments_managers_and_leave_types()
    {
        await SeedAsync();
        Guid ownId;
        await using (var db = _database.NewContext())
        {
            var meena = await db.Employees.SingleAsync(e => e.EmployeeCode == "EMP101");
            var sales = await db.Departments.SingleAsync(d => d.Name == "Sales");
            var executive = await db.Designations.SingleAsync(d => d.Name == "Sales Executive");
            var own = new AITEMS.Domain.Entities.Employee(new AITEMS.Domain.Entities.EmployeeDetails(
                "R001", "Real", "Person", "real.person@example.com", null, null, null, new DateOnly(2025, 1, 1), null, null,
                sales.Id, executive.Id, meena.Id, IsAdmin: false, IsManager: false, EmployeeStatus.Active));
            var casual = await db.LeaveTypes.SingleAsync(t => t.Name == "Casual Leave");
            db.AddRange(own, new AITEMS.Domain.Entities.LeaveRequest(own.Id, casual.Id,
                AITEMS.Domain.Services.LeaveSpan.SingleDay(new DateOnly(2027, 1, 6)), "Own leave"));
            await db.SaveChangesAsync();
            ownId = own.Id;
        }

        await RemoveAsync();

        await using var check = _database.NewContext();
        var kept = await check.Employees.SingleAsync(e => e.Id == ownId);
        Assert.Null(kept.ManagerId);
        Assert.Equal(2, await check.Employees.CountAsync());
        Assert.True(await check.Departments.AnyAsync(d => d.Name == "Sales"));
        Assert.True(await check.Designations.AnyAsync(d => d.Name == "Sales Executive"));
        Assert.False(await check.Designations.AnyAsync(d => d.Name == "Sales Manager"));
        Assert.Equal("Casual Leave", (await check.LeaveTypes.SingleAsync()).Name);
        Assert.Equal(1, await check.LeaveRequests.CountAsync());
    }

    [Fact]
    public async Task Does_nothing_when_there_is_no_sample_company()
    {
        await using (var db = _database.NewContext())
        {
            db.Departments.Add(new AITEMS.Domain.Entities.Department("Sales"));          // same names as the sample data, but yours
            db.LeaveTypes.Add(new AITEMS.Domain.Entities.LeaveType("Casual Leave", 12, LeavePeriod.Yearly));
            await db.SaveChangesAsync();
        }
        await _database.AddEmployeeAsync("EMP101", "someone.real@example.com");         // a real person with a sample code

        Assert.Equal(0, await RemoveAsync());

        await using var check = _database.NewContext();
        Assert.Equal(2, await check.Employees.CountAsync());
        Assert.True(await check.Departments.AnyAsync(d => d.Name == "Sales"));
        Assert.True(await check.LeaveTypes.AnyAsync());
    }

    [Fact]
    public async Task Can_be_switched_on_again_after_being_switched_off()
    {
        await SeedAsync();
        await RemoveAsync();
        await SeedAsync();

        await using var db = _database.NewContext();
        Assert.Equal(SampleData.People.Length + 1, await db.Employees.CountAsync());
        Assert.Equal(SampleData.Leaves.Length, await db.LeaveRequests.CountAsync());
    }
}
