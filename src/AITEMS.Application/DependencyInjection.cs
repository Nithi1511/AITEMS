using AITEMS.Application.Auth;
using AITEMS.Application.Dashboard;
using AITEMS.Application.Employees;
using AITEMS.Application.Leave;
using AITEMS.Application.Requests;
using AITEMS.Application.Masters;
using AITEMS.Application.Notifications;
using AITEMS.Application.Permissions;
using Microsoft.Extensions.DependencyInjection;

namespace AITEMS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IDesignationService, DesignationService>();
        services.AddScoped<ILeaveTypeService, LeaveTypeService>();
        services.AddScoped<IRequestNotifier, RequestNotifier>();
        services.AddScoped<ILeaveService, LeaveService>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
