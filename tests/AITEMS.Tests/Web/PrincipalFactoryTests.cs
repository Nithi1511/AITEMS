using AITEMS.Application.Auth;
using AITEMS.Web.Navigation;
using AITEMS.Web.Security;

namespace AITEMS.Tests.Web;

public class PrincipalFactoryTests
{
    private static SignedInUser User(bool admin, bool manager) =>
        new(Guid.NewGuid(), "priya@example.com", "Priya Nair", admin, manager, null);

    [Theory]
    [InlineData(false, false, "Employee")]
    [InlineData(false, true, "Manager")]
    [InlineData(true, false, "Admin")]
    [InlineData(true, true, "Admin")]
    public void Roles_follow_the_employee_flags(bool admin, bool manager, string label)
    {
        var principal = PrincipalFactory.Create(User(admin, manager), DateTimeOffset.UtcNow);

        Assert.True(principal.IsInRole(AppRoles.Employee));
        Assert.Equal(admin, principal.IsInRole(AppRoles.Admin));
        Assert.Equal(manager, principal.IsInRole(AppRoles.Manager));
        Assert.Equal(label, principal.RoleLabel());
    }

    [Fact]
    public void The_cookie_carries_the_employee_id_and_name()
    {
        var user = User(admin: false, manager: false);
        var principal = PrincipalFactory.Create(user, DateTimeOffset.UtcNow);

        Assert.Equal(user.EmployeeId.ToString(), principal.FindFirst(AppClaims.EmployeeId)?.Value);
        Assert.Equal("Priya Nair", principal.FullName());
        Assert.Equal("PN", principal.Initials());
    }

    [Fact]
    public void Master_setup_is_in_the_menu_for_admins_only()
    {
        string[] masters = ["Departments", "Designations", "Leave Types"];
        var admin = PrincipalFactory.Create(User(admin: true, manager: false), DateTimeOffset.UtcNow);
        var manager = PrincipalFactory.Create(User(admin: false, manager: true), DateTimeOffset.UtcNow);
        var employee = PrincipalFactory.Create(User(admin: false, manager: false), DateTimeOffset.UtcNow);

        Assert.Equal(masters, NavigationMenu.For(admin).Where(i => i.Section == "Master Setup").Select(i => i.Label));
        Assert.DoesNotContain(NavigationMenu.For(manager), i => masters.Contains(i.Label));
        Assert.DoesNotContain(NavigationMenu.For(employee), i => masters.Contains(i.Label));
    }

    [Theory]
    [InlineData(typeof(AITEMS.Web.Controllers.EmployeesController))]
    [InlineData(typeof(AITEMS.Web.Controllers.LeaveEntryController))]
    [InlineData(typeof(AITEMS.Web.Controllers.PermissionEntryController))]
    [InlineData(typeof(AITEMS.Web.Controllers.DepartmentsController))]
    [InlineData(typeof(AITEMS.Web.Controllers.DesignationsController))]
    [InlineData(typeof(AITEMS.Web.Controllers.LeaveTypesController))]
    public void Admin_screens_are_restricted_to_admins_on_the_server(Type controller)
    {
        var authorize = Assert.Single(controller.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true));
        Assert.Equal(AppRoles.Admin, ((Microsoft.AspNetCore.Authorization.AuthorizeAttribute)authorize).Roles);
    }
    [Fact]
    public void Leave_approvals_are_for_admins_and_managers_and_my_leave_is_for_everyone()
    {
        var approvals = (Microsoft.AspNetCore.Authorization.AuthorizeAttribute)Assert.Single(
            typeof(AITEMS.Web.Controllers.LeaveApprovalsController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true));
        Assert.Equal(AppRoles.AdminOrManager, approvals.Roles);

        var employee = PrincipalFactory.Create(User(admin: false, manager: false), DateTimeOffset.UtcNow);
        var manager = PrincipalFactory.Create(User(admin: false, manager: true), DateTimeOffset.UtcNow);
        Assert.Equal(["My Leave"], NavigationMenu.For(employee).Where(i => i.Section == "Leave").Select(i => i.Label));
        Assert.Equal(["My Leave", "Leave Approvals"], NavigationMenu.For(manager).Where(i => i.Section == "Leave").Select(i => i.Label));
    }

    [Fact]
    public void Permission_approvals_are_for_admins_and_managers_and_my_permissions_is_for_everyone()
    {
        var approvals = (Microsoft.AspNetCore.Authorization.AuthorizeAttribute)Assert.Single(
            typeof(AITEMS.Web.Controllers.PermissionApprovalsController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true));
        Assert.Equal(AppRoles.AdminOrManager, approvals.Roles);

        var employee = PrincipalFactory.Create(User(admin: false, manager: false), DateTimeOffset.UtcNow);
        var manager = PrincipalFactory.Create(User(admin: false, manager: true), DateTimeOffset.UtcNow);
        Assert.Equal(["My Permissions"], NavigationMenu.For(employee).Where(i => i.Section == "Permission").Select(i => i.Label));
        Assert.Equal(["My Permissions", "Permission Approvals"], NavigationMenu.For(manager).Where(i => i.Section == "Permission").Select(i => i.Label));
    }

    [Fact]
    public void A_chart_scales_its_bars_to_an_even_axis_and_knows_when_it_is_empty()
    {
        decimal[] values = [0, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1.5m];
        var chart = AITEMS.Web.Models.Dashboard.BarChartModel.Monthly("Leave", "Mine", "Nothing yet", "Days", 2027, values, v => $"{v:0.#} days", v => $"{v:0.#}");

        Assert.Equal(["4", "2", "0"], chart.Ticks);
        Assert.Equal((75m, "February 2027", "3 days"), (chart.Bars[1].Percent, chart.Bars[1].FullLabel, chart.Bars[1].ValueText));
        Assert.Equal(("Dec", 37.5m), (chart.Bars[11].Label, chart.Bars[11].Percent));
        Assert.False(chart.IsEmpty);
        Assert.True(AITEMS.Web.Models.Dashboard.BarChartModel.Monthly("Leave", "Mine", "Nothing yet", "Days", 2027, new decimal[12], v => "", v => "").IsEmpty);
    }

    [Theory]
    [InlineData(0, "Just now")]
    [InlineData(5, "5 min ago")]
    [InlineData(150, "2 h ago")]
    [InlineData(60 * 26, "Yesterday, 08:00 AM")]
    [InlineData(60 * 24 * 10, "25 Dec 2026")]
    public void Notification_times_are_worded_by_age(int minutesAgo, string expected)
    {
        var now = new DateTime(2027, 1, 4, 10, 0, 0);
        Assert.Equal(expected, AITEMS.Web.Models.Dashboard.TimeText.Ago(now.AddMinutes(-minutesAgo), now));
    }

}
