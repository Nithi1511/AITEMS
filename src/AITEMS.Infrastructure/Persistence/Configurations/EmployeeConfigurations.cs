using AITEMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AITEMS.Infrastructure.Persistence.Configurations;

public class EmployeeConfiguration : BaseEntityConfiguration<Employee>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");
        builder.Property(e => e.EmployeeCode).HasMaxLength(Employee.CodeMaxLength).IsRequired();
        builder.Property(e => e.FirstName).HasMaxLength(Employee.NameMaxLength).IsRequired();
        builder.Property(e => e.LastName).HasMaxLength(Employee.NameMaxLength).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(Employee.EmailMaxLength).IsRequired();
        builder.Property(e => e.Phone).HasMaxLength(Employee.PhoneLength);
        builder.Property(e => e.Address).HasMaxLength(Employee.AddressMaxLength);
        builder.Property(e => e.PhotoPath).HasMaxLength(260);
        builder.Ignore(e => e.FullName);
        builder.Ignore(e => e.IsActive);

        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Designation).WithMany().HasForeignKey(e => e.DesignationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Manager).WithMany().HasForeignKey(e => e.ManagerId).OnDelete(DeleteBehavior.Restrict);

        // Unique among employees that are not deleted, so a deleted employee's code or email can be reused.
        builder.HasIndex(e => e.EmployeeCode).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(e => e.Email).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(e => e.Phone).IsUnique().HasFilter($"{NotDeleted} AND [Phone] IS NOT NULL");
    }
}

public class UserAccountConfiguration : BaseEntityConfiguration<UserAccount>
{
    protected override void ConfigureEntity(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("UserAccounts");
        builder.Property(u => u.UserName).HasMaxLength(UserAccount.UserNameMaxLength).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
        builder.HasOne(u => u.Employee).WithOne().HasForeignKey<UserAccount>(u => u.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(u => u.PasswordHistory).WithOne().HasForeignKey(h => h.UserAccountId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(u => u.PasswordHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(u => u.UserName).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(u => u.EmployeeId).IsUnique().HasFilter(NotDeleted);
    }
}

public class PasswordHistoryConfiguration : BaseEntityConfiguration<PasswordHistory>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PasswordHistory> builder)
    {
        builder.ToTable("PasswordHistory");
        builder.Property(h => h.PasswordHash).HasMaxLength(256).IsRequired();
    }
}

public class PasswordResetCodeConfiguration : BaseEntityConfiguration<PasswordResetCode>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PasswordResetCode> builder)
    {
        builder.ToTable("PasswordResetCodes");
        builder.Property(c => c.CodeHash).HasMaxLength(256).IsRequired();
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(c => c.UserAccountId).OnDelete(DeleteBehavior.Cascade);
    }
}
