using AITEMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AITEMS.Infrastructure.Persistence.Configurations;

public class DepartmentConfiguration : BaseEntityConfiguration<Department>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Departments");
        builder.Property(d => d.Name).HasMaxLength(Department.NameMaxLength).IsRequired();
        builder.HasIndex(d => d.Name).IsUnique().HasFilter(NotDeleted);
    }
}

public class DesignationConfiguration : BaseEntityConfiguration<Designation>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Designation> builder)
    {
        builder.ToTable("Designations");
        builder.Property(d => d.Name).HasMaxLength(Designation.NameMaxLength).IsRequired();
        builder.HasOne(d => d.Department).WithMany().HasForeignKey(d => d.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(d => new { d.DepartmentId, d.Name }).IsUnique().HasFilter(NotDeleted);
    }
}

public class LeaveTypeConfiguration : BaseEntityConfiguration<LeaveType>
{
    protected override void ConfigureEntity(EntityTypeBuilder<LeaveType> builder)
    {
        builder.ToTable("LeaveTypes");
        builder.Property(t => t.Name).HasMaxLength(LeaveType.NameMaxLength).IsRequired();
        builder.HasIndex(t => t.Name).IsUnique().HasFilter(NotDeleted);
    }
}
