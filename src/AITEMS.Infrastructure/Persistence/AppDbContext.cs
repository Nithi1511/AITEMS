using AITEMS.Application.Abstractions;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Infrastructure.Persistence;

/// <param name="pusher">Told about newly saved notifications so open browsers hear at once; leave out where nobody is listening.</param>
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser, IClock clock, INotificationPusher? pusher = null)
    : DbContext(options), IAppDbContext
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Designation> Designations => Set<Designation>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<PasswordResetCode> PasswordResetCodes => Set<PasswordResetCode>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<PermissionRequest> PermissionRequests => Set<PermissionRequest>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Enums are stored by name so the tables stay readable.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(24);
        configurationBuilder.Properties<DateTime>().HavePrecision(0);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampAuditFields();
        var recipients = NewNotificationRecipients();
        var saved = await base.SaveChangesAsync(cancellationToken);
        if (recipients.Count > 0) pusher?.Push(recipients);
        return saved;
    }

    public override int SaveChanges()
    {
        StampAuditFields();
        var recipients = NewNotificationRecipients();
        var saved = base.SaveChanges();
        if (recipients.Count > 0) pusher?.Push(recipients);
        return saved;
    }

    /// <summary>Who is about to get a notification. Read before saving, pushed only after the save succeeds.</summary>
    private List<Guid> NewNotificationRecipients() =>
        pusher is null
            ? []
            : ChangeTracker.Entries<Notification>().Where(e => e.State == EntityState.Added).Select(e => e.Entity.RecipientId).Distinct().ToList();

    private void StampAuditFields()
    {
        var now = clock.Now;
        var userId = currentUser.EmployeeId;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added) entry.Entity.StampCreated(now, userId);
            else if (entry.State == EntityState.Modified) entry.Entity.StampUpdated(now, userId);
        }
    }
}
