using AITEMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AITEMS.Infrastructure.Persistence.Configurations;

public class LeaveRequestConfiguration : BaseEntityConfiguration<LeaveRequest>
{
    protected override void ConfigureEntity(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.ToTable("LeaveRequests");
        builder.Property(r => r.Reason).HasMaxLength(RequestBase.ReasonMaxLength);
        builder.Property(r => r.DeclineReason).HasMaxLength(RequestBase.DeclineReasonMaxLength);
        builder.Property(r => r.NumberOfDays).HasPrecision(5, 1);
        builder.Ignore(r => r.Span);
        builder.Ignore(r => r.IsLive);
        builder.HasOne(r => r.Employee).WithMany().HasForeignKey(r => r.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.LeaveType).WithMany().HasForeignKey(r => r.LeaveTypeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.EmployeeId, r.FromDate });
        builder.HasIndex(r => r.Status);
    }
}

public class PermissionRequestConfiguration : BaseEntityConfiguration<PermissionRequest>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PermissionRequest> builder)
    {
        builder.ToTable("PermissionRequests");
        builder.Property(r => r.Reason).HasMaxLength(RequestBase.ReasonMaxLength);
        builder.Property(r => r.DeclineReason).HasMaxLength(RequestBase.DeclineReasonMaxLength);
        builder.Property(r => r.FromTime).HasPrecision(0);
        builder.Property(r => r.ToTime).HasPrecision(0);
        builder.Ignore(r => r.IsLive);
        builder.HasOne(r => r.Employee).WithMany().HasForeignKey(r => r.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.EmployeeId, r.Date });
        builder.HasIndex(r => r.Status);
    }
}

public class NotificationConfiguration : BaseEntityConfiguration<Notification>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.Property(n => n.Message).HasMaxLength(Notification.MessageMaxLength).IsRequired();
        builder.HasOne<Employee>().WithMany().HasForeignKey(n => n.RecipientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(n => n.Sender).WithMany().HasForeignKey(n => n.SenderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(n => new { n.RecipientId, n.IsRead });
    }
}
