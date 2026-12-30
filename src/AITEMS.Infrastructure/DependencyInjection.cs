using AITEMS.Application.Abstractions;
using AITEMS.Application.Auth;
using AITEMS.Infrastructure.Email;
using AITEMS.Infrastructure.Persistence;
using AITEMS.Infrastructure.Persistence.Seeding;
using AITEMS.Infrastructure.Security;
using AITEMS.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AITEMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());

        services.Configure<CompanyOptions>(configuration.GetSection(CompanyOptions.SectionName));
        services.Configure<PasswordResetOptions>(configuration.GetSection(PasswordResetOptions.SectionName));
        services.Configure<AdminSeedOptions>(configuration.GetSection(AdminSeedOptions.SectionName));
        services.Configure<SampleDataOptions>(configuration.GetSection(SampleDataOptions.SectionName));

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, CompanyClock>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ISecretGenerator, SecretGenerator>();
        services.AddScoped<AdminSeeder>();
        services.AddScoped<SampleDataSeeder>();
        services.AddScoped<SampleDataRemover>();

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        if (string.IsNullOrWhiteSpace(configuration[$"{EmailOptions.SectionName}:Host"]))
            services.AddSingleton<IEmailSender, PickupFolderEmailSender>();
        else
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        return services;
    }

    /// <summary>
    /// Brings the database up to the latest migration, creates the first admin if it is empty,
    /// and adds the sample company when "Seed:SampleData:Enabled" is true or removes it when false.
    /// </summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync(cancellationToken);
        await scope.ServiceProvider.GetRequiredService<AdminSeeder>().SeedAsync(cancellationToken);
        await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>().SeedAsync(cancellationToken);
        await scope.ServiceProvider.GetRequiredService<SampleDataRemover>().RemoveAsync(cancellationToken);
    }
}
