using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Infrastructure.Identity;
using HydrantManager.Infrastructure.Persistence;
using HydrantManager.Infrastructure.Reporting;
using HydrantManager.Infrastructure.Storage;
using HydrantManager.Infrastructure.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HydrantManager.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var defaultConnection = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

        var configuredIdentityConnection = configuration.GetConnectionString("IdentityConnection");
        var identityConnection = string.IsNullOrWhiteSpace(configuredIdentityConnection)
            ? defaultConnection
            : configuredIdentityConnection;

        services.AddDbContext<HydrantDbContext>(options =>
            options.UseSqlServer(defaultConnection, sql =>
            {
                sql.MigrationsAssembly(typeof(HydrantDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Hydrants);
            }));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<HydrantDbContext>());

        services.AddDbContext<IdentityAppDbContext>(options =>
            options.UseSqlServer(identityConnection, sql =>
            {
                sql.MigrationsAssembly(typeof(IdentityAppDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Identity);
            }));

        services
            .AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<IdentityAppDbContext>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.SlidingExpiration = true;
        });

        services.Configure<LocalFileStorageOptions>(
            configuration.GetSection(LocalFileStorageOptions.SectionName));

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();
        services.AddSingleton<IInspectionPdfGenerator, InspectionPdfGenerator>();

        return services;
    }
}
