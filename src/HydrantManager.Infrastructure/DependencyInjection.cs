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
        var heimdallConnection = ResolveConnectionString(configuration, "HeimdallConnection");
        var yggdrasilConnection = ResolveConnectionString(configuration, "YggdrasilConnection");
        var muninConnection = ResolveConnectionString(configuration, "MuninConnection");
        var huginConnection = ResolveConnectionString(configuration, "HuginConnection");

        services.AddDbContext<YggdrasilDbContext>(options =>
            options.UseSqlServer(yggdrasilConnection, sql =>
            {
                sql.MigrationsAssembly(typeof(YggdrasilDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Hydrants);
            }));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<YggdrasilDbContext>());

        services.AddDbContext<HeimdallDbContext>(options =>
            options.UseSqlServer(heimdallConnection, sql =>
            {
                sql.MigrationsAssembly(typeof(HeimdallDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Identity);
            }));

        services.AddDbContext<MuninDbContext>(options =>
            options.UseSqlServer(muninConnection, sql =>
            {
                sql.MigrationsAssembly(typeof(MuninDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Audit);
            }));

        services.AddDbContext<HuginDbContext>(options =>
            options.UseSqlServer(huginConnection, sql =>
            {
                sql.MigrationsAssembly(typeof(HuginDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Jobs);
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
            .AddEntityFrameworkStores<HeimdallDbContext>()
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

    private static string ResolveConnectionString(IConfiguration configuration, string connectionName)
    {
        var configured = configuration.GetConnectionString(connectionName);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        var fallback = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(fallback))
        {
            return fallback;
        }

        throw new InvalidOperationException(
            $"Connection string '{connectionName}' (or fallback 'DefaultConnection') was not found.");
    }
}
