using AITEMS.Application.Abstractions;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AITEMS.Infrastructure.Persistence.Seeding;

public class AdminSeedOptions
{
    public const string SectionName = "Seed:Admin";

    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string FirstName { get; set; } = "System";
    public string LastName { get; set; } = "Admin";
    public string EmployeeCode { get; set; } = "ADMIN001";
}

/// <summary>
/// Creates the first administrator in an empty database, from the "Seed:Admin" settings.
/// Does nothing once any account exists, so it is safe to run on every start.
/// </summary>
public class AdminSeeder(AppDbContext db, IPasswordHasher hasher, IClock clock, IOptions<AdminSeedOptions> options, ILogger<AdminSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.UserAccounts.IgnoreQueryFilters().AnyAsync(cancellationToken)) return;

        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.UserName) || string.IsNullOrWhiteSpace(settings.Password))
        {
            logger.LogWarning("The database has no accounts and no Seed:Admin user name and password are configured, so nobody can sign in yet.");
            return;
        }

        // An employee must belong to a department and designation, so the admin gets a minimal pair.
        var department = new Department("Administration");
        var designation = new Designation("Administrator", department.Id);
        var admin = new Employee(new EmployeeDetails(
            settings.EmployeeCode, settings.FirstName, settings.LastName, settings.UserName,
            Phone: null, Address: null, DateOfBirth: null, DateOfJoining: clock.Today,
            Gender: null, MaritalStatus: null, department.Id, designation.Id, ManagerId: null,
            IsAdmin: true, IsManager: false, EmployeeStatus.Active));
        var account = new UserAccount(admin.Id, settings.UserName, hasher.Hash(settings.Password));

        db.AddRange(department, designation, admin, account);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Created the first administrator account {UserName}.", account.UserName);
    }
}
