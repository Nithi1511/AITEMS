using AITEMS.Application.Auth;
using AITEMS.Application.Employees;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Infrastructure.Persistence;
using AITEMS.Infrastructure.Security;
using AITEMS.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AITEMS.Tests.Application;

public sealed class EmployeeServiceTests : IDisposable
{
    private const string SignInUrl = "https://ems.example.com/Account/Login";

    private readonly TestDatabase _database = new();
    private readonly PasswordHasher _hasher = new();
    private readonly RecordingEmailSender _emails = new();
    private readonly FixedSecretGenerator _secrets = new();

    public void Dispose() => _database.Dispose();

    private EmployeeService Service(AppDbContext db) => new(db, _database.CurrentUser, _hasher, _secrets, _emails);

    /// <summary>Valid details for a new employee in the seeded department; tests override what they care about.</summary>
    private async Task<EmployeeDetails> DetailsAsync(string code = "E100", string email = "ravi@example.com", string? phone = "9876543210")
    {
        var existing = await _database.AddEmployeeAsync("SEED" + Guid.NewGuid().ToString("N")[..6], $"{Guid.NewGuid():N}@example.com");
        return new EmployeeDetails(code, "Ravi", "Kumar", email, phone, "Chennai", new DateOnly(1995, 5, 20), new DateOnly(2026, 6, 1),
            Gender.Male, MaritalStatus.Single, existing.DepartmentId, existing.DesignationId, null, false, false, EmployeeStatus.Active);
    }

    [Fact]
    public async Task Creating_an_employee_needs_no_shift_holiday_or_organisation_and_makes_a_working_login()
    {
        var details = await DetailsAsync();
        await using var db = _database.NewContext();

        var id = await Service(db).CreateAsync(details, SignInUrl);

        var profile = await Service(db).GetAsync(id);
        Assert.Equal(("E100", "Ravi Kumar", "ravi@example.com"), (profile.EmployeeCode, profile.FullName, profile.Email));

        // The welcome email carries the user name and a temporary password that really signs in.
        var email = Assert.Single(_emails.Sent);
        Assert.Equal("ravi@example.com", email.To);
        Assert.Contains(_secrets.Password(), email.HtmlBody);
        var auth = new AuthService(db, _hasher, _database.Clock, _secrets, _emails, Options.Create(new PasswordResetOptions()));
        Assert.NotNull(await auth.SignInAsync("ravi@example.com", _secrets.Password()));
    }

