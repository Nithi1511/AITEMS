using AITEMS.Application.Auth;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Infrastructure.Persistence;
using AITEMS.Infrastructure.Security;
using AITEMS.Tests.Support;
using Microsoft.Extensions.Options;

namespace AITEMS.Tests.Application;

public class AuthServiceTests
{
    private const string UserName = "priya@example.com";
    private const string Password = "Start@12345";

    private readonly TestDatabase _database = new();
    private readonly PasswordHasher _hasher = new();
    private readonly RecordingEmailSender _emails = new();
    private readonly FixedSecretGenerator _secrets = new();

    private AuthService Service(AppDbContext db) =>
        new(db, _hasher, _database.Clock, _secrets, _emails, Options.Create(new PasswordResetOptions()));

    private async Task<Employee> AddUserAsync(EmployeeStatus status = EmployeeStatus.Active)
    {
        var employee = await _database.AddEmployeeAsync("E001", UserName, status: status);
        await using var db = _database.NewContext();
        db.UserAccounts.Add(new UserAccount(employee.Id, UserName, _hasher.Hash(Password)));
        await db.SaveChangesAsync();
        return employee;
    }

    [Fact]
    public async Task Sign_in_succeeds_with_the_right_password_whatever_the_user_name_case()
    {
        var employee = await AddUserAsync();
        await using var db = _database.NewContext();

        var user = await Service(db).SignInAsync("  PRIYA@example.com ", Password);

        Assert.NotNull(user);
        Assert.Equal(employee.Id, user.EmployeeId);
    }

    [Fact]
    public async Task Sign_in_fails_with_a_wrong_password_or_unknown_user()
    {
        await AddUserAsync();
        await using var db = _database.NewContext();

        Assert.Null(await Service(db).SignInAsync(UserName, "Wrong@12345"));
        Assert.Null(await Service(db).SignInAsync("nobody@example.com", Password));
    }

    [Fact]
    public async Task An_inactive_employee_cannot_sign_in()
    {
        await AddUserAsync(EmployeeStatus.Inactive);
        await using var db = _database.NewContext();

        Assert.Null(await Service(db).SignInAsync(UserName, Password));
    }

    [Fact]
    public async Task An_employee_without_a_manager_can_sign_in()
    {
        var employee = await AddUserAsync();
        Assert.Null(employee.ManagerId);
        await using var db = _database.NewContext();

        Assert.NotNull(await Service(db).SignInAsync(UserName, Password));
    }

    [Fact]
    public async Task Change_password_needs_the_current_password_and_a_strong_new_one()
    {
        var employee = await AddUserAsync();
        await using var db = _database.NewContext();
        var service = Service(db);

        await Assert.ThrowsAsync<DomainException>(() => service.ChangePasswordAsync(employee.Id, "Wrong@12345", "Fresh@12345"));
        await Assert.ThrowsAsync<DomainException>(() => service.ChangePasswordAsync(employee.Id, Password, "weak"));

        await service.ChangePasswordAsync(employee.Id, Password, "Fresh@12345");
        Assert.NotNull(await service.SignInAsync(UserName, "Fresh@12345"));
        Assert.Null(await service.SignInAsync(UserName, Password));
    }

    [Fact]
    public async Task A_new_password_cannot_repeat_one_of_the_last_three()
    {
        var employee = await AddUserAsync();
        await using var db = _database.NewContext();
        var service = Service(db);
        await service.ChangePasswordAsync(employee.Id, Password, "Second@12345");

        var error = await Assert.ThrowsAsync<DomainException>(() => service.ChangePasswordAsync(employee.Id, "Second@12345", Password));
        Assert.Contains("different", error.Message);
    }

    [Fact]
    public async Task Reset_code_is_emailed_and_sets_a_new_password_once()
    {
        await AddUserAsync();
        await using var db = _database.NewContext();
        var service = Service(db);

        await service.RequestPasswordResetAsync(UserName);
        Assert.Contains(_secrets.Code, Assert.Single(_emails.Sent).HtmlBody);

        await service.ResetPasswordAsync(UserName, _secrets.Code, "Fresh@12345");
        Assert.NotNull(await service.SignInAsync(UserName, "Fresh@12345"));

        // The same code cannot be used a second time.
        await Assert.ThrowsAsync<DomainException>(() => service.ResetPasswordAsync(UserName, _secrets.Code, "Again@12345"));
    }

    [Fact]
    public async Task A_wrong_or_expired_reset_code_is_rejected()
    {
        await AddUserAsync();
        await using var db = _database.NewContext();
        var service = Service(db);
        await service.RequestPasswordResetAsync(UserName);

        await Assert.ThrowsAsync<DomainException>(() => service.ResetPasswordAsync(UserName, "000000", "Fresh@12345"));

        _database.Clock.Now = _database.Clock.Now.AddMinutes(11);
        await Assert.ThrowsAsync<DomainException>(() => service.ResetPasswordAsync(UserName, _secrets.Code, "Fresh@12345"));
    }

    [Fact]
    public async Task Too_many_wrong_codes_lock_the_code()
    {
        await AddUserAsync();
        await using var db = _database.NewContext();
        var service = Service(db);
        await service.RequestPasswordResetAsync(UserName);

        for (var i = 0; i < PasswordResetCode.MaxAttempts; i++)
            await Assert.ThrowsAsync<DomainException>(() => service.ResetPasswordAsync(UserName, "000000", "Fresh@12345"));

        await Assert.ThrowsAsync<DomainException>(() => service.ResetPasswordAsync(UserName, _secrets.Code, "Fresh@12345"));
    }

    [Fact]
    public async Task Asking_for_a_reset_for_an_unknown_user_is_refused_and_sends_nothing()
    {
        await using var db = _database.NewContext();

        var error = await Assert.ThrowsAsync<DomainException>(() => Service(db).RequestPasswordResetAsync("nobody@example.com"));

        Assert.Equal(AuthService.UnknownUserMessage, error.Message);
        Assert.Empty(_emails.Sent);
        Assert.Empty(db.PasswordResetCodes);
    }

    [Theory]
    [InlineData("Abcdef1!", true)]
    [InlineData("abcdef1!", false)]
    [InlineData("ABCDEF1!", false)]
    [InlineData("Abcdefg!", false)]
    [InlineData("Abcdefg1", false)]
    [InlineData("Ab1!", false)]
    public void Password_policy(string password, bool ok) => Assert.Equal(ok, PasswordPolicy.IsSatisfiedBy(password));

    [Fact]
    public void Generated_passwords_satisfy_the_policy() =>
        Assert.All(Enumerable.Range(0, 200), _ => Assert.True(PasswordPolicy.IsSatisfiedBy(new SecretGenerator().Password())));
}
