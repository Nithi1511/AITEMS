using AITEMS.Application;
using AITEMS.Application.Abstractions;
using AITEMS.Infrastructure;
using AITEMS.Web.Filters;
using AITEMS.Web.Security;
using AITEMS.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// One fixed culture, so dates, times and numbers read the same whatever the server's regional settings are.
var appCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = appCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = appCulture;

var builder = WebApplication.CreateBuilder(args);

// Machine-specific settings and secrets live in a git-ignored file. Environment variables and
// command-line arguments are added again afterwards so they still win over any file.
builder.Configuration
    .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables()
    .AddCommandLine(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IAppLinks, AppLinks>();
builder.Services.AddSingleton<AITEMS.Web.Services.Export.ITableExporter, AITEMS.Web.Services.Export.ExcelTableExporter>();
builder.Services.AddSingleton<AITEMS.Web.Services.Export.ITableExporter, AITEMS.Web.Services.Export.PdfTableExporter>();
builder.Services.AddSingleton<AITEMS.Web.Services.Export.TableExporters>();
builder.Services.AddSingleton<AITEMS.Web.Services.Export.ExportBranding>();
builder.Services.AddSingleton<LiveNotifications>();
builder.Services.AddSingleton<INotificationPusher>(provider => provider.GetRequiredService<LiveNotifications>());
builder.Services.AddScoped<EmployeeCookieEvents>();
builder.Services.AddSingleton<IProfilePhotoStore, ProfilePhotoStore>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "AITEMS.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.EventsType = typeof(EmployeeCookieEvents);
    });

// Every page needs a signed-in user unless it is marked [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddAppRateLimiting();
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add(new NotFoundExceptionFilter());
});

var app = builder.Build();

if (app.Configuration.GetValue("Database:InitialiseOnStartup", false))
{
    await app.Services.InitialiseDatabaseAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// The content policy is left off in Development, where Visual Studio adds its own reload scripts to the pages.
app.UseSecurityHeaders(withContentSecurityPolicy: !app.Environment.IsDevelopment());
app.UseHttpsRedirection();
app.UseStaticFiles(); // serves files added while running, such as uploaded profile photos
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

app.Run();
