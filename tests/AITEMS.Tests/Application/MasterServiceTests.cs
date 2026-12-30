using AITEMS.Application.Masters;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Domain.Services;
using AITEMS.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Tests.Application;

public class MasterServiceTests
{
    private readonly TestDatabase _database = new();

    [Fact]
    public async Task Department_names_are_trimmed_and_unique_whatever_the_case()
    {
        await using var db = _database.NewContext();
        var service = new DepartmentService(db);

        await service.CreateAsync("  Finance ");
        Assert.Equal("Finance", Assert.Single(await service.ListAsync()).Name);

        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync("FINANCE"));
        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync("   "));
    }

    [Fact]
    public async Task Renaming_a_department_to_its_own_name_is_allowed_but_not_to_another_one()
    {
        await using var db = _database.NewContext();
        var service = new DepartmentService(db);
        var finance = await service.CreateAsync("Finance");
        await service.CreateAsync("Sales");

        await service.UpdateAsync(finance, "finance");
        await Assert.ThrowsAsync<DomainException>(() => service.UpdateAsync(finance, "Sales"));
    }

    [Fact]
    public async Task A_department_in_use_cannot_be_deleted_and_an_unused_one_disappears_from_the_list()
    {
        await using var db = _database.NewContext();
        var departments = new DepartmentService(db);
        var designations = new DesignationService(db);
        var finance = await departments.CreateAsync("Finance");
        var accountant = await designations.CreateAsync("Accountant", finance);

        await Assert.ThrowsAsync<DomainException>(() => departments.DeleteAsync(finance));

        await designations.DeleteAsync(accountant);
        await departments.DeleteAsync(finance);
        Assert.Empty(await departments.ListAsync());
        Assert.True((await db.Departments.IgnoreQueryFilters().SingleAsync()).IsDeleted); // soft delete: the row is kept
    }

    [Fact]
    public async Task A_deleted_department_name_can_be_used_again()
    {
        await using var db = _database.NewContext();
        var service = new DepartmentService(db);
        await service.DeleteAsync(await service.CreateAsync("Finance"));

        await service.CreateAsync("Finance");
        Assert.Single(await service.ListAsync());
    }

    [Fact]
    public async Task Designation_names_are_unique_within_a_department_only()
    {
        await using var db = _database.NewContext();
        var departments = new DepartmentService(db);
        var designations = new DesignationService(db);
        var finance = await departments.CreateAsync("Finance");
        var sales = await departments.CreateAsync("Sales");

        await designations.CreateAsync("Manager", finance);
        await designations.CreateAsync("Manager", sales);
        await Assert.ThrowsAsync<DomainException>(() => designations.CreateAsync("manager", finance));
        await Assert.ThrowsAsync<DomainException>(() => designations.CreateAsync("Clerk", Guid.NewGuid()));

        Assert.Equal("Manager", Assert.Single(await designations.LookupByDepartmentAsync(sales)).Name);
    }

    [Fact]
    public async Task A_designation_with_employees_cannot_be_deleted_or_moved()
    {
        var employee = await _database.AddEmployeeAsync("E001", "e001@example.com");
        await using var db = _database.NewContext();
        var designations = new DesignationService(db);
        var other = await new DepartmentService(db).CreateAsync("Sales");

        await Assert.ThrowsAsync<DomainException>(() => designations.DeleteAsync(employee.DesignationId));
        await Assert.ThrowsAsync<DomainException>(() => designations.UpdateAsync(employee.DesignationId, "Developer", other));

        var item = await designations.GetAsync(employee.DesignationId);
        Assert.Equal(1, item.EmployeeCount);
    }

    [Fact]
    public async Task Leave_types_validate_their_days_and_names()
    {
        await using var db = _database.NewContext();
        var service = new LeaveTypeService(db);

        var casual = await service.CreateAsync("Casual Leave", 12, LeavePeriod.Yearly);
        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync("casual leave", 6, LeavePeriod.Yearly));
        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync("Sick Leave", -1, LeavePeriod.Yearly));

        await service.UpdateAsync(casual, "Casual Leave", 1, LeavePeriod.Monthly);
        var item = await service.GetAsync(casual);
        Assert.Equal((1, LeavePeriod.Monthly), (item.DaysAllowed, item.Period));
    }

    [Fact]
    public async Task A_leave_type_used_by_a_request_cannot_be_deleted()
    {
        var employee = await _database.AddEmployeeAsync("E001", "e001@example.com");
        await using var db = _database.NewContext();
        var service = new LeaveTypeService(db);
        var casual = await service.CreateAsync("Casual Leave", 12, LeavePeriod.Yearly);
        db.LeaveRequests.Add(new LeaveRequest(employee.Id, casual, LeaveSpan.SingleDay(new DateOnly(2027, 1, 12)), "Personal"));
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<DomainException>(() => service.DeleteAsync(casual));
    }

    [Fact]
    public async Task Asking_for_a_missing_record_reports_not_found()
    {
        await using var db = _database.NewContext();
        await Assert.ThrowsAsync<NotFoundException>(() => new DepartmentService(db).GetAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<NotFoundException>(() => new LeaveTypeService(db).DeleteAsync(Guid.NewGuid()));
    }
}