    [Fact]
    public async Task Employee_code_email_and_phone_must_be_unique()
    {
        var details = await DetailsAsync();
        await using var db = _database.NewContext();
        var service = Service(db);
        await service.CreateAsync(details, SignInUrl);

        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(details with { Email = "other@example.com", Phone = "9000000001" }, SignInUrl));
        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(details with { EmployeeCode = "E101", Email = "RAVI@example.com", Phone = "9000000001" }, SignInUrl));
        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(details with { EmployeeCode = "E101", Email = "other@example.com" }, SignInUrl));

        await service.CreateAsync(details with { EmployeeCode = "E101", Email = "other@example.com", Phone = null }, SignInUrl);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("98765abcde")]
    public async Task A_phone_number_must_be_ten_digits(string phone)
    {
        var details = await DetailsAsync(phone: phone);
        await using var db = _database.NewContext();
        await Assert.ThrowsAsync<DomainException>(() => Service(db).CreateAsync(details, SignInUrl));
    }

    [Fact]
    public async Task The_designation_must_belong_to_the_department()
    {
        var details = await DetailsAsync();
        await using var db = _database.NewContext();
        var other = new Department("Sales");
        db.Departments.Add(other);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<DomainException>(() => Service(db).CreateAsync(details with { DepartmentId = other.Id }, SignInUrl));
    }

    [Fact]
    public async Task The_manager_must_be_an_active_manager_and_reporting_lines_cannot_loop()
    {
        var plainEmployee = await _database.AddEmployeeAsync("E001", "plain@example.com");
        var manager = await _database.AddEmployeeAsync("M001", "boss@example.com", isManager: true);
        var details = await DetailsAsync();
        await using var db = _database.NewContext();
        var service = Service(db);

        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(details with { ManagerId = plainEmployee.Id }, SignInUrl));

        var id = await service.CreateAsync(details with { ManagerId = manager.Id, IsManager = true }, SignInUrl);
        Assert.Equal("Test M001", (await service.GetAsync(id)).ManagerName);

        // The manager cannot now report to the person who reports to them.
        var managerProfile = await service.GetAsync(manager.Id);
        var loop = new EmployeeDetails(managerProfile.EmployeeCode, managerProfile.FirstName, managerProfile.LastName, managerProfile.Email,
            null, null, null, managerProfile.DateOfJoining, null, null, managerProfile.DepartmentId, managerProfile.DesignationId,
            id, false, true, EmployeeStatus.Active);
        await Assert.ThrowsAsync<DomainException>(() => service.UpdateAsync(manager.Id, loop));
    }

    [Fact]
    public async Task Changing_the_email_changes_the_user_name()
    {
        var details = await DetailsAsync();
        await using var db = _database.NewContext();
        var service = Service(db);
        var id = await service.CreateAsync(details, SignInUrl);

        await service.UpdateAsync(id, details with { Email = "ravi.k@example.com" });

        Assert.Equal("ravi.k@example.com", (await db.UserAccounts.SingleAsync(a => a.EmployeeId == id)).UserName);
    }

    [Fact]
    public async Task An_admin_cannot_lock_themselves_out()
    {
        var admin = await _database.AddEmployeeAsync("A001", "admin@example.com", isAdmin: true);
        _database.CurrentUser.EmployeeId = admin.Id;
        await using var db = _database.NewContext();
        var service = Service(db);
        var profile = await service.GetAsync(admin.Id);
        var self = new EmployeeDetails(profile.EmployeeCode, profile.FirstName, profile.LastName, profile.Email, null, null, null,
            profile.DateOfJoining, null, null, profile.DepartmentId, profile.DesignationId, null, true, false, EmployeeStatus.Active);

        await Assert.ThrowsAsync<DomainException>(() => service.UpdateAsync(admin.Id, self with { IsAdmin = false }));
        await Assert.ThrowsAsync<DomainException>(() => service.UpdateAsync(admin.Id, self with { Status = EmployeeStatus.Inactive }));
        await Assert.ThrowsAsync<DomainException>(() => service.DeleteAsync(admin.Id));
        await service.UpdateAsync(admin.Id, self with { FirstName = "Renamed" });
    }

    [Fact]
    public async Task Deleting_an_employee_removes_their_login_and_frees_their_code_and_email()
    {
        var details = await DetailsAsync();
        await using var db = _database.NewContext();
        var service = Service(db);
        var id = await service.CreateAsync(details, SignInUrl);

        await service.DeleteAsync(id);

        Assert.DoesNotContain(await service.ListAsync(), e => e.Id == id);
        var auth = new AuthService(db, _hasher, _database.Clock, _secrets, _emails, Options.Create(new PasswordResetOptions()));
        Assert.Null(await auth.SignInAsync("ravi@example.com", _secrets.Password()));
        await service.CreateAsync(details, SignInUrl); // same code, email and phone again
    }

    [Fact]
    public async Task A_manager_with_a_team_cannot_be_deleted()
    {
        var manager = await _database.AddEmployeeAsync("M001", "boss@example.com", isManager: true);
        await _database.AddEmployeeAsync("E001", "member@example.com", managerId: manager.Id);
        await using var db = _database.NewContext();

        await Assert.ThrowsAsync<DomainException>(() => Service(db).DeleteAsync(manager.Id));
    }

    [Fact]
    public async Task Only_active_managers_are_offered_as_managers_and_never_the_employee_themselves()
    {
        var manager = await _database.AddEmployeeAsync("M001", "boss@example.com", isManager: true);
        await _database.AddEmployeeAsync("M002", "gone@example.com", isManager: true, status: EmployeeStatus.Inactive);
        await _database.AddEmployeeAsync("E001", "plain@example.com");
        await using var db = _database.NewContext();
        var service = Service(db);

        Assert.Equal(manager.Id, Assert.Single(await service.ManagerLookupAsync(null)).Id);
        Assert.Empty(await service.ManagerLookupAsync(manager.Id));
    }

    [Fact]
    public async Task An_employee_can_update_their_own_phone_address_and_photo()
    {
        var employee = await _database.AddEmployeeAsync("E001", "me@example.com");
        await using var db = _database.NewContext();
        var service = Service(db);

        await service.UpdateOwnContactAsync(employee.Id, "9123456780", "12 Lake Road");
        Assert.Null(await service.SetPhotoAsync(employee.Id, "/uploads/profile/a.jpg"));
        Assert.Equal("/uploads/profile/a.jpg", await service.SetPhotoAsync(employee.Id, "/uploads/profile/b.jpg"));

        var profile = await service.GetAsync(employee.Id);
        Assert.Equal(("9123456780", "12 Lake Road", "/uploads/profile/b.jpg"), (profile.Phone, profile.Address, profile.PhotoPath));
    }

    [Fact]
    public void Age_is_counted_in_whole_years()
    {
        var profile = new EmployeeProfile(Guid.NewGuid(), "E1", "A", "B", "a@b.co", null, null, new DateOnly(1995, 5, 20), new DateOnly(2020, 1, 1),
            null, null, Guid.NewGuid(), "D", Guid.NewGuid(), "G", null, null, false, false, EmployeeStatus.Active, null);

        Assert.Equal(31, profile.AgeOn(new DateOnly(2027, 5, 19)));
        Assert.Equal(32, profile.AgeOn(new DateOnly(2027, 5, 20)));
    }
}
